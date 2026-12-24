namespace Aurora.Coinly.Application.Methods.SetDefault;

internal sealed class SetDefaultPaymentMethodHandler(
    ICoinlyDbContext dbContext,
    IUserContext userContext,
    IDateTimeService dateTimeService) : ICommandHandler<SetDefaultPaymentMethodCommand>
{
    public async Task<Result> Handle(
        SetDefaultPaymentMethodCommand command,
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

        // Get existing default method
        var defaultMethod = await dbContext
            .PaymentMethods
            .SingleOrDefaultAsync(x => x.UserId == userContext.UserId && x.IsDefault && !x.IsArchived, cancellationToken);

        if (defaultMethod is not null && defaultMethod.Id != paymentMethod.Id)
        {
            defaultMethod.SetAsNotDefault(dateTimeService.UtcNow);
        }

        // Set as default
        var result = paymentMethod.SetAsDefault(dateTimeService.UtcNow);

        if (!result.IsSuccessful)
        {
            return Result.Fail(result.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }
}
