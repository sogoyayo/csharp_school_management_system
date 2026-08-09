using SchoolMs.Domain;

namespace SchoolMs.Cli;

/// <summary>One row of a numbered menu: what the user sees, and what it means.</summary>
public sealed record Option<T>(string Label, T Value);

/// <summary>
/// The terminal handle every portal is given.
/// </summary>
/// <remarks>
/// Bundles the reader and writer so portals take one object instead of
/// threading two around, while staying general enough to drive the whole
/// interactive surface from a string in a test.
///
/// The <c>Try</c> methods follow the C# convention rather than returning null:
/// a portal asks whether the action succeeded and gets the value out at the
/// same time, which works uniformly for <see cref="TeacherId"/> and
/// <see cref="string"/> alike — where a nullable return would have needed two
/// overloads.
/// </remarks>
public sealed class Term(ILines lines, IOutput output)
{
    public void Say(string text) => Input.Emit(output, text);

    public T Ask<T>(string label, Func<string, T> parse, Func<T, string?>? validate = null) =>
        Input.PromptParse(lines, output, label, parse, validate);

    public string AskText(string label, Validator? validate = null) =>
        Input.PromptText(lines, output, label, validate);

    public string? AskOptional(string label) => Input.PromptOptional(lines, output, label);

    public int AskInt(string label, int low, int high) =>
        Input.PromptInt(lines, output, label, low, high);

    public int AskChoice(string label, int max) => Input.PromptChoice(lines, output, label, max);

    public bool AskConfirm(string label) => Input.Confirm(lines, output, label);
}
