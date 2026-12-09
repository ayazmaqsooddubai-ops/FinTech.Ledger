using FinTech.Ledger.Application.Interfaces;
using FinTech.Ledger.Domain.Entities;
using FinTech.Ledger.Domain.Enums;
using FinTech.Ledger.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FinTech.Ledger.Application.Commands;

public sealed record JournalLineInput(string AccountNumber, EntryType Type, decimal Amount);

public sealed record PostJournalEntryCommand(
    string ReferenceId,
    string Description,
    IReadOnlyList<JournalLineInput> Lines) : IRequest<JournalEntryDto>;

public sealed record JournalLineDto(Guid AccountId, string Type, decimal Amount);

public sealed record JournalEntryDto(
    Guid Id,
    string ReferenceId,
    string Description,
    DateTime PostedAtUtc,
    IReadOnlyList<JournalLineDto> Lines);

public sealed class PostJournalEntryHandler(ILedgerDbContext db)
    : IRequestHandler<PostJournalEntryCommand, JournalEntryDto>
{
    public async Task<JournalEntryDto> Handle(PostJournalEntryCommand request, CancellationToken ct)
    {
        var refId = request.ReferenceId.Trim();

        // Idempotency check: return existing entry if ReferenceId was already processed
        var existing = await db.JournalEntries
            .Include(j => j.Lines)
            .FirstOrDefaultAsync(j => j.ReferenceId == refId, ct);

        if (existing is not null)
        {
            return new JournalEntryDto(
                existing.Id,
                existing.ReferenceId,
                existing.Description,
                existing.PostedAtUtc,
                existing.Lines.Select(l => new JournalLineDto(l.AccountId, l.Type.ToString(), l.Amount)).ToList());
        }

        var accountNumbers = request.Lines
            .Select(l => l.AccountNumber.Trim().ToUpperInvariant())
            .Distinct()
            .ToList();

        var accounts = await db.Accounts
            .Where(a => accountNumbers.Contains(a.AccountNumber))
            .ToDictionaryAsync(a => a.AccountNumber, ct);

        if (accounts.Count != accountNumbers.Count)
        {
            var missing = accountNumbers.Except(accounts.Keys);
            throw new DomainException($"Account(s) not found: {string.Join(", ", missing)}");
        }

        var postings = request.Lines.Select(l =>
            (accounts[l.AccountNumber.Trim().ToUpperInvariant()], l.Type, l.Amount));

        var entry = JournalEntry.Post(refId, request.Description, postings);

        db.JournalEntries.Add(entry);
        await db.SaveChangesAsync(ct);

        return new JournalEntryDto(
            entry.Id,
            entry.ReferenceId,
            entry.Description,
            entry.PostedAtUtc,
            entry.Lines.Select(l => new JournalLineDto(l.AccountId, l.Type.ToString(), l.Amount)).ToList());
    }
}