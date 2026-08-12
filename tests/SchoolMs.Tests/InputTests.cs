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

    [Fact]
    public void ThrowInputClosedWhenTheOutputHasGone()
    {
        Assert.Throws<InputClosedException>(
            () => Input.PromptText(new StringLines("Ada Obi\n"), new FailingOutput(), "Full name"));
        Assert.Throws<InputClosedException>(() => Input.Emit(new FailingOutput(), "x"));
    }

    [Fact]
    public void GiveUpRatherThanHangingWhenNothingCanSatisfyTheValidator()
    {
        StringLines Endless() => new(string.Concat(Enumerable.Repeat("x\n", Input.MaxAttempts + 5)));
        void Impossible() =>
            Input.PromptText(Endless(), new StringOutput(), "Field", _ => "never good");

        var problem = Assert.Throws<TooManyRetriesException>(Impossible);
        Assert.Equal(Input.MaxAttempts, problem.Limit);
        Assert.Equal("Field", problem.Label);
    }

    [Fact]
    public void BoundTheRetryLoopSoABrokenValidatorFailsLoudly() =>
        Assert.Equal(100, Input.MaxAttempts);

    [Fact]
    public void ReturnNullForABlankOptionalAnswer()
    {
        var (lines, output) = Console("\n");
        Assert.Null(Input.PromptOptional(lines, output, "Nickname"));
    }

    [Fact]
    public void ReturnTheTrimmedOptionalAnswerOtherwise()
    {
        var (lines, output) = Console("  Ada  \n");
        Assert.Equal("Ada", Input.PromptOptional(lines, output, "Nickname"));
    }

    [Fact]
    public void EndAnOptionalPromptCleanlyAtEndOfInput()
    {
        var (lines, output) = Console("");
        Assert.Throws<InputClosedException>(() => Input.PromptOptional(lines, output, "Nickname"));
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("1.5")]
    [InlineData("1e3")]
    [InlineData("--1")]
    [InlineData(" ")]
    public void RePromptOnSomethingThatIsNotAWholeNumber(string raw)
    {
        var (lines, output) = Console($"{raw}\n3\n");
        Assert.Equal(3, Input.PromptInt(lines, output, "Pick", 1, 5));
    }

    [Theory]
    [InlineData("1\n", 1)]
    [InlineData("5\n", 5)]
    [InlineData("0\n5\n", 5)]
    [InlineData("6\n5\n", 5)]
    [InlineData("-1\n5\n", 5)]
    public void AcceptBothBoundsAndRefuseJustOutsideThem(string typed, int expected)
    {
        var (lines, output) = Console(typed);
        Assert.Equal(expected, Input.PromptInt(lines, output, "Pick", 1, 5));
    }

    [Fact]
    public void NameTheRangeItWants()
    {
        var (lines, output) = Console("9\n3\n");
        Input.PromptInt(lines, output, "Pick", 1, 5);
        Assert.Contains("choose a number between 1 and 5", output.Shown, StringComparison.Ordinal);
    }

    [Fact]
    public void LetAMenuChoiceBeZeroForBack()
    {
        var (lines, output) = Console("0\n");
        Assert.Equal(0, Input.PromptChoice(lines, output, "select", 4));
    }

    [Fact]
    public void RefuseAMenuChoicePastTheLastItem()
    {
        var (lines, output) = Console("5\n4\n");
        Assert.Equal(4, Input.PromptChoice(lines, output, "select", 4));
    }

    [Theory]
    [InlineData("y", true)]
    [InlineData("Y", true)]
    [InlineData("yes", true)]
    [InlineData("YES", true)]
    [InlineData("n", false)]
    [InlineData("N", false)]
    [InlineData("no", false)]
    [InlineData("No", false)]
    public void ReadYesAndNoInAnyCase(string typed, bool expected)
    {
        var (lines, output) = Console($"{typed}\n");
        Assert.Equal(expected, Input.Confirm(lines, output, "Sure?"));
    }

    [Fact]
    public void RePromptOnAnythingThatIsNotYesOrNo()
    {
        var (lines, output) = Console("maybe\ny\n");
        Assert.True(Input.Confirm(lines, output, "Sure?"));
        Assert.Contains("please answer y or n", output.Shown, StringComparison.Ordinal);
    }
}
