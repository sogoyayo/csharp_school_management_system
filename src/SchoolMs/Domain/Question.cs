using System.Diagnostics;
using System.Text.RegularExpressions;

namespace SchoolMs.Domain;

/// <summary>
/// A question is exactly one of three shapes, each carrying different data.
/// </summary>
/// <remarks>
/// Rust expresses that as an enum with payloads. C# has no sealed-hierarchy
/// keyword, so the closest equivalent is an abstract record whose only
/// constructor is private: nothing outside this file can derive from it, which
/// makes the three nested records the whole of the type. A <c>switch</c>
/// expression over them still needs a discard arm, and that arm throws — the
/// same guard the other ports write as <c>unreachable()</c>.
/// </remarks>
public abstract record QuestionKind
{
    private QuestionKind()
    {
    }

    /// <summary>How this kind is described to the person answering it.</summary>
    public string Label => this switch
    {
        MultipleChoice => "multiple choice",
        TrueFalse => "true / false",
        FillInGap => "fill in the gap",
        _ => throw new UnreachableException($"unhandled question kind: {this}"),
    };

    public sealed record MultipleChoice(IReadOnlyList<string> Options, int Correct) : QuestionKind;

    public sealed record TrueFalse(bool Correct) : QuestionKind;

    public sealed record FillInGap(IReadOnlyList<string> Accepted) : QuestionKind;
}

/// <summary>What a student typed, in whichever shape the question called for.</summary>
public abstract record Answer
{
    private Answer()
    {
    }

    public sealed record Choice(int Index) : Answer;

    public sealed record Bool(bool Value) : Answer;

    public sealed record Text(string Value) : Answer;
}

public sealed record Question(string Prompt, QuestionKind Kind)
{
    /// <summary>
    /// Marks one answer.
    /// </summary>
    /// <remarks>
    /// A shape mismatch — a boolean answer to a multiple-choice question — is
    /// simply wrong rather than an error. The CLI can only produce matching
    /// shapes, so that arm exists to keep the method total.
    /// </remarks>
    public bool IsCorrect(Answer answer) => Kind switch
    {
        QuestionKind.MultipleChoice mcq =>
            answer is Answer.Choice choice && choice.Index == mcq.Correct,
        QuestionKind.TrueFalse trueFalse =>
            answer is Answer.Bool given && given.Value == trueFalse.Correct,
        QuestionKind.FillInGap gap =>
            answer is Answer.Text typed
            && Questions.Normalise(typed.Value).Length > 0
            && gap.Accepted.Any(a => string.Equals(
                Questions.Normalise(a),
                Questions.Normalise(typed.Value),
                StringComparison.Ordinal)),
        _ => throw new UnreachableException($"unhandled question kind: {Kind}"),
    };

    /// <summary>The right answer as plain text. Staff-facing.</summary>
    public string ExpectedAnswer() => Kind switch
    {
        QuestionKind.MultipleChoice mcq =>
            mcq.Correct >= 0 && mcq.Correct < mcq.Options.Count
                ? mcq.Options[mcq.Correct]
                : "(none)",
        QuestionKind.TrueFalse trueFalse => trueFalse.Correct ? "true" : "false",
        QuestionKind.FillInGap gap => gap.Accepted.Count > 0 ? gap.Accepted[0] : "(none)",
        _ => throw new UnreachableException($"unhandled question kind: {Kind}"),
    };
}

/// <summary>Building questions, and levelling the ground before marking them.</summary>
public static partial class Questions
{
    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace { get; }

    [GeneratedRegex(@"[.,!?;:]+$")]
    private static partial Regex TrailingPunctuation { get; }

    public static Question MultipleChoice(
        string prompt,
        IReadOnlyList<string> options,
        int correct) => new(prompt, new QuestionKind.MultipleChoice(options, correct));

    public static Question TrueFalse(string prompt, bool correct) =>
        new(prompt, new QuestionKind.TrueFalse(correct));

    public static Question FillInGap(string prompt, params string[] accepted) =>
        new(prompt, new QuestionKind.FillInGap(accepted));

    /// <summary>
    /// Levels the playing field between what a student typed and what is
    /// expected: trims, lowercases, collapses runs of whitespace and drops
    /// trailing sentence punctuation.
    /// </summary>
    /// <remarks>
    /// <c>" Smart  Contract. "</c> and <c>"smart contract"</c> are the same
    /// answer, because marking somebody wrong over a stray full stop is a bug,
    /// not rigour.
    /// </remarks>
    public static string Normalise(string raw)
    {
        var text = TrailingPunctuation.Replace(raw.Trim().ToLowerInvariant(), string.Empty).Trim();
        return string.Join(' ', Whitespace.Split(text).Where(part => part.Length > 0));
    }
}
