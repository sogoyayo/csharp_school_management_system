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

    [Fact]
    public void NameAFailingScoreWithBothNumbers()
    {
        var (svc, at, _) = NewSchool();
        var student = Fixtures.StudentIn(svc, at, "Dami Ola", "RUST");
        Fixtures.Sit(svc, at, student, "RUST", 3);

        Assert.Equal(
            ["RUST — scored 30, below the pass mark of 50"],
            svc.Reporting.StudentReport(at, student).Outstanding);
    }

    [Fact]
    public void DistinguishAPassAwaitingClearanceFromAFailure()
    {
        var (svc, at, _) = NewSchool();
        var student = Fixtures.StudentIn(svc, at, "Dami Ola", "RUST");
        Fixtures.Sit(svc, at, student, "RUST", 7);

        var report = svc.Reporting.StudentReport(at, student);
        Assert.Equal(
            ["RUST — passed with 70, awaiting the teacher's clearance"], report.Outstanding);
        Assert.False(report.Graduated);
    }

    [Fact]
    public void WithholdSchoolGraduationWhileOneEnrolledCourseIsUncleared()
    {
        var (svc, at, teacher) = NewSchool();
        Fixtures.TeacherFor(svc, at, "WEB3", "Chidi Eze");
        var student = Fixtures.StudentIn(svc, at, "Dami Ola", "RUST", "WEB3");
        Fixtures.Sit(svc, at, student, "RUST", 8);
        Fixtures.Sit(svc, at, student, "WEB3", 8);
        svc.Marking.MarkGraduated(at, teacher, student, Fixtures.Code("RUST"));

        var report = svc.Reporting.StudentReport(at, student);
        Assert.False(report.Graduated);
        Assert.Equal(
            ["WEB3 — passed with 80, awaiting the teacher's clearance"], report.Outstanding);
    }

    [Fact]
    public void GraduateAStudentOnceEveryEnrolledCourseIsCleared()
    {
        var (svc, at, teacher) = NewSchool();
        var web3 = Fixtures.TeacherFor(svc, at, "WEB3", "Chidi Eze");
        var student = Fixtures.StudentIn(svc, at, "Dami Ola", "RUST", "WEB3");
        Fixtures.Sit(svc, at, student, "RUST", 8);
        Fixtures.Sit(svc, at, student, "WEB3", 6);
        svc.Marking.MarkGraduated(at, teacher, student, Fixtures.Code("RUST"));
        svc.Marking.MarkGraduated(at, web3, student, Fixtures.Code("WEB3"));

        var report = svc.Reporting.StudentReport(at, student);
        Assert.True(report.Graduated);
        Assert.Empty(report.Outstanding);
        Assert.All(report.Results, r => Assert.True(r.Graduated));
    }

    [Fact]
    public void UnGraduateAStudentWhoseRetakeDropsBelowTheBar()
    {
        var (svc, at, teacher) = NewSchool();
        var student = Fixtures.StudentIn(svc, at, "Dami Ola", "RUST");
        Fixtures.Sit(svc, at, student, "RUST", 8);
        svc.Marking.MarkGraduated(at, teacher, student, Fixtures.Code("RUST"));
        Assert.True(svc.Reporting.StudentReport(at, student).Graduated);

        Fixtures.Sit(svc, at, student, "RUST", 1);
        Assert.False(svc.Reporting.StudentReport(at, student).Graduated);
    }

    [Fact]
    public void RefuseAStudentFromAnotherSchool()
    {
        var (svc, at, _) = NewSchool();
        var student = Fixtures.StudentIn(svc, at, "Dami Ola", "RUST");
        var other = Fixtures.NewSchool(svc, "Lagos Tech");

        Assert.Throws<WrongSchoolException>(() => svc.Reporting.StudentReport(other, student));
    }

    [Fact]
    public void StartTheSchoolRollEmpty()
    {
        var (svc, at, _) = NewSchool();
        Assert.Empty(svc.Reporting.SchoolRoll(at));
    }

    [Fact]
    public void ListEveryStudentInIdOrderWithTheirOwnStanding()
    {
        var (svc, at, teacher) = NewSchool();
        var graduate = Fixtures.StudentIn(svc, at, "Dami Ola", "RUST");
        var other = Fixtures.StudentIn(svc, at, "Bisi Eze", "RUST");
        Fixtures.Sit(svc, at, graduate, "RUST", 9);
        Fixtures.Sit(svc, at, other, "RUST", 2);
        svc.Marking.MarkGraduated(at, teacher, graduate, Fixtures.Code("RUST"));

        var roll = svc.Reporting.SchoolRoll(at);
        Assert.Equal([graduate, other], roll.Select(r => r.Student));
        Assert.Equal(["Dami Ola", "Bisi Eze"], roll.Select(r => r.Name));
        Assert.Equal([true, false], roll.Select(r => r.Graduated));
    }

    [Fact]
    public void CountOnlyItsOwnSchoolsStudents()
    {
        var (svc, at, _) = NewSchool();
        Fixtures.StudentIn(svc, at, "Dami Ola", "RUST");
        var other = Fixtures.NewSchool(svc, "Lagos Tech");
        Fixtures.StudentIn(svc, other, "Femi Ojo", "RUST");

        Assert.Single(svc.Reporting.SchoolRoll(at));
        Assert.Single(svc.Reporting.SchoolRoll(other));
    }

    [Fact]
    public void ListOnlyTheStudentsHoldingThatCourseInIdOrder()
    {
        var (svc, at, _) = NewSchool();
        var first = Fixtures.StudentIn(svc, at, "Dami Ola", "RUST");
        var second = Fixtures.StudentIn(svc, at, "Bisi Eze", "RUST");
        Fixtures.StudentIn(svc, at, "Chidi Eze", "WEB3");

        var rows = svc.Reporting.CourseResults(at, Fixtures.Code("RUST"));
        Assert.Equal([first, second], rows.Select(r => r.Student));
        Assert.Equal(["Dami Ola", "Bisi Eze"], rows.Select(r => r.Name));
        Assert.Empty(svc.Reporting.CourseResults(at, Fixtures.Code("PROMPT")));
    }

    [Fact]
    public void CarryEachStudentsResultForThatCourse()
    {
        var (svc, at, _) = NewSchool();
        var student = Fixtures.StudentIn(svc, at, "Dami Ola", "RUST");
        Fixtures.Sit(svc, at, student, "RUST", 6);

        var row = Assert.Single(svc.Reporting.CourseResults(at, Fixtures.Code("RUST")));
        Assert.Equal(60, row.Result.Score);
        Assert.Equal('D', row.Result.Letter);
        Assert.Equal(Fixtures.Code("RUST"), row.Result.Course);
    }

    [Fact]
    public void ReportNothingForAStudentWhoNeverRegistered()
    {
        var (svc, at, _) = NewSchool();
        var result = svc.Reporting.CourseResult(at, new StudentId(99), Fixtures.Code("RUST"));

        Assert.Null(result.Score);
        Assert.False(result.Graduated);
    }
}
