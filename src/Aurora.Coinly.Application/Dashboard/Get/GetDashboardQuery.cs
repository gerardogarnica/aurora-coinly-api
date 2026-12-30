namespace Aurora.Coinly.Application.Dashboard.Get;

public sealed record GetDashboardQuery(DateOnly? Today) : IQuery<DashboardResponse>;
