using SchoolMs.Domain;
using SchoolMs.Services;

namespace SchoolMs.Tests;

public sealed class MarkingTests
{
    private static (SchoolServices Svc, SchoolCode School, TeacherId Teacher, StudentId Student)
        Ready(int right)
    {
        var svc = Fixtures.NewServices();
        var school = Fixtures.NewSchool(svc);
        var teacher = Fixtures.TeacherFor(svc, school, "RUST", "Bola Ade");
        var student = Fixtures.StudentIn(svc, school, "Dami Ola", "RUST");
        Fixtures.Sit(svc, school, student, "RUST", right);
        return (svc, school, teacher, student);
    }

    [Theory]
    [InlineData(7, 70)]
    [InlineData(5, 50)]
    public void ClearAStudentWhoMetTheBar(int right, int expected)
    {
        var (svc, school, teacher, student) = Ready(right);

        Assert.Equal(
            expected, svc.Marking.MarkGraduated(school, teacher, student, Fixtures.Code("RUST")));
        Assert.True(svc.Store.GetSchool(school).IsGraduated(student, Fixtures.Code("RUST")));
    }

    [Fact]
    public void RefuseBelowThePassMarkNamingBothNumbers()
    {
        var (svc, school, teacher, student) = Ready(4);

        var problem = Assert.Throws<BelowPassMarkException>(
            () => svc.Marking.MarkGraduated(school, teacher, student, Fixtures.Code("RUST")));

        Assert.Equal(40, problem.Score);
        Assert.Equal(50, problem.Required);
        Assert.Contains(
            "score 40 is below the pass mark of 50", problem.Message, StringComparison.Ordinal);
        Assert.False(svc.Store.GetSchool(school).IsGraduated(student, Fixtures.Code("RUST")));
    }

    [Fact]
    public void RefuseAStudentWhoHasNotSatTheQuiz()
    {
        var (svc, school, teacher, _) = Ready(7);
        var fresh = Fixtures.StudentIn(svc, school, "Bisi Eze", "RUST");

        Assert.Throws<NoAttemptException>(
            () => svc.Marking.MarkGraduated(school, teacher, fresh, Fixtures.Code("RUST")));
    }

    [Fact]
    public void RefuseAStudentNotEnrolledInTheCourse()
    {
        var (svc, school, teacher, _) = Ready(7);
        var outsider = Fixtures.StudentIn(svc, school, "Bisi Eze", "WEB3");

        Assert.Throws<NotEnrolledException>(
            () => svc.Marking.MarkGraduated(school, teacher, outsider, Fixtures.Code("RUST")));
    }

    [Fact]
    public void RefuseATeacherWhoDoesNotHoldTheCourse()
    {
        var (svc, school, _, student) = Ready(7);
        var other = Fixtures.TeacherFor(svc, school, "WEB3", "Chidi Eze");

        Assert.Throws<NotYourCourseException>(
            () => svc.Marking.MarkGraduated(school, other, student, Fixtures.Code("RUST")));
    }

    [Fact]
    public void RefuseToClearTheSameStudentTwice()
    {
        var (svc, school, teacher, student) = Ready(7);
        svc.Marking.MarkGraduated(school, teacher, student, Fixtures.Code("RUST"));

        Assert.Throws<AlreadyGraduatedException>(
            () => svc.Marking.MarkGraduated(school, teacher, student, Fixtures.Code("RUST")));
    }

    [Fact]
    public void LetTheSameTeacherTakeAClearanceBack()
    {
        var (svc, school, teacher, student) = Ready(7);
        svc.Marking.MarkGraduated(school, teacher, student, Fixtures.Code("RUST"));
        svc.Marking.RevokeGraduation(school, teacher, student, Fixtures.Code("RUST"));

        Assert.False(svc.Store.GetSchool(school).IsGraduated(student, Fixtures.Code("RUST")));
        Assert.Equal(70, svc.Marking.MarkGraduated(school, teacher, student, Fixtures.Code("RUST")));
    }

    [Fact]
    public void RefuseToRevokeAClearanceNobodyHolds()
    {
        var (svc, school, teacher, student) = Ready(7);

        Assert.Throws<NotGraduatedException>(
            () => svc.Marking.RevokeGraduation(school, teacher, student, Fixtures.Code("RUST")));
    }

    [Fact]
    public void RefuseARevokeByATeacherWhoDoesNotHoldTheCourse()
    {
        var (svc, school, teacher, student) = Ready(7);
        var other = Fixtures.TeacherFor(svc, school, "WEB3", "Chidi Eze");
        svc.Marking.MarkGraduated(school, teacher, student, Fixtures.Code("RUST"));

        Assert.Throws<NotYourCourseException>(
            () => svc.Marking.RevokeGraduation(school, other, student, Fixtures.Code("RUST")));
        Assert.True(svc.Store.GetSchool(school).IsGraduated(student, Fixtures.Code("RUST")));
    }

    [Fact]
    public void RefuseATeacherFromAnotherSchool()
    {
        var (svc, _, teacher, student) = Ready(7);
        var other = Fixtures.NewSchool(svc, "Lagos Tech");

        Assert.Throws<WrongSchoolException>(
            () => svc.Marking.MarkGraduated(other, teacher, student, Fixtures.Code("RUST")));
    }

    [Fact]
    public void NameAStudentWhoDoesNotExist()
    {
        var (svc, school, teacher, _) = Ready(7);

        Assert.Throws<StudentNotFoundException>(() => svc.Marking.MarkGraduated(
            school, teacher, new StudentId(99), Fixtures.Code("RUST")));
    }
}
