namespace FinTech.Ledger.Domain.Exceptions;

public sealed class DomainException(string message) : Exception(message);