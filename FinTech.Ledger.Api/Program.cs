using FinTech.Ledger.Application.Commands;
using FinTech.Ledger.Application.Interfaces;
using FinTech.Ledger.Application.Queries;
using FinTech.Ledger.Domain.Exceptions;
using FinTech.Ledger.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddOpenApi();
builder.Services.AddDbContext<LedgerDbContext>(opt =>
    opt.UseSqlite("Data Source=fintech_ledger.db"));
builder.Services.AddScoped<ILedgerDbContext>(sp => sp.GetRequiredService<LedgerDbContext>());
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(CreateAccountCommand).Assembly));

var app = builder.Build();

// Auto-create SQLite schema on startup for frictionless local demo
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<LedgerDbContext>();
    db.Database.EnsureCreated();
}

app.MapOpenApi();
app.MapScalarApiReference();

app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (DomainException ex)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        await context.Response.WriteAsJsonAsync(new { error = ex.Message });
    }
});

var ledger = app.MapGroup("/api/ledger").WithTags("Double-Entry Ledger");

ledger.MapGet("/accounts", async (ISender sender, CancellationToken ct) =>
    TypedResults.Ok(await sender.Send(new GetAccountsQuery(), ct)));

ledger.MapPost("/accounts", async (CreateAccountCommand cmd, ISender sender, CancellationToken ct) =>
{
    var account = await sender.Send(cmd, ct);
    return TypedResults.Created($"/api/ledger/accounts/{account.AccountNumber}", account);
});

ledger.MapPost("/journals", async (PostJournalEntryCommand cmd, ISender sender, CancellationToken ct) =>
{
    var entry = await sender.Send(cmd, ct);
    return TypedResults.Created($"/api/ledger/journals/{entry.Id}", entry);
});

app.MapGet("/", () => Results.Redirect("/scalar/v1")).ExcludeFromDescription();

app.Run();