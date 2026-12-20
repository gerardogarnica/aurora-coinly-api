using Aurora.Coinly.Domain.Abstractions;
using Aurora.Coinly.Domain.Shared;
using NetArchTest.Rules;
using Shouldly;
using System.Reflection;
using System.Runtime.CompilerServices;
using TestResult = NetArchTest.Rules.TestResult;

namespace Aurora.Coinly.ArchitectureTests;

public class DomainLayerTests : BaseTest
{
    private const string AbstractionsNamespace = "Aurora.Coinly.Domain.Abstractions";
    private const string SharedNamespace = "Aurora.Coinly.Domain.Shared";
    private const string SystemAssemblyPrefix = "System.";
    private const string EventSuffix = "Event";
    private const string ErrorsSuffix = "Errors";
    private const string CreateMethodName = "Create";
    private const string CloneMethodName = "<Clone>$";
    private const string InitOnlyMarker = "System.Runtime.CompilerServices.IsExternalInit";

    // Money is a positional record: its primary constructor is public by design and it is
    // built with `new`, not through a factory.
    private static readonly Type[] PositionalValueObjects = [typeof(Money)];

    // Currency is a closed catalog (Usd, Eur) resolved through FromCode, so it has no Create.
    private static readonly Type[] CatalogValueObjects = [typeof(Currency)];

    [Fact]
    public void Domain_Should_OnlyReference_FrameworkAssemblies()
    {
        // The domain project carries no PackageReference at all: it must stay free of
        // EF Core, FluentValidation, ASP.NET and anything else outside the BCL.
        List<string> failingReferences =
        [
            .. DomainAssembly
                .GetReferencedAssemblies()
                .Select(assembly => assembly.Name ?? string.Empty)
                .Where(name => !name.StartsWith(SystemAssemblyPrefix, StringComparison.Ordinal))
        ];

        failingReferences.ShouldBeEmpty();
    }

    [Fact]
    public void BaseEntities_Should_BeSealed()
    {
        TestResult testResult = Types.InAssembly(DomainAssembly)
            .That()
            .Inherit(typeof(BaseEntity))
            .And()
            .AreNotAbstract()
            .Should()
            .BeSealed()
            .GetResult();

        testResult.IsSuccessful.ShouldBeTrue();
    }

    [Fact]
    public void BaseEntities_ShouldHave_PrivateParameterlessConstructor()
    {
        IEnumerable<Type> entityTypes = Types.InAssembly(DomainAssembly)
            .That()
            .Inherit(typeof(BaseEntity))
            .And()
            .AreNotAbstract()
            .GetTypes();

        List<Type> failingTypes = [];
        foreach (Type entityType in entityTypes)
        {
            ConstructorInfo[] constructors = entityType.GetConstructors(BindingFlags.NonPublic |
                                                                        BindingFlags.Instance);

            if (!constructors.Any(c => c.IsPrivate && c.GetParameters().Length == 0))
            {
                failingTypes.Add(entityType);
            }
        }

        failingTypes.ShouldBeEmpty();
    }

    [Fact]
    public void BaseEntities_ShouldHave_StaticCreateMethod()
    {
        IEnumerable<Type> entityTypes = Types.InAssembly(DomainAssembly)
            .That()
            .Inherit(typeof(BaseEntity))
            .And()
            .AreNotAbstract()
            .GetTypes();

        List<Type> failingTypes = [];
        foreach (Type entityType in entityTypes)
        {
            MethodInfo? createMethod = entityType.GetMethod(
                CreateMethodName,
                BindingFlags.Public | BindingFlags.Static);

            if (createMethod == null)
            {
                failingTypes.Add(entityType);
            }
        }

        failingTypes.ShouldBeEmpty();
    }

    [Fact]
    public void BaseEntities_ShouldNot_HavePublicSetters()
    {
        IEnumerable<Type> entityTypes = Types.InAssembly(DomainAssembly)
            .That()
            .Inherit(typeof(BaseEntity))
            .And()
            .AreNotAbstract()
            .GetTypes();

        List<string> failingMembers = [];
        foreach (Type entityType in entityTypes)
        {
            IEnumerable<PropertyInfo> properties = entityType
                .GetProperties(BindingFlags.Public | BindingFlags.Instance);

            foreach (PropertyInfo property in properties)
            {
                MethodInfo? setter = property.SetMethod;

                if (setter?.IsPublic == true && !IsInitOnly(setter))
                {
                    failingMembers.Add($"{entityType.Name}.{property.Name}");
                }
            }
        }

        failingMembers.ShouldBeEmpty();
    }

