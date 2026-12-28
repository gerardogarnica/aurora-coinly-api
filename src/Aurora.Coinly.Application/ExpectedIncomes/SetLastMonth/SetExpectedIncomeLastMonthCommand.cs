namespace Aurora.Coinly.Application.ExpectedIncomes.SetLastMonth;

public sealed record SetExpectedIncomeLastMonthCommand(
    Guid Id,
    DateOnly? LastMonth) : ICommand;
