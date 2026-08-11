using SchoolMs.Domain;

namespace SchoolMs.Tests;

public sealed class AssignmentTests
{
    [Fact]
    public void RecordTheLinkBothWays()
    {
        var svc = Fixtures.NewServices();
        var school = Fixtures.NewSchool(svc);
        var teacher = Fixtures.TeacherFor(svc, school, "RUST", "Bola Ade");

        Assert.Equal(teacher, svc.Store.GetSchool(school).GetCourse(Fixtures.Code("RUST")).Teacher);
        Assert.True(svc.Store.GetSchool(school).Teaches(teacher, Fixtures.Code("RUST")));
    }

    [Fact]
    public void LetOneTeacherHoldSeveralCourses()
    {
        var svc = Fixtures.NewServices();
        var school = Fixtures.NewSchool(svc);
        var teacher = Fixtures.TeacherFor(svc, school, "RUST", "Bola Ade");
        svc.Assignment.Assign(school, teacher, Fixtures.Code("WEB3"));

        Assert.Equal(
            ["RUST", "WEB3"],
            svc.Store.GetSchool(school).CoursesOf(teacher).Select(c => c.Code.ToString()));
    }

    [Fact]
    public void RefuseASecondTeacherOnATakenCourseNamingTheIncumbent()
    {
        var svc = Fixtures.NewServices();
        var school = Fixtures.NewSchool(svc);
        var first = Fixtures.TeacherFor(svc, school, "RUST", "Bola Ade");
        var second = svc.Registration.AddTeacher(school, Fixtures.Person("Chidi Eze"));

        var problem = Assert.Throws<CourseAlreadyAssignedException>(
            () => svc.Assignment.Assign(school, second, Fixtures.Code("RUST")));

        Assert.Contains(first.ToString(), problem.Message, StringComparison.Ordinal);
        Assert.Equal(first, svc.Store.GetSchool(school).GetCourse(Fixtures.Code("RUST")).Teacher);
    }

    [Fact]
    public void RefuseEvenTheSameTeacherTwice()
    {
        var svc = Fixtures.NewServices();
        var school = Fixtures.NewSchool(svc);
        var teacher = Fixtures.TeacherFor(svc, school, "RUST", "Bola Ade");

        Assert.Throws<CourseAlreadyAssignedException>(
            () => svc.Assignment.Assign(school, teacher, Fixtures.Code("RUST")));
    }

    [Fact]
    public void HandACourseOverInTwoSteps()
    {
        var svc = Fixtures.NewServices();
        var school = Fixtures.NewSchool(svc);
        var first = Fixtures.TeacherFor(svc, school, "RUST", "Bola Ade");
        var second = svc.Registration.AddTeacher(school, Fixtures.Person("Chidi Eze"));

        Assert.Equal(first, svc.Assignment.Unassign(school, Fixtures.Code("RUST")));
        svc.Assignment.Assign(school, second, Fixtures.Code("RUST"));

        Assert.Equal(second, svc.Store.GetSchool(school).GetCourse(Fixtures.Code("RUST")).Teacher);
        Assert.False(svc.Store.GetSchool(school).Teaches(first, Fixtures.Code("RUST")));
    }

    [Fact]
    public void RefuseToUnassignACourseNobodyHolds()
    {
        var svc = Fixtures.NewServices();
        var school = Fixtures.NewSchool(svc);

        Assert.Throws<CourseNotAssignedException>(
            () => svc.Assignment.Unassign(school, Fixtures.Code("RUST")));
    }

    [Fact]
    public void NameAnUnknownTeacherOrCourse()
    {
        var svc = Fixtures.NewServices();
        var school = Fixtures.NewSchool(svc);
        var teacher = svc.Registration.AddTeacher(school, Fixtures.Person("Bola Ade"));

        Assert.Throws<TeacherNotFoundException>(
            () => svc.Assignment.Assign(school, new TeacherId(99), Fixtures.Code("RUST")));
        Assert.Throws<CourseNotFoundException>(
            () => svc.Assignment.Assign(school, teacher, Fixtures.Code("COBOL")));
        Assert.Throws<CourseNotFoundException>(
            () => svc.Assignment.Unassign(school, Fixtures.Code("COBOL")));
    }

    [Fact]
    public void RefuseATeacherFromAnotherSchool()
    {
        var svc = Fixtures.NewServices();
        var a = Fixtures.NewSchool(svc, "Web3 Academy");
        var b = Fixtures.NewSchool(svc, "Lagos Tech");
        var theirs = svc.Registration.AddTeacher(a, Fixtures.Person("Bola Ade"));

        Assert.Throws<WrongSchoolException>(
            () => svc.Assignment.Assign(b, theirs, Fixtures.Code("RUST")));
    }
}
