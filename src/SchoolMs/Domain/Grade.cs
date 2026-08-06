namespace SchoolMs.Domain;

/// <summary>One row of a scale, inclusive at both ends.</summary>
public sealed record Band(char Letter, string Label, int Min, int Max)
{
    public bool Contains(int score) => score >= Min && score <= Max;
}

/// <summary>Bands sorted descending by <see cref="Band.Min"/>, covering 0..100.</summary>
public sealed record GradingTemplate(IReadOnlyList<Band> Bands, int PassMark);

/// <summary>
/// Grading scales.
/// </summary>
/// <remarks>
/// Each course owns a scale that its teacher may edit, which makes
/// <see cref="Build"/> the most safety-critical method in the program: a scale
/// with a gap or an overlap in it silently mis-grades every student in the
/// course, and nothing downstream would notice. So the builder is the only
/// sanctioned way to make one, and it refuses anything that does not cover
/// <c>0..100</c> exactly once.
///
/// Grades are never stored — only raw scores are. A letter is derived through
/// whatever scale the course holds <em>now</em>, so editing a scale re-grades
/// the whole course instantly and a stale grade is not representable.
/// </remarks>
public static class Grades
{
    /// <summary>
    /// Returned by <see cref="GradeFor"/> only if the internal invariant were
    /// ever violated. Keeping it as a value rather than a throw means a bug
    /// here degrades to a visible <c>?</c> rather than killing the session.
    /// </summary>
    public static Band Unclassified { get; } = Of('?', "unclassified", 0, 100);

    public static Band Of(char letter, string label, int min, int max) =>
        new(char.ToUpperInvariant(letter), label, min, max);
}
