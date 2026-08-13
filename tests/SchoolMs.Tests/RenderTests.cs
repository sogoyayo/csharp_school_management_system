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

    [Fact]
    public void TellAPassingStudentTheyMayStillImprove()
    {
        var shown = Render.RetakeAdvice(Outcome(), 'A');

        Assert.Contains("passed with 70 (C, Good)", shown, StringComparison.Ordinal);
        Assert.Contains("Think you can do better", shown, StringComparison.Ordinal);
    }

    [Fact]
    public void TellATopScorerThereIsNothingLeftToGain()
    {
        var shown = Render.RetakeAdvice(Outcome(100, 'A', "Distinction"), 'A');

        Assert.Contains("Outstanding", shown, StringComparison.Ordinal);
        Assert.Contains("nothing left to gain", shown, StringComparison.Ordinal);
    }

    [Fact]
    public void TreatAnUnknownTopLetterAsAnOrdinaryPass() => Assert.Contains(
        "Think you can do better", Render.RetakeAdvice(Outcome(), null), StringComparison.Ordinal);

    [Fact]
    public void KeyTheTiersOffTheCoursesOwnScale()
    {
        var strict = Grades.Build(
            [Grades.Of('P', "Pass", 80, 100), Grades.Of('F', "Fail", 0, 79)], 80);

        var shown = Render.RetakeAdvice(
            Outcome(70, 'F', "Fail", 80, passed: false), Grades.TopLetter(strict));

        Assert.Contains("below the pass mark of 80", shown, StringComparison.Ordinal);
    }

    [Fact]
    public void WarnEveryRetakeTierThatAWorseAttemptStillCounts()
    {
        string[] advice =
        [
            Render.RetakeAdvice(Outcome(30, passed: false), 'A'),
            Render.RetakeAdvice(Outcome(), 'A'),
            Render.RetakeAdvice(Outcome(letter: 'A'), 'A'),
        ];

        foreach (var line in advice)
        {
            Assert.Contains("replaces", line, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void ShowASchoolProfileWithItsCounts()
    {
        var svc = Fixtures.NewServices();
        var at = Fixtures.NewSchool(svc);
        Fixtures.TeacherFor(svc, at, "RUST", "Bola Ade");
        Fixtures.StudentIn(svc, at, "Dami Ola", "RUST");

        var shown = Render.SchoolProfile(svc.Store.GetSchool(at));

        Assert.Contains("Web3 Academy", shown, StringComparison.Ordinal);
        Assert.Contains("Ada Obi (MGR-001)", shown, StringComparison.Ordinal);
        Assert.Contains("courses   5   teachers 1   students 1", shown, StringComparison.Ordinal);
    }

    [Fact]
    public void ShowAGradingScaleHighestBandFirstWithThePassMark()
    {
        var lines = Render.GradingTable(Grades.DefaultScale()).TrimEnd('\n').Split('\n');

        Assert.Equal(7, lines.Length);
        Assert.Equal("  A   90-100  Distinction", lines[0]);
        Assert.Equal("  pass mark: 50", lines[^1]);
    }

    [Fact]
    public void ShowADashWhereThereIsNoScore()
    {
        var shown = Render.ResultLine(Result(null, null, attempts: 0, passed: false));

        Assert.Contains("- (-)", shown, StringComparison.Ordinal);
        Assert.Contains("not sat", shown, StringComparison.Ordinal);
    }

    [Fact]
    public void NameEachStanding()
    {
        Assert.Contains(
            "GRADUATED", Render.ResultLine(Result(graduated: true)), StringComparison.Ordinal);
        Assert.Contains(
            "passed, awaiting clearance", Render.ResultLine(Result()), StringComparison.Ordinal);
        Assert.Contains(
            "failed", Render.ResultLine(Result(30, 'F', passed: false)), StringComparison.Ordinal);
    }

    [Fact]
    public void LineUpColumnsAcrossDifferentCodesAndScores()
    {
        var a = Render.ResultLine(Result(5));
        var b = Render.ResultLine(Result(100, code: "SOLIDITY"));

        Assert.Equal(
            a.IndexOf("attempts", StringComparison.Ordinal),
            b.IndexOf("attempts", StringComparison.Ordinal));
    }

    [Fact]
    public void AnnounceAGraduate()
    {
        var shown = Render.StudentReport(
            new StudentReport(new StudentId(1), "Dami Ola", [], true, []));

        Assert.Contains("Dami Ola (STU-001)", shown, StringComparison.Ordinal);
        Assert.Contains("** GRADUATED from this school **", shown, StringComparison.Ordinal);
    }

    [Fact]
    public void ListEveryReasonAStudentHasNotGraduated()
    {
        var shown = Render.StudentReport(new StudentReport(
            new StudentId(1),
            "Dami Ola",
            [],
            false,
            ["RUST — quiz not sat yet", "WEB3 — scored 20"]));

        Assert.Contains("Not yet graduated", shown, StringComparison.Ordinal);
        Assert.Contains("    - RUST — quiz not sat yet", shown, StringComparison.Ordinal);
        Assert.Contains("    - WEB3 — scored 20", shown, StringComparison.Ordinal);
    }

    [Fact]
    public void RenderARealReportEndToEnd()
    {
        var svc = Fixtures.NewServices();
        var at = Fixtures.NewSchool(svc);
        var teacher = Fixtures.TeacherFor(svc, at, "RUST", "Bola Ade");
        var student = Fixtures.StudentIn(svc, at, "Dami Ola", "RUST");
        Fixtures.Sit(svc, at, student, "RUST", 8);
        svc.Marking.MarkGraduated(at, teacher, student, Fixtures.Code("RUST"));

        var shown = Render.StudentReport(svc.Reporting.StudentReport(at, student));

        Assert.Contains("RUST", shown, StringComparison.Ordinal);
        Assert.Contains(" 80 (B)", shown, StringComparison.Ordinal);
        Assert.Contains("GRADUATED", shown, StringComparison.Ordinal);
    }
}
