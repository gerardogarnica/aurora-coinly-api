namespace Aurora.Coinly.Application.Abstractions.Behaviors;

internal static class LoggingBehavior
{
    internal sealed class CommandHandler<TCommand, TResponse>(
        ICommandHandler<TCommand, TResponse> innerHandler,
        ILogger<CommandHandler<TCommand, TResponse>> logger) : ICommandHandler<TCommand, TResponse>
        where TCommand : ICommand<TResponse>
    {
        public async Task<Result<TResponse>> Handle(
            TCommand command,
            CancellationToken cancellationToken)
        {
            LogProcessing(logger, typeof(TCommand).Name, command);

            Result<TResponse> result = await innerHandler.Handle(command, cancellationToken);

            LogProcessed(logger, typeof(TCommand).Name, result);

            return result;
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
            LogProcessing(logger, typeof(TCommand).Name, command);

            Result result = await innerHandler.Handle(command, cancellationToken);

            LogProcessed(logger, typeof(TCommand).Name, result);

            return result;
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
            LogProcessing(logger, typeof(TQuery).Name, query);

            Result<TResponse> result = await innerHandler.Handle(query, cancellationToken);

            LogProcessed(logger, typeof(TQuery).Name, result);

            return result;
        }
    }

    private static void LogProcessing<TRequest>(ILogger logger, string requestName, TRequest request)
    {
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Processing request {RequestName} {Request}", requestName, request);
        }
    }

    private static void LogProcessed(ILogger logger, string requestName, Result result)
    {
        if (result.IsSuccessful)
        {
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("Request {RequestName} processed successfully", requestName);
            }

            return;
        }

        // Validation, not found, conflict and authentication errors are expected outcomes, not faults.
        LogLevel level = result.Error.ErrorType == BaseErrorType.Failure ? LogLevel.Error : LogLevel.Warning;

        if (logger.IsEnabled(level))
        {
            logger.Log(
                level,
                "Request {RequestName} failed with {ErrorCode}: {ErrorMessage}",
                requestName,
                result.Error.Code,
                result.Error.Message);
        }
    }
}
