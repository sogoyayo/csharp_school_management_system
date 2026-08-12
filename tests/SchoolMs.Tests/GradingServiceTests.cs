using SchoolMs.Domain;
using SchoolMs.Services;

namespace SchoolMs.Tests;

public sealed class GradingServiceTests
{
    private static (SchoolServices Svc, SchoolCode School, TeacherId Teacher, StudentId Student)
        Assigned()
    {
        var svc = Fixtures.NewServices();
        var school = Fixtures.NewSchool(svc);
        var teacher = Fixtures.TeacherFor(svc, school, "RUST", "Bola Ade");
        var student = Fixtures.StudentIn(svc, school, "Dami Ola", "RUST");
        return (svc, school, teacher, student);
    }

    private static Band[] Simple(int passMark) =>
        [Grades.Of('A', "Pass", passMark, 100), Grades.Of('F', "Fail", 0, passMark - 1)];

    [Fact]
    public void StartEveryCourseOnTheDefaultScale()
    {
        var (svc, school, _, _) = Assigned();
        var template = svc.Grading.Template(school, Fixtures.Code("RUST"));

        Assert.Equal(50, template.PassMark);
        Assert.Equal(6, template.Bands.Count);
    }

    [Fact]
    public void SaveAValidScaleAndReportTheNewPassMark()
    {
        var (svc, school, teacher, _) = Assigned();
        var outcome = svc.Grading.UpdateTemplate(
            school, teacher, Fixtures.Code("RUST"), Simple(40), 40);

        Assert.Equal(40, outcome.PassMark);
        Assert.Empty(outcome.Revoked);
        Assert.Equal(40, svc.Grading.Template(school, Fixtures.Code("RUST")).PassMark);
    }

    [Fact]
    public void RegradeEveryExistingAttemptInstantly()
    {
        var (svc, school, teacher, student) = Assigned();
        Fixtures.Sit(svc, school, student, "RUST", 6);
        Assert.Equal('D', svc.Reporting.CourseResult(school, student, Fixtures.Code("RUST")).Letter);

        svc.Grading.UpdateTemplate(school, teacher, Fixtures.Code("RUST"), Simple(60), 60);

        Assert.Equal('A', svc.Reporting.CourseResult(school, student, Fixtures.Code("RUST")).Letter);
    }

    [Fact]
    public void RevokeExactlyTheGraduationsTheNewPassMarkStrands()
    {
        var (svc, school, teacher, _) = Assigned();
        var low = Fixtures.StudentIn(svc, school, "Bisi Eze", "RUST");
        var high = Fixtures.StudentIn(svc, school, "Chidi Eze", "RUST");
        Fixtures.Sit(svc, school, low, "RUST", 6);
        Fixtures.Sit(svc, school, high, "RUST", 9);
        svc.Marking.MarkGraduated(school, teacher, low, Fixtures.Code("RUST"));
        svc.Marking.MarkGraduated(school, teacher, high, Fixtures.Code("RUST"));

        var outcome = svc.Grading.UpdateTemplate(
            school, teacher, Fixtures.Code("RUST"), Simple(80), 80);

        Assert.Equal([low], outcome.Revoked);
        Assert.False(svc.Store.GetSchool(school).IsGraduated(low, Fixtures.Code("RUST")));
        Assert.True(svc.Store.GetSchool(school).IsGraduated(high, Fixtures.Code("RUST")));
    }

    [Fact]
    public void RevokeNothingWhenThePassMarkFalls()
    {
        var (svc, school, teacher, student) = Assigned();
        Fixtures.Sit(svc, school, student, "RUST", 6);
        svc.Marking.MarkGraduated(school, teacher, student, Fixtures.Code("RUST"));

        var outcome = svc.Grading.UpdateTemplate(
            school, teacher, Fixtures.Code("RUST"), Simple(30), 30);

        Assert.Empty(outcome.Revoked);
        Assert.True(svc.Store.GetSchool(school).IsGraduated(student, Fixtures.Code("RUST")));
    }

    [Fact]
    public void ReportBandsNoScoreCanReachWithoutRefusingThem()
    {
        var (svc, school, teacher, _) = Assigned();
        var outcome = svc.Grading.UpdateTemplate(
            school,
            teacher,
            Fixtures.Code("RUST"),
            [Grades.Of('A', "Pass", 50, 100), Grades.Of('D', "Near", 45, 49), Grades.Of('F', "Fail", 0, 44)],
            50);

        Assert.Equal(['D'], outcome.Unreachable);
        Assert.Equal(3, svc.Grading.Template(school, Fixtures.Code("RUST")).Bands.Count);
    }

    [Fact]
    public void LeaveTheCourseUntouchedWhenTheScaleIsRejected()
    {
        var (svc, school, teacher, _) = Assigned();
        var before = svc.Grading.Template(school, Fixtures.Code("RUST"));

        var problem = Assert.Throws<InvalidTemplateException>(() => svc.Grading.UpdateTemplate(
            school,
            teacher,
            Fixtures.Code("RUST"),
            [Grades.Of('A', "Pass", 80, 100), Grades.Of('F', "Fail", 0, 69)],
            80));

        Assert.Contains("70..79", problem.Message, StringComparison.Ordinal);
        Assert.IsType<GapException>(problem.Reason);
        Assert.Same(before, svc.Grading.Template(school, Fixtures.Code("RUST")));
    }

    [Fact]
    public void RefuseATeacherWhoDoesNotHoldTheCourse()
    {
        var (svc, school, _, _) = Assigned();
        var other = Fixtures.TeacherFor(svc, school, "WEB3", "Chidi Eze");

        Assert.Throws<NotYourCourseException>(() => svc.Grading.UpdateTemplate(
            school, other, Fixtures.Code("RUST"), Simple(40), 40));
        Assert.Equal(50, svc.Grading.Template(school, Fixtures.Code("RUST")).PassMark);
    }

    [Fact]
    public void RefuseATeacherFromAnotherSchoolBeforeAskingWhatTheyTeach()
    {
        var (svc, _, teacher, _) = Assigned();
        var other = Fixtures.NewSchool(svc, "Lagos Tech");

        Assert.Throws<WrongSchoolException>(() => svc.Grading.UpdateTemplate(
            other, teacher, Fixtures.Code("RUST"), Simple(40), 40));
    }
}
