namespace Aurora.Coinly.Application.Transactions.GetById;

public sealed record GetTransactionByIdQuery(
    Guid Id,
    DateOnly? Today) : IQuery<TransactionResponse>;
