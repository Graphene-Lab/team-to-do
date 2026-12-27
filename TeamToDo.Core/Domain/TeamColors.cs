namespace TeamToDo.Core.Domain;

/// <summary>
/// Palette of the team colours: very light pastels, meant to be painted as a background behind
/// the team's cards and pages. The saturated colours used before are mapped to their pastel
/// counterpart, so teams already saved change appearance without touching the stored state.
/// </summary>
public static class TeamColors
{
    /// <summary>The selectable pastel colours, in order.</summary>
    public static readonly IReadOnlyList<string> Palette = new[]
    {
        "#E8F5E9", // mint green
        "#E3F2FD", // light blue
        "#FFF3E0", // apricot
        "#F3E5F5", // lilac
        "#FFEBEE", // light rose
        "#FFFDE7", // light yellow
        "#E0F7FA", // aqua
        "#ECEFF1"  // blue grey
    };

    /// <summary>The colour of a new team when none is chosen.</summary>
    public const string Default = "#E3F2FD";

    private static readonly Dictionary<string, string> Legacy = new(StringComparer.OrdinalIgnoreCase)
    {
        ["#2E7D5B"] = "#E8F5E9",
        ["#4A90E2"] = "#E3F2FD",
        ["#B3261E"] = "#FFEBEE",
        ["#8D6E00"] = "#FFFDE7",
        ["#6A1B9A"] = "#F3E5F5",
        ["#00838F"] = "#E0F7FA"
    };

    /// <summary>The colour to paint a team with: a legacy saturated colour becomes its pastel.</summary>
    public static string Normalize(string color)
    {
        if (string.IsNullOrWhiteSpace(color))
            return Default;
        var trimmed = color.Trim();
        return Legacy.TryGetValue(trimmed, out var pastel) ? pastel : trimmed;
    }
}
