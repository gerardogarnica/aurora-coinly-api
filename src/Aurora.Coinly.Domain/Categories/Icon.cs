using System.Text.RegularExpressions;

namespace Aurora.Coinly.Domain.Categories;

public sealed partial record Icon : IValueObject
{
    public const int MaxLength = 50;
    public const string Pattern = "^[a-z0-9]+(-[a-z0-9]+)*$";

    public string Value { get; init; }

    private Icon(string value) => Value = value;

    public static Result<Icon> Create(string icon)
    {
        if (string.IsNullOrWhiteSpace(icon))
        {
            return Result.Fail<Icon>(IconErrors.Required);
        }

        icon = icon.Trim();

        if (icon.Length > MaxLength)
        {
            return Result.Fail<Icon>(IconErrors.TooLong);
        }

        if (!IconRegex().IsMatch(icon))
        {
            return Result.Fail<Icon>(IconErrors.InvalidFormat);
        }

        return new Icon(icon);
    }

    public static implicit operator string(Icon icon) => icon.Value;

    public override string ToString() => Value;

    [GeneratedRegex(Pattern, RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex IconRegex();
}
