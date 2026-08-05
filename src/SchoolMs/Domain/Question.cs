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
