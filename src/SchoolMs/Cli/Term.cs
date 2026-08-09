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

    /// <summary>
    /// Prints a numbered list and reports whether the user chose something, as
    /// opposed to taking the always-present cancel option.
    /// </summary>
    /// <remarks>
    /// Every list in the program goes through here, so indices are bounds
    /// checked in exactly one place.
    /// </remarks>
    public bool TryPick<T>(string title, IReadOnlyList<Option<T>> items, out T value)
    {
        value = default!;
        if (items.Count == 0)
        {
            Say("  (nothing to choose from)\n");
            return false;
        }

        Say($"\n{title}\n");
        for (var i = 0; i < items.Count; i++)
        {
            Say($"  {i + 1}) {items[i].Label}\n");
        }

        Say("  0) cancel\n");

        var choice = AskChoice("select", items.Count);
        if (choice == 0)
        {
            return false;
        }

        value = items[choice - 1].Value;
        return true;
    }

    /// <summary>
    /// Runs an action, showing a service refusal and carrying on.
    /// </summary>
    /// <remarks>
    /// Input failures are re-thrown instead: if the terminal has gone away
    /// there is no point printing to it, and a bounded-retry failure means a
    /// bug worth surfacing rather than swallowing.
    /// </remarks>
    public bool TryReport<T>(Func<T> action, out T value)
    {
        value = default!;
        try
        {
            value = action();
            return true;
        }
        catch (InputClosedException)
        {
            throw;
        }
        catch (TooManyRetriesException)
        {
            throw;
        }
        catch (AppException problem)
        {
            Say($"  x {problem.Message}\n");
            return false;
        }
    }

    /// <summary>Void-returning variant: reports true when the action ran.</summary>
    public bool ReportDone(Action action) => TryReport<bool>(
        () =>
        {
            action();
            return true;
        },
        out _);
}
