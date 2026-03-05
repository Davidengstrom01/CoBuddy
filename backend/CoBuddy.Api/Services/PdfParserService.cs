using CoBuddy.Api.Models;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using System.Globalization;
using System.Text.RegularExpressions;

namespace CoBuddy.Api.Services;

public class PdfParserService
{
    // Amount pattern: optional leading minus, digits with optional dot-thousands, comma-decimal
    // Also handles trailing minus (Swedish credit notation)
    private static readonly Regex AmountRegex =
        new(@"^-?[\d.]+,\d{2}-?$", RegexOptions.Compiled);

    // Two-column layout column positions (measured from debug output)
    // Left column: Felicia  Right column: David (initially Felicia, then David)
    private const double ColSplit = 265.0;

    private const double LeftTxDateStart = 0;
    private const double LeftDescStart   = 88;
    private const double LeftDescEnd     = 225;
    private const double LeftAmtStart    = 220;
    private const double LeftAmtEnd      = 265;

    private const double RightTxDateStart = 270;
    private const double RightDescStart   = 353;
    private const double RightDescEnd     = 492;
    private const double RightAmtStart    = 488;
    private const double RightAmtEnd      = 540;

    public bool Debug { get; set; } = false;

    public (List<Transaction> Transactions, string Primary, string Secondary) ParsePdf(Stream pdfStream)
    {
        var transactions = new List<Transaction>();
        string leftSection  = "";
        string rightSection = "";
        var sectionsFound = new List<string>();

        Transaction? lastLeftTx  = null;
        Transaction? lastRightTx = null;

        using var doc = PdfDocument.Open(pdfStream);

        foreach (var page in doc.GetPages())
        {
            if (Debug) Console.WriteLine($"\n=== PAGE {page.Number} ===");
            var words = page.GetWords().ToList();
            var lines = GroupWordsIntoLines(words);

            foreach (var lineWords in lines)
            {
                var left  = lineWords.Where(w => w.BoundingBox.Left < ColSplit)
                                     .OrderBy(w => w.BoundingBox.Left).ToList();
                var right = lineWords.Where(w => w.BoundingBox.Left >= ColSplit)
                                     .OrderBy(w => w.BoundingBox.Left).ToList();

                string leftText  = string.Join(" ", left.Select(w => w.Text));
                string rightText = string.Join(" ", right.Select(w => w.Text));

                // --- Section header detection (before any skip) ---
                var leftHolder  = ExtractCardHolder(leftText);
                var rightHolder = ExtractCardHolder(rightText);
                if (leftHolder  != null) { leftSection  = leftHolder;  Track(sectionsFound, leftHolder); }
                if (rightHolder != null) { rightSection = rightHolder; Track(sectionsFound, rightHolder); }

                // --- Skip non-transaction lines ---
                if (ShouldSkipLine(leftText))  left  = [];
                if (ShouldSkipLine(rightText)) right = [];

                // --- Foreign currency attachment (left column) ---
                if (leftText.Contains("utländsk", StringComparison.OrdinalIgnoreCase) && lastLeftTx != null)
                {
                    AttachForeignCurrency(leftText, lastLeftTx);
                    left = [];
                }
                else if (leftText.Contains("Valutakurs", StringComparison.OrdinalIgnoreCase) && lastLeftTx?.ForeignCurrency != null)
                {
                    AttachExchangeRate(leftText, lastLeftTx);
                    left = [];
                }
                else if (leftText.Equals("valuta", StringComparison.OrdinalIgnoreCase))
                {
                    left = [];
                }

                // --- Foreign currency attachment (right column) ---
                if (rightText.Contains("utländsk", StringComparison.OrdinalIgnoreCase) && lastRightTx != null)
                {
                    AttachForeignCurrency(rightText, lastRightTx);
                    right = [];
                }
                else if (rightText.Contains("Valutakurs", StringComparison.OrdinalIgnoreCase) && lastRightTx?.ForeignCurrency != null)
                {
                    AttachExchangeRate(rightText, lastRightTx);
                    right = [];
                }

                // --- Try parse transactions ---
                if (left.Count > 0 && leftSection != "")
                {
                    var tx = TryParseTransaction(left,
                        LeftTxDateStart,
                        LeftDescStart, LeftDescEnd,
                        LeftAmtStart, LeftAmtEnd,
                        leftSection);
                    if (tx != null)
                    {
                        if (Debug) Console.WriteLine($"  LEFT TX [{tx.Label}]: {tx.TransactionDate} {tx.Description} {tx.AmountSek}");
                        transactions.Add(tx);
                        lastLeftTx = tx;
                    }
                    else if (Debug && left.Count > 2)
                    {
                        var sampleText = string.Join(" ", left.Take(6).Select(w => $"{w.BoundingBox.Left:F0}:{w.Text}"));
                        Console.WriteLine($"  LEFT MISS [{leftSection}]: {sampleText}...");
                    }
                }

                if (right.Count > 0 && rightSection != "")
                {
                    var tx = TryParseTransaction(right,
                        RightTxDateStart,
                        RightDescStart, RightDescEnd,
                        RightAmtStart, RightAmtEnd,
                        rightSection);
                    if (tx != null)
                    {
                        if (Debug) Console.WriteLine($"  RIGHT TX [{tx.Label}]: {tx.TransactionDate} {tx.Description} {tx.AmountSek}");
                        transactions.Add(tx);
                        lastRightTx = tx;
                    }
                    else if (Debug && right.Count > 2)
                    {
                        var sampleText = string.Join(" ", right.Take(6).Select(w => $"{w.BoundingBox.Left:F0}:{w.Text}"));
                        Console.WriteLine($"  RIGHT MISS [{rightSection}]: {sampleText}...");
                    }
                }
            }
        }

        string primary   = sectionsFound.Count > 0 ? sectionsFound[0] : "";
        string secondary = sectionsFound.Count > 1 ? sectionsFound[1] : "";

        // Remove payment rows (Betalning Mottagen)
        transactions.RemoveAll(t => t.Description.Contains("Betalning", StringComparison.OrdinalIgnoreCase));

        return (transactions, primary, secondary);
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────

    private static void Track(List<string> list, string name)
    {
        if (!list.Contains(name)) list.Add(name);
    }

    private static string? ExtractCardHolder(string text)
    {
        if (text.Contains("Felicia Israelsson", StringComparison.OrdinalIgnoreCase))
            return "Felicia Israelsson";
        if (text.Contains("Engström", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("Engstr", StringComparison.OrdinalIgnoreCase))
            return "David Anders Engström";
        return null;
    }

    private static bool ShouldSkipLine(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return true;
        var t = text.ToLowerInvariant();
        return t.Contains("summa") ||
               t.Contains("transaktionsuppgifter") ||
               t.Contains("transaktions-") ||
               t.Contains("inbetalningar") ||
               t.Contains("faktura") ||
               t.Contains("betalning") ||
               (t.Contains("datum") && !t.Any(char.IsDigit)) ||
               t.Contains("kortmedlem");
    }

    private static void AttachForeignCurrency(string text, Transaction tx)
    {
        var m = Regex.Match(text, @"([\d.,]+)\s+([A-Z]{3})");
        if (!m.Success) return;
        tx.ForeignCurrency = m.Groups[2].Value;
        tx.ForeignAmount   = ParseGenericNumber(m.Groups[1].Value);
    }

    private static void AttachExchangeRate(string text, Transaction tx)
    {
        var m = Regex.Match(text, @"Valutakurs\s+([\d.]+)", RegexOptions.IgnoreCase);
        if (m.Success) tx.ExchangeRate = ParseGenericNumber(m.Groups[1].Value);
    }

    private static Transaction? TryParseTransaction(
        List<Word> words,
        double dateAreaStart,
        double descStart, double descEnd,
        double amtStart, double amtEnd,
        string section)
    {
        // Collect all date-area words (from column start up to description column)
        var dateAreaText = string.Concat(
            words
                .Where(w => w.BoundingBox.Left >= dateAreaStart && w.BoundingBox.Left < descStart)
                .OrderBy(w => w.BoundingBox.Left)
                .Select(w => w.Text));

        // Strip non-date characters, normalize consecutive dots, then find two DD.MM.YY dates
        var cleaned = Regex.Replace(dateAreaText, @"[^0-9.]", "");
        cleaned = Regex.Replace(cleaned, @"\.{2,}", ".");
        var dateMatches = Regex.Matches(cleaned, @"\d{2}\.\d{2}\.\d{2}");
        if (dateMatches.Count < 2) return null;

        var txDate   = ParseDate(dateMatches[0].Value);
        var procDate = ParseDate(dateMatches[1].Value);
        if (!txDate.HasValue || !procDate.HasValue) return null;

        var descWords = words
            .Where(w => w.BoundingBox.Left >= descStart && w.BoundingBox.Left < descEnd)
            .OrderBy(w => w.BoundingBox.Left)
            .ToList();
        string desc = string.Join(" ", descWords.Select(w => w.Text)).Trim();
        if (string.IsNullOrEmpty(desc)) return null;

        string? amtStr = words
            .Where(w => w.BoundingBox.Left >= amtStart && w.BoundingBox.Left <= amtEnd)
            .OrderBy(w => w.BoundingBox.Left)
            .Select(w => w.Text)
            .FirstOrDefault(t => AmountRegex.IsMatch(t));
        if (amtStr == null) return null;

        var amount = ParseAmount(amtStr);
        if (!amount.HasValue) return null;

        return new Transaction
        {
            TransactionDate = txDate.Value,
            ProcessDate     = procDate.Value,
            Description     = desc,
            AmountSek       = amount.Value,
            CardHolderSection = section,
            Label           = SectionToLabel(section)
        };
    }

    private static List<List<Word>> GroupWordsIntoLines(IEnumerable<Word> words)
    {
        const double tolerance = 3.0;
        var groups = new List<(double Y, List<Word> Words)>();

        foreach (var word in words)
        {
            double y = word.BoundingBox.Bottom;
            int idx = groups.FindIndex(g => Math.Abs(g.Y - y) <= tolerance);
            if (idx < 0)
                groups.Add((y, [word]));
            else
                groups[idx].Words.Add(word);
        }

        return groups
            .OrderByDescending(g => g.Y)
            .Select(g => g.Words.OrderBy(w => w.BoundingBox.Left).ToList())
            .ToList();
    }

    private static DateOnly? ParseDate(string raw)
    {
        var clean = Regex.Replace(raw, @"[^0-9.]", "");
        clean = Regex.Replace(clean, @"\.{2,}", ".");
        if (DateOnly.TryParseExact(clean, "dd.MM.yy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
            return d;
        return null;
    }

    private static decimal? ParseAmount(string text)
    {
        var t = text.Trim();
        bool negative = false;
        if (t.EndsWith('-')) { negative = true; t = t[..^1]; }
        if (t.StartsWith('-')) { negative = true; t = t[1..]; }

        var cleaned = t.Replace(".", "").Replace(",", ".");
        if (decimal.TryParse(cleaned, NumberStyles.Any, CultureInfo.InvariantCulture, out var val))
            return negative ? -val : val;
        return null;
    }

    private static decimal? ParseGenericNumber(string text)
    {
        var t = text.Trim();
        if (decimal.TryParse(t, NumberStyles.Any, CultureInfo.InvariantCulture, out var v)) return v;
        t = t.Replace(",", "");
        if (decimal.TryParse(t, NumberStyles.Any, CultureInfo.InvariantCulture, out v)) return v;
        return null;
    }

    private static string SectionToLabel(string section) =>
        section.Contains("David", StringComparison.OrdinalIgnoreCase) ? "David"
        : section.Contains("Felicia", StringComparison.OrdinalIgnoreCase) ? "Felicia"
        : "Common";
}
