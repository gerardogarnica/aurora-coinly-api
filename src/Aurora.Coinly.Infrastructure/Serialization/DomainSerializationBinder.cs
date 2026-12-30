using Newtonsoft.Json.Serialization;
using System.Collections.Frozen;
using System.Reflection;

namespace Aurora.Coinly.Infrastructure.Serialization;

// Outbox rows say which type to create ($type), so only the events of Domain and the value objects they
// carry are accepted. Names are looked up in a closed list: an unknown one is never loaded nor resolved.
internal sealed class DomainSerializationBinder : ISerializationBinder
{
    private static readonly Assembly DomainAssembly = typeof(IDomainEvent).Assembly;
    private static readonly string DomainAssemblyName = DomainAssembly.GetName().Name!;

    private static readonly FrozenDictionary<string, Type> AllowedTypes = DomainAssembly
        .GetTypes()
        .Where(type => type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false } &&
            (typeof(IDomainEvent).IsAssignableFrom(type) || typeof(IValueObject).IsAssignableFrom(type)))
        .ToFrozenDictionary(type => type.FullName!, StringComparer.Ordinal);

    public Type BindToType(string? assemblyName, string typeName) =>
        assemblyName == DomainAssemblyName && AllowedTypes.TryGetValue(typeName, out Type? type)
            ? type
            : throw NotAllowed($"{typeName}, {assemblyName}");

    // Rejects the same types on write, so an event that could never be read back fails when it is
    // raised for the first time, not later in the job.
    public void BindToName(Type serializedType, out string? assemblyName, out string? typeName)
    {
        if (serializedType.FullName is not { } fullName ||
            !AllowedTypes.TryGetValue(fullName, out Type? allowedType) ||
            allowedType != serializedType)
        {
            throw NotAllowed(serializedType.ToString());
        }

        assemblyName = DomainAssemblyName;
        typeName = fullName;
    }

    private static JsonSerializationException NotAllowed(string type) =>
        new($"Type '{type}' is not allowed in the outbox: only domain events and value objects are.");
}
