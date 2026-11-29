namespace Aurora.Coinly.Application.Abstractions.Behaviors;

internal static class PerformanceBehavior
{
    private static readonly TimeSpan LongRunningThreshold = TimeSpan.FromMilliseconds(500);
    private const string LongRunningMessage = "Long-running request {RequestName} ({ElapsedMilliseconds} milliseconds)";

    internal sealed class CommandHandler<TCommand, TResponse>(
        ICommandHandler<TCommand, TResponse> innerHandler,
        ILogger<CommandHandler<TCommand, TResponse>> logger) : ICommandHandler<TCommand, TResponse>
        where TCommand : ICommand<TResponse>
    {
        public async Task<Result<TResponse>> Handle(
            TCommand command,
            CancellationToken cancellationToken)
        {
            long startTimestamp = Stopwatch.GetTimestamp();

            try
            {
                return await innerHandler.Handle(command, cancellationToken);
            }
            finally
            {
                LogIfLongRunning(logger, typeof(TCommand).Name, startTimestamp);
            }
        }
    }

    internal sealed class CommandBaseHandler<TCommand>(
        ICommandHandler<TCommand> innerHandler,
        ILogger<CommandBaseHandler<TCommand>> logger) : ICommandHandler<TCommand>
        where TCommand : ICommand
    {
        public async Task<Result> Handle(
            TCommand command,
            CancellationToken cancellationToken)
        {
            long startTimestamp = Stopwatch.GetTimestamp();

            try
            {
                return await innerHandler.Handle(command, cancellationToken);
            }
            finally
            {
                LogIfLongRunning(logger, typeof(TCommand).Name, startTimestamp);
            }
        }
    }

    internal sealed class QueryHandler<TQuery, TResponse>(
        IQueryHandler<TQuery, TResponse> innerHandler,
        ILogger<QueryHandler<TQuery, TResponse>> logger) : IQueryHandler<TQuery, TResponse>
        where TQuery : IQuery<TResponse>
    {
        public async Task<Result<TResponse>> Handle(
            TQuery query,
            CancellationToken cancellationToken)
        {
            long startTimestamp = Stopwatch.GetTimestamp();

            try
            {
                return await innerHandler.Handle(query, cancellationToken);
            }
            finally
            {
                LogIfLongRunning(logger, typeof(TQuery).Name, startTimestamp);
            }
        }
    }

    // Runs in a finally block, so a request that times out and throws is reported too.
    private static void LogIfLongRunning(ILogger logger, string requestName, long startTimestamp)
    {
        TimeSpan elapsed = Stopwatch.GetElapsedTime(startTimestamp);

        if (elapsed > LongRunningThreshold && logger.IsEnabled(LogLevel.Warning))
        {
            logger.LogWarning(LongRunningMessage, requestName, (long)elapsed.TotalMilliseconds);
        }
    }
}
