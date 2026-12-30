using Aurora.Coinly.Application.Abstractions.Messaging;
using FluentValidation;
using NetArchTest.Rules;
using Shouldly;
using TestResult = NetArchTest.Rules.TestResult;

namespace Aurora.Coinly.ArchitectureTests;

public class ApplicationLayerTests : BaseTest
{
    private const string BehaviorsNamespace = "Aurora.Coinly.Application.Abstractions.Behaviors";

    // One entry per interface: chaining them with .Or() would leave the first branch unfiltered.
    public static TheoryData<Type> Requests =>
    [
        typeof(ICommand),
        typeof(ICommand<>),
        typeof(IQuery<>)
    ];

    public static TheoryData<Type, string> RequestSuffixes => new()
    {
        { typeof(ICommand), "Command" },
        { typeof(ICommand<>), "Command" },
        { typeof(IQuery<>), "Query" }
    };

    public static TheoryData<Type> Handlers =>
    [
        typeof(ICommandHandler<>),
        typeof(ICommandHandler<,>),
        typeof(IQueryHandler<,>)
    ];

    [Theory]
    [MemberData(nameof(Requests))]
    public void Request_Should_BeSealed(Type requestInterface)
    {
        PredicateList requests = SelectImplementations(requestInterface);

        requests.Should().BeSealed().GetResult().IsSuccessful.ShouldBeTrue();
    }

    [Theory]
    [MemberData(nameof(RequestSuffixes))]
    public void Request_Should_HaveSuffix(Type requestInterface, string suffix)
    {
        PredicateList requests = SelectImplementations(requestInterface);

        requests.Should().HaveNameEndingWith(suffix).GetResult().IsSuccessful.ShouldBeTrue();
    }

    [Theory]
    [MemberData(nameof(Handlers))]
    public void Handler_Should_BeSealed(Type handlerInterface)
    {
        PredicateList handlers = SelectImplementations(handlerInterface);

        handlers.Should().BeSealed().GetResult().IsSuccessful.ShouldBeTrue();
    }

    [Theory]
    [MemberData(nameof(Handlers))]
    public void Handler_ShouldNot_BePublic(Type handlerInterface)
    {
        PredicateList handlers = SelectImplementations(handlerInterface);

        handlers.Should().NotBePublic().GetResult().IsSuccessful.ShouldBeTrue();
    }

    [Theory]
    [MemberData(nameof(Handlers))]
    public void Handler_Should_BeNamedAfterItsRequest(Type handlerInterface)
    {
        // The behaviors decorate every handler, so they implement the interfaces too.
        Type[] handlers = [.. SelectImplementations(handlerInterface)
            .And()
            .DoNotResideInNamespace(BehaviorsNamespace)
            .GetTypes()];

        handlers.ShouldNotBeEmpty();

        string[] misnamed = [.. handlers
            .Select(handler => (Handler: handler, Request: GetRequestType(handler, handlerInterface)))
            .Where(x => x.Handler.Name != GetExpectedName(x.Request, "Handler"))
            .Select(x => $"{x.Handler.Name} handles {x.Request.Name}: expected {GetExpectedName(x.Request, "Handler")}")];

        misnamed.ShouldBeEmpty();
    }

    [Fact]
    public void Validator_Should_BeSealed()
    {
        PredicateList validators = SelectValidators();

        validators.Should().BeSealed().GetResult().IsSuccessful.ShouldBeTrue();
    }

    [Fact]
    public void Validator_ShouldNot_BePublic()
    {
        PredicateList validators = SelectValidators();

        validators.Should().NotBePublic().GetResult().IsSuccessful.ShouldBeTrue();
    }

    [Fact]
    public void Validator_Should_BeNamedAfterItsRequest()
    {
        Type[] validators = [.. SelectValidators().GetTypes()];

        string[] misnamed = [.. validators
            .Select(validator => (Validator: validator, Request: GetValidatedType(validator)))
            .Where(x => x.Validator.Name != GetExpectedName(x.Request, "Validator"))
            .Select(x => $"{x.Validator.Name} validates {x.Request.Name}: expected {GetExpectedName(x.Request, "Validator")}")];

        misnamed.ShouldBeEmpty();
    }

    [Fact]
    public void DomainEventHandlers_Should_BeSealed()
    {
        PredicateList handlers = SelectConcreteTypes(typeof(IDomainEventHandler<>));

        handlers.Should().BeSealed().GetResult().IsSuccessful.ShouldBeTrue();
    }

    [Fact]
    public void DomainEventHandlers_Should_HaveEventHandlerSuffix()
    {
        PredicateList handlers = SelectConcreteTypes(typeof(IDomainEventHandler<>));

        handlers.Should().HaveNameEndingWith("EventHandler").GetResult().IsSuccessful.ShouldBeTrue();
    }

    // A selector that matches nothing makes every rule pass, so each one must find at least one type.
    private static PredicateList SelectImplementations(Type contract)
    {
        PredicateList types = SelectConcreteTypes(contract);

        types.GetTypes().ShouldNotBeEmpty();

        return types;
    }

    // On its own, only for the domain event handlers: an event can have none
    private static PredicateList SelectConcreteTypes(Type contract) =>
        Types.InAssembly(ApplicationAssembly)
            .That()
            .ImplementInterface(contract)
            .And()
            .AreNotAbstract();

    private static PredicateList SelectValidators()
    {
        PredicateList validators = Types.InAssembly(ApplicationAssembly)
            .That()
            .Inherit(typeof(AbstractValidator<>))
            .And()
            .AreNotAbstract();

        validators.GetTypes().ShouldNotBeEmpty();

        return validators;
    }

    private static Type GetRequestType(Type handler, Type handlerInterface) =>
        handler
            .GetInterfaces()
            .First(i => i.IsGenericType && i.GetGenericTypeDefinition() == handlerInterface)
            .GetGenericArguments()[0];

    private static Type GetValidatedType(Type validator)
    {
        Type? type = validator;

        while (type is not null && !(type.IsGenericType && type.GetGenericTypeDefinition() == typeof(AbstractValidator<>)))
        {
            type = type.BaseType;
        }

        return type!.GetGenericArguments()[0];
    }

    // CreateWalletCommand → CreateWalletHandler / CreateWalletValidator
    private static string GetExpectedName(Type request, string suffix)
    {
        string useCase = request.Name;

        foreach (string requestSuffix in new[] { "Command", "Query" })
        {
            if (useCase.EndsWith(requestSuffix, StringComparison.Ordinal))
            {
                useCase = useCase[..^requestSuffix.Length];
                break;
            }
        }

        return useCase + suffix;
    }
}
