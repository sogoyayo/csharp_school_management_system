using SchoolMs.Domain;

namespace SchoolMs.Tests;

public sealed class EnrolmentTests
{
    [Fact]
    public void RecordACourseAgainstTheStudent()
    {
        var svc = Fixtures.NewServices();
        var school = Fixtures.NewSchool(svc);
        var student = Fixtures.StudentIn(svc, school, "Dami Ola", "RUST");

        Assert.Equal(
            [Fixtures.Code("RUST")], svc.Store.GetSchool(school).GetStudent(student).Enrolments);
        Assert.Equal(
            [student], svc.Store.GetSchool(school).Roster(Fixtures.Code("RUST")).Select(s => s.Id));
    }

    [Fact]
    public void AllowTwoCoursesAndRefuseAThird()
    {
        var svc = Fixtures.NewServices();
        var school = Fixtures.NewSchool(svc);
        var student = Fixtures.StudentIn(svc, school, "Dami Ola", "RUST", "SOLIDITY");

        var problem = Assert.Throws<EnrollmentLimitException>(
            () => svc.Enrollment.Enroll(school, student, Fixtures.Code("WEB3")));

        Assert.Equal(Student.MaxEnrolments, problem.Max);
        Assert.Equal(2, svc.Store.GetSchool(school).GetStudent(student).Enrolments.Count);
    }

    [Fact]
    public void RefuseACourseTheStudentAlreadyHolds()
    {
        var svc = Fixtures.NewServices();
        var school = Fixtures.NewSchool(svc);
        var student = Fixtures.StudentIn(svc, school, "Dami Ola", "RUST");

        Assert.Throws<AlreadyEnrolledException>(
            () => svc.Enrollment.Enroll(school, student, Fixtures.Code("RUST")));
    }

    [Fact]
    public void RefuseADraftCourseNamingHowManyQuestionsItStillNeeds()
    {
        var svc = Fixtures.NewServices();
        var school = Fixtures.NewSchool(svc);
        svc.School.CreateCourse(
            school,
            Fixtures.Code("COBOL"),
            "COBOL Basics",
            [.. Enumerable.Range(0, 3).Select(i => Questions.TrueFalse($"statement {i}", true))]);
        var student = Fixtures.StudentIn(svc, school, "Dami Ola");

        var problem = Assert.Throws<CourseNotOpenException>(
            () => svc.Enrollment.Enroll(school, student, Fixtures.Code("COBOL")));

        Assert.Equal(3, problem.Has);
        Assert.Equal(10, problem.Needs);
    }

    [Fact]
    public void FreeASlotWhenACourseIsDropped()
    {
        var svc = Fixtures.NewServices();
        var school = Fixtures.NewSchool(svc);
        var student = Fixtures.StudentIn(svc, school, "Dami Ola", "RUST", "SOLIDITY");

        svc.Enrollment.Drop(school, student, Fixtures.Code("RUST"));
        svc.Enrollment.Enroll(school, student, Fixtures.Code("WEB3"));

        Assert.Equal(
            [Fixtures.Code("SOLIDITY"), Fixtures.Code("WEB3")],
            svc.Store.GetSchool(school).GetStudent(student).Enrolments);
    }

    [Fact]
    public void EraseTheScoreAndGraduationOfADroppedCourse()
    {
        var svc = Fixtures.NewServices();
        var school = Fixtures.NewSchool(svc);
        var teacher = Fixtures.TeacherFor(svc, school, "RUST", "Bola Ade");
        var student = Fixtures.StudentIn(svc, school, "Dami Ola", "RUST");

        Fixtures.Sit(svc, school, student, "RUST", 8);
        svc.Marking.MarkGraduated(school, teacher, student, Fixtures.Code("RUST"));
        svc.Enrollment.Drop(school, student, Fixtures.Code("RUST"));

        Assert.Null(svc.Store.GetSchool(school).LiveScore(student, Fixtures.Code("RUST")));
        Assert.False(svc.Store.GetSchool(school).IsGraduated(student, Fixtures.Code("RUST")));

        // Re-enrolling must not inherit a grade nobody re-earned.
        svc.Enrollment.Enroll(school, student, Fixtures.Code("RUST"));
        Assert.Null(svc.Reporting.CourseResult(school, student, Fixtures.Code("RUST")).Score);
    }

    [Fact]
    public void RefuseToDropACourseTheStudentDoesNotHold()
    {
        var svc = Fixtures.NewServices();
        var school = Fixtures.NewSchool(svc);
        var student = Fixtures.StudentIn(svc, school, "Dami Ola");

        Assert.Throws<NotEnrolledException>(
            () => svc.Enrollment.Drop(school, student, Fixtures.Code("RUST")));
    }

    [Fact]
    public void NameAnUnknownStudentOrCourse()
    {
        var svc = Fixtures.NewServices();
        var school = Fixtures.NewSchool(svc);
        var student = Fixtures.StudentIn(svc, school, "Dami Ola");

        Assert.Throws<StudentNotFoundException>(
            () => svc.Enrollment.Enroll(school, new StudentId(99), Fixtures.Code("RUST")));
        Assert.Throws<CourseNotFoundException>(
            () => svc.Enrollment.Enroll(school, student, Fixtures.Code("COBOL")));
    }

    [Fact]
    public void RefuseAStudentFromAnotherSchool()
    {
        var svc = Fixtures.NewServices();
        var a = Fixtures.NewSchool(svc, "Web3 Academy");
        var b = Fixtures.NewSchool(svc, "Lagos Tech");
        var theirs = Fixtures.StudentIn(svc, a, "Dami Ola");

        Assert.Throws<WrongSchoolException>(
            () => svc.Enrollment.Enroll(b, theirs, Fixtures.Code("RUST")));
        Assert.Throws<WrongSchoolException>(
            () => svc.Enrollment.Drop(b, theirs, Fixtures.Code("RUST")));
    }
}
