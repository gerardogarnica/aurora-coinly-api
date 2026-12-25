namespace Aurora.Coinly.Application.Transactions.Void;

public sealed record VoidTransactionCommand(
    Guid Id,
    DateOnly VoidedOn) : ICommand;
