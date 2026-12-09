using FinTech.Ledger.Application.Interfaces;
using FinTech.Ledger.Domain.Entities;
using FinTech.Ledger.Domain.Enums;
using FinTech.Ledger.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FinTech.Ledger.Application.Commands;

public sealed record CreateAccountCommand(
    string AccountNumber,
    string Name,
    AccountType Type,
    string Currency = "AED") : IRequest<AccountDto>;

public sealed record AccountDto(
    Guid Id,
    string AccountNumber,
    string Name,
    string Type,
    string Currency,
    decimal Balance);

public sealed class CreateAccountHandler(ILedgerDbContext db)
    : IRequestHandler<CreateAccountCommand, AccountDto>
{
    public async Task<AccountDto> Handle(CreateAccountCommand request, CancellationToken ct)
    {
        var normalizedNumber = request.AccountNumber.Trim().ToUpperInvariant();
        if (await db.Accounts.AnyAsync(a => a.AccountNumber == normalizedNumber, ct))
            throw new DomainException($"Account '{normalizedNumber}' already exists.");

        var account = new Account(normalizedNumber, request.Name, request.Type, request.Currency);
        db.Accounts.Add(account);
        await db.SaveChangesAsync(ct);

        return new AccountDto(account.Id, account.AccountNumber, account.Name, account.Type.ToString(), account.Currency, account.Balance);
    }
}