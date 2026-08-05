using System.Text.RegularExpressions;

namespace SchoolMs.Domain;

/// <summary>Returns null when the value is acceptable, or a message saying what is wrong.</summary>
public delegate string? Validator(string value);

/// <summary>
/// Field-shape rules.
/// </summary>
/// <remarks>
/// In the domain rather than the CLI so both layers apply the same definition
/// of "a name". The prompts use these to re-ask; the services use them to
/// refuse, which is what keeps a rule true even when reached by a path the
/// menus never offer.
/// </remarks>
public static partial class Validate
{
    private static bool Between(string value, int min, int max) =>
        value.Length >= min && value.Length <= max;

    [GeneratedRegex(@"^[\p{L} \-'.]+$")]
    private static partial Regex NameShape { get; }

    [GeneratedRegex(@"^[\d+\-() ]*$")]
    private static partial Regex PhoneShape { get; }

    public static string? PersonName(string value)
    {
        if (!Between(value, 2, 50))
        {
            return "name must be 2-50 characters";
        }

        return NameShape.IsMatch(value)
            ? null
            : "name may only contain letters, spaces, hyphens and apostrophes";
    }
}
