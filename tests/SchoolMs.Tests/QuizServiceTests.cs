using SchoolMs.Domain;
using SchoolMs.Services;

namespace SchoolMs.Tests;

public sealed class QuizServiceTests
{
    private static (SchoolServices Svc, SchoolCode School, TeacherId Teacher, StudentId Student)
        Enrolled()
    {
        var svc = Fixtures.NewServices();
        var school = Fixtures.NewSchool(svc);
        var teacher = Fixtures.TeacherFor(svc, school, "RUST", "Bola Ade");
        var student = Fixtures.StudentIn(svc, school, "Dami Ola", "RUST");
        return (svc, school, teacher, student);
    }

    [Fact]
    public void HandOutTheCoursesQuestions()
    {
        var (svc, school, _, student) = Enrolled();
        Assert.Equal(
            Course.QuestionsPerCourse,
            svc.Quiz.Paper(school, student, Fixtures.Code("RUST")).Count);
    }

    [Fact]
    public void CountAttemptsFromOne()
    {
        var (svc, school, _, student) = Enrolled();
        Assert.Equal(1, svc.Quiz.NextAttemptNumber(school, student, Fixtures.Code("RUST")));
        Fixtures.Sit(svc, school, student, "RUST", 5);
        Assert.Equal(2, svc.Quiz.NextAttemptNumber(school, student, Fixtures.Code("RUST")));
    }

    [Fact]
    public void AnswerAttemptOneForASchoolThatDoesNotExistRatherThanThrowing() => Assert.Equal(
        1,
        Fixtures.NewServices().Quiz.NextAttemptNumber(
            new SchoolCode(1), new StudentId(1), Fixtures.Code("RUST")));

    [Fact]
    public void ScoreGradeAndReportThePassMark()
    {
        var (svc, school, _, student) = Enrolled();
        var outcome = Fixtures.Sit(svc, school, student, "RUST", 8);

        Assert.Equal(1, outcome.AttemptNumber);
        Assert.Equal(80, outcome.Score);
        Assert.Equal('B', outcome.Letter);
        Assert.Equal("Very good", outcome.Label);
        Assert.Equal(50, outcome.PassMark);
        Assert.True(outcome.Passed);
        Assert.Null(outcome.PreviousScore);
        Assert.Equal(80, outcome.BestScore);
        Assert.False(outcome.GraduationRevoked);
    }

    [Fact]
    public void MarkAScoreBelowThePassMarkAsFailed()
    {
        var (svc, school, _, student) = Enrolled();
        var outcome = Fixtures.Sit(svc, school, student, "RUST", 4);

        Assert.Equal(40, outcome.Score);
        Assert.Equal('F', outcome.Letter);
        Assert.False(outcome.Passed);
    }

    [Fact]
    public void LetARetakeSupersedeEvenWhenItIsWorse()
    {
        var (svc, school, _, student) = Enrolled();
        Fixtures.Sit(svc, school, student, "RUST", 9);
        var retake = Fixtures.Sit(svc, school, student, "RUST", 3);

        Assert.Equal(2, retake.AttemptNumber);
        Assert.Equal(30, retake.Score);
        Assert.Equal(90, retake.PreviousScore);
        Assert.Equal(90, retake.BestScore);
        Assert.Equal(30, svc.Store.GetSchool(school).LiveScore(student, Fixtures.Code("RUST")));
    }

    [Fact]
    public void AllowUnlimitedRetakesKeepingEveryAttempt()
    {
        var (svc, school, _, student) = Enrolled();
        foreach (var right in new[] { 1, 2, 3, 4, 5 })
        {
            Fixtures.Sit(svc, school, student, "RUST", right);
        }

        var log = svc.Store.GetSchool(school).Attempts(student, Fixtures.Code("RUST"));
        Assert.Equal(5, log?.Count);
        Assert.Equal([10, 20, 30, 40, 50], log!.All.Select(a => a.Score));
    }

    [Fact]
    public void RevokeAGraduationWhenARetakeDropsBelowTheBar()
    {
        var (svc, school, teacher, student) = Enrolled();
        Fixtures.Sit(svc, school, student, "RUST", 8);
        svc.Marking.MarkGraduated(school, teacher, student, Fixtures.Code("RUST"));

        var retake = Fixtures.Sit(svc, school, student, "RUST", 2);

        Assert.True(retake.GraduationRevoked);
        Assert.False(svc.Store.GetSchool(school).IsGraduated(student, Fixtures.Code("RUST")));
    }

    [Fact]
    public void LeaveAGraduationAloneWhenTheRetakeStillPasses()
    {
        var (svc, school, teacher, student) = Enrolled();
        Fixtures.Sit(svc, school, student, "RUST", 9);
        svc.Marking.MarkGraduated(school, teacher, student, Fixtures.Code("RUST"));

        var retake = Fixtures.Sit(svc, school, student, "RUST", 6);

        Assert.False(retake.GraduationRevoked);
        Assert.True(svc.Store.GetSchool(school).IsGraduated(student, Fixtures.Code("RUST")));
    }

    [Fact]
    public void RefuseACourseTheStudentIsNotEnrolledIn()
    {
        var (svc, school, _, student) = Enrolled();

        Assert.Throws<NotEnrolledException>(
            () => svc.Quiz.Eligibility(school, student, Fixtures.Code("WEB3")));
        Assert.Throws<NotEnrolledException>(
            () => svc.Quiz.Paper(school, student, Fixtures.Code("WEB3")));
        Assert.Throws<NotEnrolledException>(
            () => Fixtures.Sit(svc, school, student, "WEB3", 5));
    }

    [Fact]
    public void RefuseADraftCourse()
    {
        var (svc, school, _, student) = Enrolled();
        svc.School.CreateCourse(
            school,
            Fixtures.Code("COBOL"),
            "COBOL Basics",
            [Questions.TrueFalse("statement", true), Questions.TrueFalse("another", false)]);

        Assert.Throws<CourseNotOpenException>(
            () => svc.Quiz.Paper(school, student, Fixtures.Code("COBOL")));
    }

    [Fact]
    public void RefuseAStudentFromAnotherSchool()
    {
        var (svc, _, _, student) = Enrolled();
        var other = Fixtures.NewSchool(svc, "Lagos Tech");

        Assert.Throws<WrongSchoolException>(
            () => svc.Quiz.Eligibility(other, student, Fixtures.Code("RUST")));
    }

    [Fact]
    public void ScoreAnUnansweredPaperAsZeroRatherThanFailing()
    {
        var (svc, school, _, student) = Enrolled();
        var outcome = svc.Quiz.Submit(school, student, Fixtures.Code("RUST"), []);

        Assert.Equal(0, outcome.Score);
        Assert.False(outcome.Passed);
    }
}
