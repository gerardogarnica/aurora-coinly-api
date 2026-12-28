namespace Aurora.Coinly.Application.ExpectedIncomes.GetList;

public sealed record ExpectedIncomeSummaryResponse(
    Guid ExpectedIncomeId,
    string Currency,
    decimal Amount,
    DateOnly StartMonth,
    DateOnly? LastMonth,
    IReadOnlyCollection<ExpectedIncomeAmountResponse> Amounts);

public sealed record ExpectedIncomeAmountResponse(
    DateOnly FromMonth,
    decimal Amount);
