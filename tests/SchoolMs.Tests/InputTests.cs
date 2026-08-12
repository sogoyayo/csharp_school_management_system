using SchoolMs.Cli;
using SchoolMs.Domain;

namespace SchoolMs.Tests;

public sealed class InputTests
{
    private static (StringLines Lines, StringOutput Output) Console(string text) =>
        (new StringLines(text), new StringOutput());

    [Fact]
    public void HandBackLinesInOrderThenReportTheEnd()
    {
        var lines = new StringLines("one\ntwo\n");
        Assert.Equal("one", lines.ReadLine());
        Assert.Equal("two", lines.ReadLine());
        Assert.Null(lines.ReadLine());
        Assert.Null(lines.ReadLine());
    }

    [Fact]
    public void TreatAMissingTrailingNewlineAsAFinalLine()
    {
        var lines = new StringLines("only");
        Assert.Equal("only", lines.ReadLine());
        Assert.Null(lines.ReadLine());
    }

    [Fact]
    public void KeepBlankLinesTheUserActuallyTyped()
    {
        var lines = new StringLines("\n\nx\n");
        Assert.Equal(string.Empty, lines.ReadLine());
        Assert.Equal(string.Empty, lines.ReadLine());
        Assert.Equal("x", lines.ReadLine());
    }

    [Fact]
    public void ReportEmptyInputAsEndedImmediately() => Assert.Null(new StringLines("").ReadLine());

    [Fact]
    public void CollectEverythingWrittenToTheOutput()
    {
        var output = new StringOutput();
        output.Write("a");
        output.Write("b\n");

        Assert.Equal("ab\n", output.Shown);
        Assert.Equal(string.Empty, new StringOutput().Shown);
    }

    [Fact]
    public void ReturnTheTrimmedAnswerAndShowTheLabel()
    {
        var (lines, output) = Console("  Ada Obi  \n");
        Assert.Equal("Ada Obi", Input.PromptText(lines, output, "Full name"));
        Assert.Equal("Full name           > ", output.Shown);
    }

    [Fact]
    public void RePromptOnABlankLineThenAcceptTheNextAnswer()
    {
        var (lines, output) = Console("\n   \nAda Obi\n");
        Assert.Equal("Ada Obi", Input.PromptText(lines, output, "Full name"));
        Assert.Equal(
            2, output.Shown.Split("this field is required", StringSplitOptions.None).Length - 1);
    }

    [Fact]
    public void RePromptWithTheValidatorsOwnMessage()
    {
        var (lines, output) = Console("A\nAda Obi\n");
        Assert.Equal("Ada Obi", Input.PromptText(lines, output, "Full name", Validate.PersonName));
        Assert.Contains("! name must be 2-50 characters", output.Shown, StringComparison.Ordinal);
    }

    [Fact]
    public void RePromptWithTheParsersOwnMessage()
    {
        var (lines, output) = Console("nonsense\nSTU-007\n");
        Assert.Equal(
            new StudentId(7), Input.PromptParse(lines, output, "Student", StudentId.Parse));
        Assert.Contains(
            "! expected an ID starting with STU-", output.Shown, StringComparison.Ordinal);
    }

    [Fact]
    public void ThrowInputClosedAtEndOfInputRatherThanLooping()
    {
        var (lines, output) = Console("");
        Assert.Throws<InputClosedException>(() => Input.PromptText(lines, output, "Full name"));
    }

    [Fact]
    public void ThrowInputClosedWhenInputEndsMidRetry()
    {
        var (lines, output) = Console("\n");
        Assert.Throws<InputClosedException>(() => Input.PromptText(lines, output, "Full name"));
    }

    [Fact]
    public void ThrowInputClosedWhenTheReaderItselfFails()
    {
        Assert.Throws<InputClosedException>(
            () => Input.PromptText(new FailingLines(), new StringOutput(), "Full name"));
        Assert.Throws<InputClosedException>(() => Input.ReadLine(new FailingLines()));
    }
}
