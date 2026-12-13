using TeamToDo.Core.Domain;

namespace TeamToDo.Core.Services;

/// <summary>The display name is mandatory: it is proposed from the operating system account and can be changed.</summary>
public static class DisplayNames
{
    public const int MaxLength = 60;

    /// <summary>Account names that say nothing about the person and are not proposed.</summary>
    private static readonly HashSet<string> Generic = new(StringComparer.OrdinalIgnoreCase)
    {
        "android", "root", "user", "default"
    };

    /// <summary>Proposes a name from the operating system account, or null when it is not usable.</summary>
    public static string Suggest(string osUserName)
    {
        var value = (osUserName ?? string.Empty).Trim();
        if (value.Length is < 2 or > MaxLength)
            return null;
        if (Generic.Contains(value))
            return null;
        if (!value.Any(char.IsLetter))
            return null;
        return char.ToUpperInvariant(value[0]) + value[1..];
    }

    /// <summary>Validates and trims the name chosen by the user.</summary>
    public static string Normalize(string name)
    {
        var value = (name ?? string.Empty).Trim();
        if (value.Length == 0)
            throw new DomainException(DomainError.DisplayNameRequired);
        return value.Length <= MaxLength ? value : value[..MaxLength];
    }
}
