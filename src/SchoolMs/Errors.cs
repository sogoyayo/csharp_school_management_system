using SchoolMs.Domain;

namespace SchoolMs;

/// <summary>Why a grading scale was rejected.</summary>
/// <remarks>
/// Separate from <see cref="AppException"/> on purpose: a bad scale is caught
/// by the grading service and re-thrown as <see cref="InvalidTemplateException"/>,
/// so the layer that built it decides how to present it.
/// </remarks>
public abstract class TemplateException(string message) : Exception(message);

public sealed class TooFewBandsException(int count)
    : TemplateException($"a grading template needs at least 2 bands, got {count}")
{
    public int Count { get; } = count;
}

public sealed class InvertedBandException(char letter, int min, int max)
    : TemplateException($"band {letter} has min {min} above max {max}")
{
    public char Letter { get; } = letter;

    public int Min { get; } = min;

    public int Max { get; } = max;
}

public sealed class DuplicateLetterException(char letter)
    : TemplateException($"grade letter {letter} is used more than once")
{
    public char Letter { get; } = letter;
}

public sealed class GapException(int after, int before)
    : TemplateException($"gap in the scale: nothing covers {after + 1}..{before - 1}")
{
    public int After { get; } = after;

    public int Before { get; } = before;
}
