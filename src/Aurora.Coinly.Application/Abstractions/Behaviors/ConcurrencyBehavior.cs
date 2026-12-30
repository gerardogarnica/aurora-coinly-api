namespace Aurora.Coinly.Application.Abstractions.Behaviors;

// Innermost decorator: the row changed between the handler's read and its write (xmin changed), so
// nothing was saved. It never retries: repeating a transfer sent twice would move the money twice.
// A handler that needs another answer catches the exception itself, as RefreshTokenHandler does.
internal static class ConcurrencyBehavior
{
    internal sealed class CommandHandler<TCommand, TResponse>(
        ICommandHandler<TCommand, TResponse> innerHandler) : ICommandHandler<TCommand, TResponse>
        where TCommand : ICommand<TResponse>
    {
        public async Task<Result<TResponse>> Handle(
            TCommand command,
            CancellationToken cancellationToken)
        {
            try
            {
                return await innerHandler.Handle(command, cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                return Result.Fail<TResponse>(ConcurrencyErrors.ConcurrentUpdate);
            }
        }
    }

    internal sealed class CommandBaseHandler<TCommand>(
        ICommandHandler<TCommand> innerHandler) : ICommandHandler<TCommand>
        where TCommand : ICommand
    {
        public async Task<Result> Handle(
            TCommand command,
            CancellationToken cancellationToken)
        {
            try
            {
                return await innerHandler.Handle(command, cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                return Result.Fail(ConcurrencyErrors.ConcurrentUpdate);
            }
        }
    }
}
