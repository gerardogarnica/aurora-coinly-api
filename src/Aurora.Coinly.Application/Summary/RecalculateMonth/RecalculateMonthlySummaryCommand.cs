namespace Aurora.Coinly.Application.Summary.RecalculateMonth;

public sealed record RecalculateMonthlySummaryCommand(
    Guid TransactionId,
    DateOnly? PreviousPaymentDate) : ICommand;
