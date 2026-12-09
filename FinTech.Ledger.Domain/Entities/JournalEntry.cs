using FinTech.Ledger.Domain.Enums;
using FinTech.Ledger.Domain.Exceptions;

namespace FinTech.Ledger.Domain.Entities;

public sealed class JournalEntry
{
    private readonly List<LedgerLine> _lines = [];

    public Guid Id { get; private set; }
    public string ReferenceId { get; private set; } = default!; // Idempotency key
    public string Description { get; private set; } = default!;
    public DateTime PostedAtUtc { get; private set; }
    public IReadOnlyCollection<LedgerLine> Lines => _lines.AsReadOnly();

    private JournalEntry() { }

    public static JournalEntry Post(
        string referenceId,
        string description,
        IEnumerable<(Account Account, EntryType Type, decimal Amount)> postings)
    {
        if (string.IsNullOrWhiteSpace(referenceId))
            throw new DomainException("ReferenceId is required for idempotency.");
        if (string.IsNullOrWhiteSpace(description))
            throw new DomainException("Description is required.");

        var items = postings?.ToList() ?? [];
        if (items.Count < 2)
            throw new DomainException("A double-entry journal must contain at least two lines.");

        var currencies = items.Select(x => x.Account.Currency).Distinct().ToList();
        if (currencies.Count > 1)
            throw new DomainException("All accounts in a single journal entry must share the same currency.");

        decimal totalDebits = items.Where(x => x.Type == EntryType.Debit).Sum(x => x.Amount);
        decimal totalCredits = items.Where(x => x.Type == EntryType.Credit).Sum(x => x.Amount);

        if (totalDebits <= 0 || totalDebits != totalCredits)
            throw new DomainException($"Unbalanced journal entry: Debits ({totalDebits}) must equal Credits ({totalCredits}).");

        var entry = new JournalEntry
        {
            Id = Guid.NewGuid(),
            ReferenceId = referenceId.Trim(),
            Description = description.Trim(),
            PostedAtUtc = DateTime.UtcNow
        };

        foreach (var (account, type, amount) in items)
        {
            account.ApplyEntry(type, amount);
            entry._lines.Add(new LedgerLine(entry.Id, account.Id, type, amount));
        }

        return entry;
    }
}

public sealed class LedgerLine
{
    public Guid Id { get; private set; }
    public Guid JournalEntryId { get; private set; }
    public Guid AccountId { get; private set; }
    public EntryType Type { get; private set; }
    public decimal Amount { get; private set; }

    private LedgerLine() { }

    internal LedgerLine(Guid journalEntryId, Guid accountId, EntryType type, decimal amount)
    {
        Id = Guid.NewGuid();
        JournalEntryId = journalEntryId;
        AccountId = accountId;
        Type = type;
        Amount = amount;
    }
}