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

    public static string? SchoolName(string value) =>
        Between(value, 3, 80) ? null : "school name must be 3-80 characters";

    public static string? Address(string value) =>
        Between(value, 5, 120) ? null : "address must be 5-120 characters";

    /// <summary>
    /// Deliberately shallow: enough structure to catch a typo, not an attempt
    /// to implement RFC 5322.
    /// </summary>
    public static string? Email(string value)
    {
        const string Bad = "email must look like name@example.com";

        var parts = value.Split('@');
        if (parts.Length != 2)
        {
            return Bad;
        }

        var (local, domain) = (parts[0], parts[1]);
        if (local.Length == 0 || domain.Length == 0)
        {
            return Bad;
        }

        var dot = domain.LastIndexOf('.');
        return dot <= 0 || domain.Length - dot - 1 < 2 ? Bad : null;
    }

    public static string? Phone(string value)
    {
        if (!PhoneShape.IsMatch(value))
        {
            return "phone may only contain digits and + - ( ) spaces";
        }

        var digits = value.Count(char.IsAsciiDigit);
        return digits is >= 7 and <= 15 ? null : "phone must contain 7-15 digits";
    }

    public static string? QuestionText(string value) =>
        Between(value, 5, 200) ? null : "question text must be 5-200 characters";

    public static string? AnswerText(string value) =>
        Between(value, 1, 100) ? null : "answer must be 1-100 characters";

    public static string? CourseTitle(string value) =>
        Between(value, 3, 60) ? null : "course title must be 3-60 characters";

    public static string? GradeLabel(string value) =>
        Between(value, 1, 30) ? null : "grade label must be 1-30 characters";
}
