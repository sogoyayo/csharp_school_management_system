namespace SchoolMs.Cli;

/// <summary>Returns the next line, or null at end of input.</summary>
public interface ILines
{
    string? ReadLine();
}

public interface IOutput
{
    void Write(string text);
}

/// <summary>
/// The real terminal.
/// </summary>
/// <remarks>
/// A thin wrapper on purpose: <see cref="Console"/> already reads a line
/// synchronously and returns null at end of input, which is exactly the
/// contract <see cref="ILines"/> asks for. The wrapper exists so the CLI
/// depends on the interface and the tests can supply a string instead.
/// </remarks>
public sealed class ConsoleLines : ILines
{
    public string? ReadLine() => Console.In.ReadLine();
}

public sealed class ConsoleOutput : IOutput
{
    public void Write(string text) => Console.Out.Write(text);
}

/// <summary>Canned input, for tests.</summary>
public sealed class StringLines : ILines
{
    private readonly string[] lines;
    private int index;

    public StringLines(string text) =>
        // A trailing newline should not produce a final empty line.
        lines = text.Length == 0
            ? []
            : text.TrimEnd('\n').Split('\n');

    public string? ReadLine() => index < lines.Length ? lines[index++] : null;
}

/// <summary>A reader that fails rather than ending — a closed terminal, say.</summary>
public sealed class FailingLines : ILines
{
    public string? ReadLine() => throw new IOException("terminal went away");
}

/// <summary>Collects output, for tests.</summary>
public sealed class StringOutput : IOutput
{
    private readonly System.Text.StringBuilder buffer = new();

    public string Shown => buffer.ToString();

    public void Write(string text) => buffer.Append(text);
}

/// <summary>An output that fails, standing in for a terminal that has gone.</summary>
public sealed class FailingOutput : IOutput
{
    public void Write(string text) => throw new IOException("pipe closed");
}
