using FinTech.Ledger.Application.Interfaces;
using FinTech.Ledger.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinTech.Ledger.Infrastructure.Persistence;

public sealed class LedgerDbContext(DbContextOptions<LedgerDbContext> options)
    : DbContext(options), ILedgerDbContext
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<LedgerLine> LedgerLines => Set<LedgerLine>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Account>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => x.AccountNumber).IsUnique();
            b.Property(x => x.AccountNumber).HasMaxLength(32).IsRequired();
            b.Property(x => x.Name).HasMaxLength(120).IsRequired();
            b.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            b.Property(x => x.Balance).HasPrecision(18, 4);
            b.Property(x => x.Version).IsConcurrencyToken();
        });

        modelBuilder.Entity<JournalEntry>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => x.ReferenceId).IsUnique();
            b.Property(x => x.ReferenceId).HasMaxLength(64).IsRequired();
            b.Property(x => x.Description).HasMaxLength(256).IsRequired();
            b.HasMany(x => x.Lines)
             .WithOne()
             .HasForeignKey(l => l.JournalEntryId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<LedgerLine>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Amount).HasPrecision(18, 4);
        });
    }
}