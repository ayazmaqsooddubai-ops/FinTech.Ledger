using FinTech.Ledger.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinTech.Ledger.Application.Interfaces;

public interface ILedgerDbContext
{
    DbSet<Account> Accounts { get; }
    DbSet<JournalEntry> JournalEntries { get; }
    DbSet<LedgerLine> LedgerLines { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}