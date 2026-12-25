namespace Aurora.Coinly.Application.Transactions.Discard;

public sealed record DiscardTransactionCommand(Guid Id) : ICommand;
