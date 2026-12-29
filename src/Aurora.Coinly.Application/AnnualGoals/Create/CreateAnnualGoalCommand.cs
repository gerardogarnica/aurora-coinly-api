namespace Aurora.Coinly.Application.AnnualGoals.Create;

public sealed record CreateAnnualGoalCommand(
    Guid SubcategoryId,
    string CurrencyCode,
    decimal Amount,
    DateOnly StartMonth) : ICommand<Guid>;
