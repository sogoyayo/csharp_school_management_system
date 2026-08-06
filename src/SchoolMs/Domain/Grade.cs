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

    /// <summary>Validates a candidate scale and takes ownership of it.</summary>
    public static GradingTemplate Build(IReadOnlyList<Band> candidate, int passMark)
    {
        if (candidate.Count < 2)
        {
            throw new TooFewBandsException(candidate.Count);
        }

        foreach (var band in candidate)
        {
            if (band.Min > band.Max)
            {
                throw new InvertedBandException(band.Letter, band.Min, band.Max);
            }
        }

        var seen = new HashSet<char>();
        foreach (var band in candidate)
        {
            if (!seen.Add(band.Letter))
            {
                throw new DuplicateLetterException(band.Letter);
            }
        }

        // Highest band first, so the scale reads the way it is printed.
        var ordered = candidate.OrderByDescending(b => b.Min).ToList();

        var highest = ordered.Max(b => b.Max);
        if (highest != 100)
        {
            throw new MissingCeilingException(highest);
        }

        var lowest = ordered.Min(b => b.Min);
        if (lowest != 0)
        {
            throw new MissingFloorException(lowest);
        }

        // Walk neighbouring pairs: the lower band must stop exactly one point
        // below where the upper one starts.
        for (var i = 0; i + 1 < ordered.Count; i++)
        {
            var (upper, lower) = (ordered[i], ordered[i + 1]);
            if (lower.Max >= upper.Min)
            {
                throw new OverlapException(upper.Letter, lower.Letter, upper.Min);
            }

            if (lower.Max + 1 != upper.Min)
            {
                throw new GapException(lower.Max, upper.Min);
            }
        }

        if (passMark is < 0 or > 100)
        {
            throw new PassMarkOutOfRangeException(passMark);
        }

        // A pass mark inside a band would split it: two students sharing a
        // letter, one passing and one not.
        if (!ordered.Any(b => b.Min == passMark))
        {
            var containing = ordered.FirstOrDefault(b => b.Contains(passMark))?.Letter ?? '?';
            throw new PassMarkOffBoundaryException(passMark, containing);
        }

        return new GradingTemplate(ordered, passMark);
    }

    /// <summary>
    /// The scale every course starts with.
    /// </summary>
    /// <remarks>
    /// Ten questions worth ten points each means scores are always multiples
    /// of ten, so the bands are cut on multiples of ten too — otherwise a band
    /// like <c>45..49</c> could never be awarded to anyone.
    /// </remarks>
    public static GradingTemplate DefaultScale() => Build(
        [
            Of('A', "Distinction", 90, 100),
            Of('B', "Very good", 80, 89),
            Of('C', "Good", 70, 79),
            Of('D', "Credit", 60, 69),
            Of('E', "Pass", 50, 59),
            Of('F', "Fail", 0, 49),
        ],
        50);

    /// <summary>Total by construction: the bands cover 0..100 and the score is clamped.</summary>
    public static Band GradeFor(GradingTemplate template, int score)
    {
        var clamped = Math.Clamp(score, 0, 100);
        return template.Bands.FirstOrDefault(b => b.Contains(clamped)) ?? Unclassified;
    }

    public static bool Passed(GradingTemplate template, int score) => score >= template.PassMark;

    /// <summary>
    /// Bands no student could ever be awarded, given that scores only land on
    /// multiples of <paramref name="step"/>. Advisory, not an error — an
    /// unusual scale may be deliberate.
    /// </summary>
    public static IReadOnlyList<char> UnreachableBands(GradingTemplate template, int step)
    {
        if (step <= 0)
        {
            return [];
        }

        return template.Bands
            .Where(b => !Enumerable.Range(b.Min, b.Max - b.Min + 1).Any(s => s % step == 0))
            .Select(b => b.Letter)
            .ToList();
    }

    /// <summary>The highest grade on this scale, for the closing quiz message.</summary>
    public static char? TopLetter(GradingTemplate template) =>
        template.Bands.Count > 0 ? template.Bands[0].Letter : null;
}