    [Fact]
    public void DomainEvents_Should_BeSealed()
    {
        List<string> failingTypes =
        [
            .. GetDomainEventTypes()
                .Where(t => !t.IsSealed)
                .Select(t => t.Name)
        ];

        failingTypes.ShouldBeEmpty();
    }

    [Fact]
    public void DomainEvents_Should_HaveEventSuffix()
    {
        List<string> failingTypes =
        [
            .. GetDomainEventTypes()
                .Where(t => !t.Name.EndsWith(EventSuffix, StringComparison.Ordinal))
                .Select(t => t.Name)
        ];

        failingTypes.ShouldBeEmpty();
    }

    [Fact]
    public void DomainEvents_Should_InheritDomainEvent()
    {
        List<string> failingTypes =
        [
            .. GetDomainEventTypes()
                .Where(t => !t.IsSubclassOf(typeof(DomainEvent)))
                .Select(t => t.Name)
        ];

        failingTypes.ShouldBeEmpty();
    }

    [Fact]
    public void Errors_Should_BeStaticAndHaveErrorsSuffix()
    {
        List<Type> publicClasses = [.. GetDomainTypes().Where(t => t.IsClass)];

        List<string> failingTypes =
        [
            .. publicClasses
                .Where(t => t.Name.EndsWith(ErrorsSuffix, StringComparison.Ordinal) && !IsStaticClass(t))
                .Select(t => $"{t.Name} (should be static)"),
            .. publicClasses
                .Where(t => IsStaticClass(t) && !t.Name.EndsWith(ErrorsSuffix, StringComparison.Ordinal))
                .Select(t => $"{t.Name} (static class should have the '{ErrorsSuffix}' suffix)")
        ];

        failingTypes.ShouldBeEmpty();
    }

    [Fact]
    public void Errors_Should_ExposeOnlyBaseErrorFields()
    {
        IEnumerable<Type> errorTypes = GetDomainTypes()
            .Where(t => IsStaticClass(t) && t.Name.EndsWith(ErrorsSuffix, StringComparison.Ordinal));

        List<string> failingMembers = [];
        foreach (Type errorType in errorTypes)
        {
            string expectedPrefix = string.Concat(
                errorType.Name.AsSpan(0, errorType.Name.Length - ErrorsSuffix.Length),
                ".");

            MemberInfo[] members = errorType.GetMembers(
                BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);

            foreach (MemberInfo member in members)
            {
                // A parameterized error (TransactionErrors.InvalidPaymentDate) is a factory
                // method; its code can't be read without arguments, so only its type is checked.
                if (member is MethodInfo method && method.ReturnType == typeof(BaseError))
                {
                    continue;
                }

                if (member is not FieldInfo field)
                {
                    failingMembers.Add($"{errorType.Name}.{member.Name} (only static readonly BaseError fields or static methods returning BaseError are allowed)");
                    continue;
                }

                if (!field.IsInitOnly || field.FieldType != typeof(BaseError))
                {
                    failingMembers.Add($"{errorType.Name}.{field.Name} (should be a static readonly BaseError)");
                    continue;
                }

                if (field.GetValue(null) is BaseError error
                    && !error.Code.StartsWith(expectedPrefix, StringComparison.Ordinal))
                {
                    failingMembers.Add($"{errorType.Name}.{field.Name} (code '{error.Code}' should start with '{expectedPrefix}')");
                }
            }
        }

        failingMembers.ShouldBeEmpty();
    }

