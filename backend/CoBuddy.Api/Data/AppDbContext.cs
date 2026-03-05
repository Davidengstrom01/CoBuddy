using CoBuddy.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CoBuddy.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Statement> Statements => Set<Statement>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<ManualExpense> ManualExpenses => Set<ManualExpense>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Transaction>()
            .HasOne(t => t.Statement)
            .WithMany(s => s.Transactions)
            .HasForeignKey(t => t.StatementId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ManualExpense>()
            .HasOne(m => m.Statement)
            .WithMany(s => s.ManualExpenses)
            .HasForeignKey(m => m.StatementId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
