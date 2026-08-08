using SchoolMs.Domain;

namespace SchoolMs.Cli;

/// <summary>
/// Validated, end-of-input-safe terminal reading.
/// </summary>
/// <remarks>
/// Everything the user types enters the program through here, which takes
/// <see cref="ILines"/> and <see cref="IOutput"/> rather than reaching for
/// <see cref="Console"/> — that is what lets the tests drive it with canned
/// input and assert on the behaviour that would otherwise hang a terminal.
///
/// Two structural guards live here. A null from
/// <see cref="ILines.ReadLine"/> means end of input; treating it as "empty
/// input" is the classic way a prompt loop spins forever, so here it becomes
/// <see cref="InputClosedException"/> and unwinds cleanly. And every loop is
/// bounded by <see cref="MaxAttempts"/>, so a validator nothing can satisfy
/// reports that instead of hanging.
/// </remarks>
public static class Input
{
    /// <summary>
    /// Ceiling on re-prompts for a single field. Generous for a human, fatal
    /// for an infinite loop.
    /// </summary>
    public const int MaxAttempts = 100;

    /// <summary>
    /// Reads one line, or throws if input has ended.
    /// </summary>
    /// <remarks>
    /// A read error is treated exactly like end of input — from the caller's
    /// point of view there is no meaningful difference, and both must end the
    /// loop.
    /// </remarks>
    public static string ReadLine(ILines lines)
    {
        string? line;
        try
        {
            line = lines.ReadLine();
        }
        catch (IOException)
        {
            throw new InputClosedException();
        }

        return line ?? throw new InputClosedException();
    }

    /// <summary>A failed write means the terminal is gone; there is nowhere left to report.</summary>
    public static void Emit(IOutput output, string text)
    {
        try
        {
            output.Write(text);
        }
        catch (IOException)
        {
            throw new InputClosedException();
        }
    }

    /// <summary>Prompts until the input parses <em>and</em> satisfies the validator.</summary>
    public static T PromptParse<T>(
        ILines lines,
        IOutput output,
        string label,
        Func<string, T> parse,
        Func<T, string?>? validate = null)
    {
        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            Emit(output, Labelled(label));
            var raw = ReadLine(lines).Trim();

            if (raw.Length == 0)
            {
                Emit(output, "  ! this field is required\n");
                continue;
            }

            T parsed;
            try
            {
                parsed = parse(raw);
            }
            catch (Exception problem) when (problem is not InputClosedException)
            {
                Emit(output, $"  ! {problem.Message}\n");
                continue;
            }

            var message = validate?.Invoke(parsed);
            if (message is null)
            {
                return parsed;
            }

            Emit(output, $"  ! {message}\n");
        }

        throw new TooManyRetriesException(label, MaxAttempts);
    }

    /// <summary>Prompts for free text subject to a validator.</summary>
    public static string PromptText(
        ILines lines,
        IOutput output,
        string label,
        Validator? validate = null) =>
        PromptParse(lines, output, label, raw => raw, validate is null ? null : v => validate(v));

    /// <summary>
    /// Prompts for free text, allowing an empty response (returned as null).
    /// Used where blank genuinely means something.
    /// </summary>
    public static string? PromptOptional(ILines lines, IOutput output, string label)
    {
        Emit(output, Labelled(label));
        var raw = ReadLine(lines).Trim();
        return raw.Length == 0 ? null : raw;
    }

    /// <summary>
    /// Prompts for an integer in <c>low..high</c> inclusive. Bounds are
    /// checked here so no caller ever indexes a list with a number a human
    /// typed.
    /// </summary>
    public static int PromptInt(ILines lines, IOutput output, string label, int low, int high) =>
        PromptParse(
            lines,
            output,
            label,
            raw => int.TryParse(raw, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value)
                ? value
                : throw new FormatException("that is not a whole number"),
            value => value >= low && value <= high
                ? null
                : $"choose a number between {low} and {high}");

    /// <summary>Prompts for a menu selection in <c>0..max</c>, where 0 means back.</summary>
    public static int PromptChoice(ILines lines, IOutput output, string label, int max) =>
        PromptInt(lines, output, label, 0, max);

    /// <summary>Yes/no prompt. Accepts y, yes, n, no in any case.</summary>
    public static bool Confirm(ILines lines, IOutput output, string label)
    {
        var answer = PromptText(
            lines,
            output,
            label,
            value => IsYes(value) || IsNo(value) ? null : "please answer y or n");

        return IsYes(answer);
    }

    private static string Labelled(string label) => $"{label,-20}> ";

    private static bool IsYes(string value) =>
        value.Equals("y", StringComparison.OrdinalIgnoreCase)
        || value.Equals("yes", StringComparison.OrdinalIgnoreCase);

    private static bool IsNo(string value) =>
        value.Equals("n", StringComparison.OrdinalIgnoreCase)
        || value.Equals("no", StringComparison.OrdinalIgnoreCase);
}
