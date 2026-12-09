using FinTech.Ledger.Domain.Enums;
using FinTech.Ledger.Domain.Exceptions;

namespace FinTech.Ledger.Domain.Entities;

public sealed class Account
{
    public Guid Id { get; private set; }
    public string AccountNumber { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public AccountType Type { get; private set; }
    public string Currency { get; private set; } = default!;
    public decimal Balance { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public Guid Version { get; private set; } // Optimistic concurrency token

    private Account() { }

    public Account(string accountNumber, string name, AccountType type, string currency = "AED")
    {
        if (string.IsNullOrWhiteSpace(accountNumber))
            throw new DomainException("Account number is required.");
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Account name is required.");
        if (string.IsNullOrWhiteSpace(currency) || currency.Length != 3)
            throw new DomainException("Currency must be a 3-letter ISO code (e.g., AED, USD).");

        Id = Guid.NewGuid();
        AccountNumber = accountNumber.Trim().ToUpperInvariant();
        Name = name.Trim();
        Type = type;
        Currency = currency.Trim().ToUpperInvariant();
        Balance = 0m;
        CreatedAtUtc = DateTime.UtcNow;
        Version = Guid.NewGuid();
    }

    public void ApplyEntry(EntryType entryType, decimal amount)
    {
        if (amount <= 0)
            throw new DomainException("Ledger entry amount must be greater than zero.");

        // Assets & Expenses increase on Debit; Liabilities, Equity & Revenue increase on Credit
        bool isDebitNormal = Type is AccountType.Asset or AccountType.Expense;
        decimal delta = (isDebitNormal, entryType) switch
        {
            (true, EntryType.Debit) => amount,
            (true, EntryType.Credit) => -amount,
            (false, EntryType.Credit) => amount,
            (false, EntryType.Debit) => -amount,
            _ => throw new DomainException("Invalid entry type.")
        };

        if (Type == AccountType.Asset && Balance + delta < 0)
            throw new DomainException($"Insufficient funds in asset account '{AccountNumber}'.");

        Balance += delta;
        Version = Guid.NewGuid();
    }
}