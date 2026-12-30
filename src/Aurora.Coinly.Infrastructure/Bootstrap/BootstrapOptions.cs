namespace Aurora.Coinly.Infrastructure.Bootstrap;

public sealed class BootstrapOptions
{
    public const string SectionName = "Bootstrap";

    // Without an email there is nothing to seed: the section is optional once the user exists.
    public string? FirstUserEmail { get; init; }

    // Only needed to create the user, so it can be removed after the first start.
    public string? FirstUserPassword { get; init; }

    public string FirstUserFirstName { get; init; } = "First";

    public string FirstUserLastName { get; init; } = "User";
}
