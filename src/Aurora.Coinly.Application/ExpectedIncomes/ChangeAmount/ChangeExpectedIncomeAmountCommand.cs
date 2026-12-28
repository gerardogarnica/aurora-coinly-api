namespace Aurora.Coinly.Application.ExpectedIncomes.ChangeAmount;

public sealed record ChangeExpectedIncomeAmountCommand(
    Guid Id,
    decimal Amount,
    DateOnly FromMonth) : ICommand;
