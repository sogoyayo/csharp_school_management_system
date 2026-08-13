using SchoolMs.Cli;
using SchoolMs.Domain;
using SchoolMs.Services;

namespace SchoolMs.Tests;

public sealed class RenderTests
{
    private static QuizOutcome Outcome(
        int score = 70,
        char letter = 'C',
        string label = "Good",
        int passMark = 50,
        bool passed = true) =>
        new(1, score, letter, label, passMark, passed, null, score, false);

    private static CourseResult Result(
        int? score = 70,
        char? letter = 'C',
        int attempts = 1,
        bool passed = true,
        bool graduated = false,
        string code = "RUST") =>
        new(
            Fixtures.Code(code),
            "Rust Programming",
            null,
            attempts,
            score,
            score,
            letter,
            "Good",
            50,
            passed,
            graduated);

    [Fact]
    public void DrawABannerOfEvenWidth()
    {
        var lines = Render.Banner.TrimEnd('\n').Split('\n');

        Assert.Equal(3, lines.Length);
        Assert.Single(lines.Select(l => l.Length).Distinct());
        Assert.Equal(46, lines[0].Length);
    }

    [Fact]
    public void DrawARuleOfTheSameWidthWhateverTheTitle()
    {
        var widths = new[] { "Courses", "A", "Grading templates" }
            .Select(t => Render.Rule(t).Trim('\n').Length)
            .Distinct()
            .ToList();

        Assert.Single(widths);
        Assert.Equal(48, widths[0]);
        Assert.Contains(
            new string('a', 60), Render.Rule(new string('a', 60)), StringComparison.Ordinal);
    }

    [Fact]
    public void LineUpCourseRowsWhateverTheCodeLength()
    {
        var shortCode = Render.CourseLine(new Course(Fixtures.Code("GO"), "Go", []));
        var longCode = Render.CourseLine(new Course(Fixtures.Code("SOLIDITY"), "Solidity", []));

        Assert.Equal(
            shortCode.IndexOf("Go", StringComparison.Ordinal),
            longCode.IndexOf("Solidity", StringComparison.Ordinal));
    }

    [Fact]
    public void ShowACoursesStateAndTeacher()
    {
        var open = new Course(
            Fixtures.Code("RUST"),
            "Rust",
            [.. Enumerable.Range(0, 10).Select(_ => Questions.TrueFalse("s", true))]);

        Assert.Contains("10 questions", Render.CourseLine(open), StringComparison.Ordinal);
        Assert.Contains("unassigned", Render.CourseLine(open), StringComparison.Ordinal);

        open.Teacher = new TeacherId(1);
        Assert.Contains("TCH-001", Render.CourseLine(open), StringComparison.Ordinal);

        var draft = new Course(Fixtures.Code("COBOL"), "COBOL", [Questions.TrueFalse("s", true)]);
        Assert.Contains("draft, 1/10 questions", Render.CourseLine(draft), StringComparison.Ordinal);
    }

    [Fact]
    public void TickACorrectAnswerAndCrossAWrongOne()
    {
        var question = Questions.MultipleChoice("Which keyword?", ["let", "mut"], 1);

        var right = Render.Verdict(question, new Answer.Choice(1));
        Assert.Contains(Render.Tick, right, StringComparison.Ordinal);
        Assert.Contains("Correct answer", right, StringComparison.Ordinal);

        var wrong = Render.Verdict(question, new Answer.Choice(0));
        Assert.Contains(Render.Cross, wrong, StringComparison.Ordinal);
        Assert.Contains("Incorrect answer", wrong, StringComparison.Ordinal);
    }

    [Fact]
    public void NeverLeakTheRightAnswerToTheStudent()
    {
        string[] shown =
        [
            Render.Verdict(
                Questions.MultipleChoice("Which keyword?", ["let", "mut"], 1), new Answer.Choice(0)),
            Render.Verdict(Questions.FillInGap("a smart ___", "contract"), new Answer.Text("token")),
            Render.Verdict(Questions.TrueFalse("s", true), new Answer.Bool(false)),
        ];

        foreach (var line in shown)
        {
            Assert.DoesNotContain("mut", line, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("contract", line, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("true", line, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void NumberAMultipleChoiceAnswerAsTheStudentSawIt() => Assert.Equal(
        "2) mut", Render.CorrectAnswer(Questions.MultipleChoice("?", ["let", "mut"], 1)));

    [Fact]
    public void RenderATrueFalseAnswer() =>
        Assert.Equal("false", Render.CorrectAnswer(Questions.TrueFalse("?", false)));

    [Fact]
    public void ListTheAlternativeGapSpellings()
    {
        Assert.Equal("NFT", Render.CorrectAnswer(Questions.FillInGap("?", "NFT")));
        Assert.Equal(
            "NFT   (also accepted: non-fungible token)",
            Render.CorrectAnswer(Questions.FillInGap("?", "NFT", "non-fungible token")));
    }

    [Fact]
    public void SaySoRatherThanCrashingOnAMalformedQuestion()
    {
        Assert.Equal("(none)", Render.CorrectAnswer(Questions.MultipleChoice("?", ["a"], 9)));
        Assert.Equal("(none)", Render.CorrectAnswer(Questions.FillInGap("?")));
    }

    [Fact]
    public void EncourageARetakeBelowThePassMarkWithBothNumbers()
    {
        var shown = Render.RetakeAdvice(Outcome(30, 'F', passed: false), 'A');

        Assert.Contains("scored 30, below the pass mark of 50", shown, StringComparison.Ordinal);
        Assert.Contains(
            "retake this quiz as many times as you need", shown, StringComparison.Ordinal);
    }
}
