using FinTech.Ledger.Domain.Entities;
using FinTech.Ledger.Domain.Enums;
using FinTech.Ledger.Domain.Exceptions;

namespace FinTech.Ledger.UnitTests;

public class LedgerDomainTests
{
    [Fact]
    public void Post_BalancedJournalEntry_UpdatesAssetAndRevenueBalances()
    {
        var cash = new Account("1001", "Operating Cash", AccountType.Asset, "AED");
        var revenue = new Account("4001", "Settlement Fees", AccountType.Revenue, "AED");

        var entry = JournalEntry.Post("TXN-2026-001", "Client settlement",
        [
            (cash, EntryType.Debit, 1500m),
            (revenue, EntryType.Credit, 1500m)
        ]);

        Assert.Equal(1500m, cash.Balance);
        Assert.Equal(1500m, revenue.Balance);
        Assert.Equal(2, entry.Lines.Count);
    }

    [Fact]
    public void Post_UnbalancedJournalEntry_ThrowsDomainException()
    {
        var cash = new Account("1001", "Operating Cash", AccountType.Asset, "AED");
        var revenue = new Account("4001", "Settlement Fees", AccountType.Revenue, "AED");

        Assert.Throws<DomainException>(() => JournalEntry.Post("TXN-2026-002", "Invalid entry",
        [
            (cash, EntryType.Debit, 1000m),
            (revenue, EntryType.Credit, 900m)
        ]));
    }

    [Fact]
    public void Post_OverdrawingAssetAccount_ThrowsDomainException()
    {
        var cash = new Account("1001", "Operating Cash", AccountType.Asset, "AED");
        var expense = new Account("5001", "Cloud Hosting", AccountType.Expense, "AED");

        Assert.Throws<DomainException>(() => JournalEntry.Post("TXN-2026-003", "Overdraft attempt",
        [
            (expense, EntryType.Debit, 500m),
            (cash, EntryType.Credit, 500m)
        ]));
    }

    [Fact]
    public void Post_MismatchedCurrencies_ThrowsDomainException()
    {
        var aedCash = new Account("1001", "AED Cash", AccountType.Asset, "AED");
        var usdRevenue = new Account("4001", "USD Revenue", AccountType.Revenue, "USD");

        Assert.Throws<DomainException>(() => JournalEntry.Post("TXN-2026-004", "FX mismatch",
        [
            (aedCash, EntryType.Debit, 100m),
            (usdRevenue, EntryType.Credit, 100m)
        ]));
    }
}