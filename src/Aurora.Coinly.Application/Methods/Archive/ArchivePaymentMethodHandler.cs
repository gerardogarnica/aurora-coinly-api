namespace Aurora.Coinly.Application.Methods.Archive;

internal sealed class ArchivePaymentMethodHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<ArchivePaymentMethodCommand>
{
    public async Task<Result> Handle(
        ArchivePaymentMethodCommand command,
        CancellationToken cancellationToken)
    {
        // Get payment method
        PaymentMethod? paymentMethod = await dbContext
            .PaymentMethods
            .SingleOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (paymentMethod is null)
        {
            return Result.Fail(PaymentMethodErrors.NotFound);
        }

        // Archive payment method
        Result<PaymentMethod> result = paymentMethod.Archive(dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
