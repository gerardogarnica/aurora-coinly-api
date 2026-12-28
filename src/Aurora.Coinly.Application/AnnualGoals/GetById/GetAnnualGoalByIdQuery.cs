namespace Aurora.Coinly.Application.AnnualGoals.GetById;

public sealed record GetAnnualGoalByIdQuery(Guid Id, int Year) : IQuery<AnnualGoalResponse>;
