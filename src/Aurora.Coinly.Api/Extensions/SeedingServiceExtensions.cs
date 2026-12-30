using Aurora.Coinly.Application.Abstractions.Time;
using Aurora.Coinly.Domain.Users;
using Aurora.Coinly.Infrastructure.Bootstrap;
using Microsoft.Extensions.Options;

namespace Aurora.Coinly.Api.Extensions;

internal static class SeedingServiceExtensions
{
    internal static async Task SeedBootstrapUserAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        IServiceProvider services = scope.ServiceProvider;

        BootstrapOptions options = services.GetRequiredService<IOptions<BootstrapOptions>>().Value;
        ILogger logger = services.GetRequiredService<ILoggerFactory>()
            .CreateLogger("Aurora.Coinly.Api.Bootstrap.FirstUserSeeder");

        if (string.IsNullOrWhiteSpace(options.FirstUserEmail))
        {
            logger.LogInformation("No bootstrap user is configured. Skipping seeding.");
            return;
        }

        // Email.Create normalizes the address, so the lookup compares the same value that is stored.
        Result<Email> emailResult = Email.Create(options.FirstUserEmail);
        EnsureSuccess(emailResult);
        string emailValue = emailResult.Value.Value;

        await using var dbContext = services.GetRequiredService<ApplicationDbContext>();

        bool userExists = await dbContext.Users.AnyAsync(u => u.Email.Value == emailValue);

        if (userExists)
        {
            logger.LogInformation("Bootstrap user already exists. Skipping seeding.");
            return;
        }

        if (string.IsNullOrWhiteSpace(options.FirstUserPassword))
        {
            throw new InvalidOperationException(
                $"{BootstrapOptions.SectionName}:{nameof(BootstrapOptions.FirstUserPassword)} is required to create the first user.");
        }

        IPasswordHasher passwordHasher = services.GetRequiredService<IPasswordHasher>();
        IDateTimeService dateTimeService = services.GetRequiredService<IDateTimeService>();

        string passwordHash = passwordHasher.HashPassword(options.FirstUserPassword);
        Result<Password> passwordResult = Password.Create(passwordHash);
        EnsureSuccess(passwordResult);

        Result<User> userResult = User.Create(
            firstName: options.FirstUserFirstName,
            lastName: options.FirstUserLastName,
            email: emailResult.Value,
            password: passwordResult.Value,
            createdOnUtc: dateTimeService.UtcNow);

        EnsureSuccess(userResult);

        User firstUser = userResult.Value;
        dbContext.Users.Add(firstUser);

        await dbContext.SaveChangesAsync();

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Seeded first user with email {FirstUserEmail}.", emailValue);
        }
    }

    private static void EnsureSuccess(Result result)
    {
        if (!result.IsSuccessful)
        {
            throw new InvalidOperationException(
                $"Failed to seed the first user: {result.Error.Code} - {result.Error.Message}");
        }
    }
}
