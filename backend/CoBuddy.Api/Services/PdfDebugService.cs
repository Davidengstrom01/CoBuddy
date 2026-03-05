using UglyToad.PdfPig;
using System.Text;

namespace CoBuddy.Api.Services;

public class PdfDebugService
{
    public string DumpLines(Stream pdfStream)
    {
        var sb = new StringBuilder();
        using var doc = PdfDocument.Open(pdfStream);

        foreach (var page in doc.GetPages())
        {
            sb.AppendLine($"=== PAGE {page.Number} ===");
            var words = page.GetWords().ToList();
            var groups = new List<(double Y, List<(string Text, double X)> Words)>();

            foreach (var word in words)
            {
                double y = word.BoundingBox.Bottom;
                var grp = groups.FirstOrDefault(g => Math.Abs(g.Y - y) <= 3.0);
                if (grp.Words == null)
                    groups.Add((y, [(word.Text, word.BoundingBox.Left)]));
                else
                    grp.Words.Add((word.Text, word.BoundingBox.Left));
            }

            foreach (var g in groups.OrderByDescending(g => g.Y))
            {
                var sortedWords = g.Words.OrderBy(w => w.X).ToList();
                sb.Append($"  Y={g.Y:F1}: ");
                foreach (var (txt, x) in sortedWords)
                    sb.Append($"[{x:F0}|{txt}] ");
                sb.AppendLine();
            }
        }

        return sb.ToString();
    }
}
