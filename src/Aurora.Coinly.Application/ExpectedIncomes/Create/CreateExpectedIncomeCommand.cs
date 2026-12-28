namespace Aurora.Coinly.Application.ExpectedIncomes.Create;

public sealed record CreateExpectedIncomeCommand(
    string CurrencyCode,
    decimal Amount,
    DateOnly StartMonth,
    DateOnly? LastMonth) : ICommand<Guid>;
