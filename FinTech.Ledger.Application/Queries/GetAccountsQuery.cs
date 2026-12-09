using FinTech.Ledger.Application.Commands;
using FinTech.Ledger.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FinTech.Ledger.Application.Queries;

public sealed record GetAccountsQuery : IRequest<IReadOnlyList<AccountDto>>;

public sealed class GetAccountsHandler(ILedgerDbContext db)
    : IRequestHandler<GetAccountsQuery, IReadOnlyList<AccountDto>>
{
    public async Task<IReadOnlyList<AccountDto>> Handle(GetAccountsQuery request, CancellationToken ct)
    {
        return await db.Accounts
            .AsNoTracking()
            .OrderBy(a => a.AccountNumber)
            .Select(a => new AccountDto(a.Id, a.AccountNumber, a.Name, a.Type.ToString(), a.Currency, a.Balance))
            .ToListAsync(ct);
    }
}