    [Fact]
    public void ValueObjects_Should_BeSealedRecordsWithPrivateConstructorAndCreateFactory()
    {
        List<Type> valueObjectTypes =
        [
            .. GetDomainTypes()
                .Where(t => !t.IsInterface && typeof(IValueObject).IsAssignableFrom(t))
        ];

        List<string> failingTypes = [];
        foreach (Type valueObjectType in valueObjectTypes)
        {
            if (!valueObjectType.IsSealed || !IsRecord(valueObjectType))
            {
                failingTypes.Add($"{valueObjectType.Name} (should be a sealed record)");
            }

            if (PositionalValueObjects.Contains(valueObjectType))
            {
                continue;
            }

            ConstructorInfo[] constructors = valueObjectType.GetConstructors(
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

            if (Array.Exists(constructors, c => c.IsPublic))
            {
                failingTypes.Add($"{valueObjectType.Name} (should not expose a public constructor)");
            }

            if (CatalogValueObjects.Contains(valueObjectType))
            {
                continue;
            }

            MethodInfo? createMethod = valueObjectType.GetMethod(
                CreateMethodName,
                BindingFlags.Public | BindingFlags.Static);

            if (createMethod is null || !ReturnsResultOf(createMethod, valueObjectType))
            {
                failingTypes.Add($"{valueObjectType.Name} (should expose a public static Create returning Result<{valueObjectType.Name}>)");
            }
        }

        valueObjectTypes.ShouldNotBeEmpty();
        failingTypes.ShouldBeEmpty();
    }

    [Fact]
    public void ValueObjects_Should_BeMarkedWithValueObjectInterface()
    {
        List<string> failingTypes =
        [
            .. GetDomainTypes()
                .Where(t => IsRecord(t)
                    && t.Namespace?.StartsWith(AbstractionsNamespace, StringComparison.Ordinal) != true
                    && !typeof(IDomainEvent).IsAssignableFrom(t)
                    && !typeof(IValueObject).IsAssignableFrom(t))
                .Select(t => $"{t.Name} (domain record should implement {nameof(IValueObject)})")
        ];

        failingTypes.ShouldBeEmpty();
    }

    [Fact]
    public void Records_Should_ImplementValueObject()
    {
        // Completeness net: a new value object that forgets the marker would otherwise
        // silently drop out of the value object tests instead of failing them.
        List<Type> records = [.. GetPublicDomainTypes()
            .Where(IsRecord)
            .Where(t => t.Namespace != typeof(IValueObject).Namespace)];

        List<Type> failingTypes = [.. records
            .Where(t => !typeof(IDomainEvent).IsAssignableFrom(t))
            .Where(t => !typeof(IValueObject).IsAssignableFrom(t))];

        records.ShouldNotBeEmpty();
        failingTypes.ShouldBeEmpty();
    }

    [Fact]
    public void Enums_ShouldNot_ResideInSharedNamespace()
    {
        List<string> failingTypes =
        [
            .. GetDomainTypes()
                .Where(t => t.IsEnum && string.Equals(t.Namespace, SharedNamespace, StringComparison.Ordinal))
                .Select(t => t.Name)
        ];

        failingTypes.ShouldBeEmpty();
    }



    private static List<Type> GetPublicDomainTypes() => [.. DomainAssembly
        .GetTypes()
        .Where(t => t.IsPublic && !t.IsNested && !t.IsDefined(typeof(CompilerGeneratedAttribute)))];

    // NetArchTest's ImplementInterface only sees interfaces a type declares itself, and the
    // events get IDomainEvent from the DomainEvent base class, so it would select nothing.
    private static List<Type> GetDomainEventTypes()
    {
        List<Type> eventTypes =
        [
            .. DomainAssembly
                .GetTypes()
                .Where(t => !t.IsAbstract && !t.IsInterface && typeof(IDomainEvent).IsAssignableFrom(t))
        ];

        eventTypes.ShouldNotBeEmpty();
        return eventTypes;
    }

    private static IEnumerable<Type> GetDomainTypes() =>
        DomainAssembly
            .GetTypes()
            .Where(t => t.IsPublic
                && !t.IsNested
                && !t.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false));

    private static bool IsStaticClass(Type type) => type is { IsClass: true, IsAbstract: true, IsSealed: true };

    private static bool IsRecord(Type type) =>
        type.GetMethod(CloneMethodName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance) is not null;

    private static bool IsInitOnly(MethodInfo setter) =>
        Array.Exists(
            setter.ReturnParameter.GetRequiredCustomModifiers(),
            modifier => string.Equals(modifier.FullName, InitOnlyMarker, StringComparison.Ordinal));

    private static bool ReturnsResultOf(MethodInfo method, Type valueObjectType) =>
        method.ReturnType.IsGenericType
            && method.ReturnType.GetGenericTypeDefinition() == typeof(Result<>)
            && method.ReturnType.GetGenericArguments()[0] == valueObjectType;
}