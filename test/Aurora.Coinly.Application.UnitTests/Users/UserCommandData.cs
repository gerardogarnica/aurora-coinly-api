namespace Aurora.Coinly.Application.UnitTests.Users;

internal static class UserCommandData
{
    public const string EmailAddress = "john.doe@example.com";
    public const string FirstName = "John";
    public const string LastName = "Doe";
    public const string PasswordHash = "hashed_password_123";
    public static readonly DateTime UtcNow = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public static User GetUser()
    {
        Email email = Email.Create(EmailAddress).Value;
        return User.Create(FirstName, LastName, email, Password.Create(PasswordHash).Value, UtcNow).Value;
    }
}
