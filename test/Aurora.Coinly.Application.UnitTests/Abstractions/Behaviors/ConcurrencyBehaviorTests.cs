using Aurora.Coinly.Application.Abstractions.Behaviors;
using Aurora.Coinly.Application.Abstractions.Messaging;
using Aurora.Coinly.Application.Categories.CreateSubcategory;
using Aurora.Coinly.Application.Transactions.Discard;
using NSubstitute.ExceptionExtensions;

namespace Aurora.Coinly.Application.UnitTests.Abstractions.Behaviors;

public sealed class ConcurrencyBehaviorTests
{
    private static readonly DiscardTransactionCommand Command = new(Guid.NewGuid());
    private static readonly CreateSubcategoryCommand CommandWithResponse = new(Guid.NewGuid(), "Fuel", BudgetType.Variable);

    private readonly ICommandHandler<DiscardTransactionCommand> _innerHandler =
        Substitute.For<ICommandHandler<DiscardTransactionCommand>>();

    private readonly ICommandHandler<CreateSubcategoryCommand, Guid> _innerHandlerWithResponse =
        Substitute.For<ICommandHandler<CreateSubcategoryCommand, Guid>>();

    private readonly ConcurrencyBehavior.CommandBaseHandler<DiscardTransactionCommand> _behavior;
    private readonly ConcurrencyBehavior.CommandHandler<CreateSubcategoryCommand, Guid> _behaviorWithResponse;

    public ConcurrencyBehaviorTests()
    {
        _behavior = new(_innerHandler);
        _behaviorWithResponse = new(_innerHandlerWithResponse);
    }

    [Fact]
    public async Task Should_ReturnConcurrentUpdateError_When_CommandConflicts()
    {
        // Arrange
        _innerHandler.Handle(Command, Arg.Any<CancellationToken>()).ThrowsAsync(new DbUpdateConcurrencyException());

        // Act
        Result result = await _behavior.Handle(Command, CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(ConcurrencyErrors.ConcurrentUpdate);
    }

    [Fact]
    public async Task Should_ReturnConcurrentUpdateError_When_CommandWithResponseConflicts()
    {
        // Arrange
        _innerHandlerWithResponse
            .Handle(CommandWithResponse, Arg.Any<CancellationToken>())
            .ThrowsAsync(new DbUpdateConcurrencyException());

        // Act
        Result<Guid> result = await _behaviorWithResponse.Handle(CommandWithResponse, CancellationToken.None);

        // Assert
        result.IsSuccessful.Should().BeFalse();
        result.Error.Should().Be(ConcurrencyErrors.ConcurrentUpdate);
    }

    [Fact]
    public async Task Should_ReturnHandlerResult_When_CommandDoesNotConflict()
    {
        // Arrange
        Result expected = Result.Fail(TransactionErrors.NotPlanned);
        _innerHandler.Handle(Command, Arg.Any<CancellationToken>()).Returns(expected);

        // Act
        Result result = await _behavior.Handle(Command, CancellationToken.None);

        // Assert
        result.Should().BeSameAs(expected);
    }

    [Fact]
    public async Task Should_ReturnHandlerResult_When_CommandWithResponseDoesNotConflict()
    {
        // Arrange
        Result<Guid> expected = Result.Ok(Guid.NewGuid());
        _innerHandlerWithResponse.Handle(CommandWithResponse, Arg.Any<CancellationToken>()).Returns(expected);

        // Act
        Result<Guid> result = await _behaviorWithResponse.Handle(CommandWithResponse, CancellationToken.None);

        // Assert
        result.Should().BeSameAs(expected);
    }

    // DbUpdateException is the base class: a unique index violation isn't a concurrent update
    [Fact]
    public async Task Should_Throw_When_CommandFailsForAnotherReason()
    {
        // Arrange
        _innerHandler.Handle(Command, Arg.Any<CancellationToken>()).ThrowsAsync(new DbUpdateException());

        // Act
        Func<Task> act = () => _behavior.Handle(Command, CancellationToken.None);

        // Assert
        await act.Should().ThrowExactlyAsync<DbUpdateException>();
    }

    [Fact]
    public async Task Should_Throw_When_CommandWithResponseFailsForAnotherReason()
    {
        // Arrange
        _innerHandlerWithResponse
            .Handle(CommandWithResponse, Arg.Any<CancellationToken>())
            .ThrowsAsync(new DbUpdateException());

        // Act
        Func<Task> act = () => _behaviorWithResponse.Handle(CommandWithResponse, CancellationToken.None);

        // Assert
        await act.Should().ThrowExactlyAsync<DbUpdateException>();
    }
}
