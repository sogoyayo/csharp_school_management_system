using SchoolMs.Domain;
using SchoolMs.Services;

namespace SchoolMs.Tests;

public sealed class ReportingTests
{
    private static (SchoolServices Svc, SchoolCode At, TeacherId Teacher) NewSchool()
    {
        var svc = Fixtures.NewServices();
        var at = Fixtures.NewSchool(svc);
        var teacher = Fixtures.TeacherFor(svc, at, "RUST", "Bola Ade");
        return (svc, at, teacher);
    }

    [Fact]
    public void ReportAnUntouchedCourseAsBlankRatherThanZero()
    {
        var (svc, at, _) = NewSchool();
        var student = Fixtures.StudentIn(svc, at, "Dami Ola", "RUST");
        var result = svc.Reporting.CourseResult(at, student, Fixtures.Code("RUST"));

        Assert.Equal(Fixtures.Code("RUST"), result.Course);
        Assert.Equal("Rust Programming", result.Title);
        Assert.Equal(0, result.Attempts);
        Assert.Null(result.Score);
        Assert.Null(result.Best);
        Assert.Null(result.Letter);
        Assert.Null(result.Label);
        Assert.Equal(50, result.PassMark);
        Assert.False(result.Passed);
        Assert.False(result.Graduated);
    }

    [Fact]
    public void NameTheAssignedTeacherAndReportNoneWhenTheCourseIsFree()
    {
        var (svc, at, teacher) = NewSchool();
        var student = Fixtures.StudentIn(svc, at, "Dami Ola", "RUST", "WEB3");

        Assert.Equal(teacher, svc.Reporting.CourseResult(at, student, Fixtures.Code("RUST")).Teacher);
        Assert.Null(svc.Reporting.CourseResult(at, student, Fixtures.Code("WEB3")).Teacher);
    }

    [Fact]
    public void ReportTheLiveScoreAndTheBestSeparately()
    {
        var (svc, at, _) = NewSchool();
        var student = Fixtures.StudentIn(svc, at, "Dami Ola", "RUST");
        Fixtures.Sit(svc, at, student, "RUST", 9);
        Fixtures.Sit(svc, at, student, "RUST", 4);

        var result = svc.Reporting.CourseResult(at, student, Fixtures.Code("RUST"));
        Assert.Equal(2, result.Attempts);
        Assert.Equal(40, result.Score);
        Assert.Equal(90, result.Best);
        Assert.Equal('F', result.Letter);
        Assert.False(result.Passed);
    }

    [Fact]
    public void GradeThroughTheCoursesCurrentScale()
    {
        var (svc, at, teacher) = NewSchool();
        var student = Fixtures.StudentIn(svc, at, "Dami Ola", "RUST");
        Fixtures.Sit(svc, at, student, "RUST", 7);
        Assert.Equal('C', svc.Reporting.CourseResult(at, student, Fixtures.Code("RUST")).Letter);

        svc.Grading.UpdateTemplate(
            at,
            teacher,
            Fixtures.Code("RUST"),
            [Grades.Of('P', "Pass", 80, 100), Grades.Of('F', "Fail", 0, 79)],
            80);

        var after = svc.Reporting.CourseResult(at, student, Fixtures.Code("RUST"));
        Assert.Equal('F', after.Letter);
        Assert.Equal("Fail", after.Label);
        Assert.Equal(80, after.PassMark);
        Assert.False(after.Passed);
    }

    [Fact]
    public void NameACourseTheSchoolDoesNotHave()
    {
        var (svc, at, _) = NewSchool();
        var student = Fixtures.StudentIn(svc, at, "Dami Ola", "RUST");

        Assert.Throws<CourseNotFoundException>(
            () => svc.Reporting.CourseResult(at, student, Fixtures.Code("COBOL")));
        Assert.Throws<CourseNotFoundException>(
            () => svc.Reporting.CourseResults(at, Fixtures.Code("COBOL")));
    }

    [Fact]
    public void ListARowPerEnrolmentInEnrolmentOrder()
    {
        var (svc, at, _) = NewSchool();
        var student = Fixtures.StudentIn(svc, at, "Dami Ola", "WEB3", "RUST");
        var report = svc.Reporting.StudentReport(at, student);

        Assert.Equal(student, report.Student);
        Assert.Equal("Dami Ola", report.Name);
        Assert.Equal(
            [Fixtures.Code("WEB3"), Fixtures.Code("RUST")], report.Results.Select(r => r.Course));
    }

    [Fact]
    public void SayAStudentWithNoCoursesHasNotGraduatedAndWhy()
    {
        var (svc, at, _) = NewSchool();
        var report = svc.Reporting.StudentReport(at, Fixtures.StudentIn(svc, at, "Dami Ola"));

        Assert.False(report.Graduated);
        Assert.Equal(["not enrolled in any course"], report.Outstanding);
    }

    [Fact]
    public void NameAnUnsatQuizAsOutstanding()
    {
        var (svc, at, _) = NewSchool();
        var student = Fixtures.StudentIn(svc, at, "Dami Ola", "RUST");

        Assert.Equal(
            ["RUST — quiz not sat yet"], svc.Reporting.StudentReport(at, student).Outstanding);
    }
}
