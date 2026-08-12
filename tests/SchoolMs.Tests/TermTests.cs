using SchoolMs.Cli;
using SchoolMs.Domain;

namespace SchoolMs.Tests;

public sealed class TermTests
{
    private static readonly Option<CourseCode>[] Options =
    [
        new("Rust", Fixtures.Code("RUST")),
        new("Web3", Fixtures.Code("WEB3")),
    ];

    [Fact]
    public void WriteWhatItIsTold()
    {
        var (term, output) = Fixtures.Console("");
        term.Say("hello\n");
        Assert.Equal("hello\n", output.Shown);
    }

    [Fact]
    public void ForwardEachKindOfPrompt()
    {
        var (term, _) = Fixtures.Console("Ada Obi\n\n3\ny\nRUST\n");

        Assert.Equal("Ada Obi", term.AskText("Name"));
        Assert.Null(term.AskOptional("Nickname"));
        Assert.Equal(3, term.AskInt("Pick", 1, 5));
        Assert.True(term.AskConfirm("Sure?"));
        Assert.Equal(Fixtures.Code("RUST"), term.Ask("Course", CourseCode.Parse));
    }

    [Fact]
    public void NumberTheItemsAndReturnTheChosenOne()
    {
        var (term, output) = Fixtures.Console("2\n");

        Assert.True(term.TryPick("Courses", Options, out var picked));
        Assert.Equal(Fixtures.Code("WEB3"), picked);
        Assert.Contains("1) Rust", output.Shown, StringComparison.Ordinal);
        Assert.Contains("2) Web3", output.Shown, StringComparison.Ordinal);
        Assert.Contains("0) cancel", output.Shown, StringComparison.Ordinal);
    }

    [Fact]
    public void ReportNothingChosenWhenTheUserCancels()
    {
        var (term, _) = Fixtures.Console("0\n");
        Assert.False(term.TryPick("Courses", Options, out _));
    }

    [Fact]
    public void SaySoAndAskNothingWhenThereIsNothingToPick()
    {
        var (term, output) = Fixtures.Console("");
        Assert.False(term.TryPick("Courses", Array.Empty<Option<CourseCode>>(), out _));
        Assert.Equal("  (nothing to choose from)\n", output.Shown);
    }

    [Fact]
    public void RefuseAnIndexPastTheLastItem()
    {
        var (term, output) = Fixtures.Console("3\n1\n");

        Assert.True(term.TryPick("Courses", Options, out var picked));
        Assert.Equal(Fixtures.Code("RUST"), picked);
        Assert.Contains("choose a number between 0 and 2", output.Shown, StringComparison.Ordinal);
    }

    [Fact]
    public void ReturnTheValueWhenTheActionSucceeds()
    {
        var (term, output) = Fixtures.Console("");
        Assert.True(term.TryReport(() => 42, out var value));
        Assert.Equal(42, value);
        Assert.Equal(string.Empty, output.Shown);
    }

    [Fact]
    public void ShowAnApplicationErrorAndCarryOn()
    {
        var (term, output) = Fixtures.Console("");

        Assert.False(term.TryReport<int>(
            () => throw new NotEnrolledException(new StudentId(1), Fixtures.Code("RUST")), out _));
        Assert.Contains(
            "x STU-001 is not enrolled in RUST", output.Shown, StringComparison.Ordinal);
    }

    [Fact]
    public void ReThrowAClosedTerminalRatherThanPrintingToIt()
    {
        var (term, _) = Fixtures.Console("");

        Assert.Throws<InputClosedException>(
            () => term.TryReport<int>(() => throw new InputClosedException(), out _));
        Assert.Throws<TooManyRetriesException>(
            () => term.TryReport<int>(() => throw new TooManyRetriesException("Field", 100), out _));
    }

    [Fact]
    public void ReThrowAnythingThatIsNotAnApplicationError()
    {
        var (term, _) = Fixtures.Console("");
        Assert.Throws<InvalidOperationException>(
            () => term.TryReport<int>(() => throw new InvalidOperationException("a real bug"), out _));
    }

    [Fact]
    public void ReportWhetherAVoidActionRan()
    {
        var (term, _) = Fixtures.Console("");
        Assert.True(term.ReportDone(() => { }));
        Assert.False(term.ReportDone(() => throw new AppException("refused")));
    }
}
