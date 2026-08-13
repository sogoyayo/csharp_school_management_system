using SchoolMs.Cli;
using SchoolMs.Domain;
using SchoolMs.Services;

namespace SchoolMs.Tests;

public sealed class IntegrationTests
{
    [Fact]
    public void TakeASchoolFromCreationToAGraduate()
    {
        var svc = Fixtures.NewServices();

        // A manager creates the school and gets its code.
        var made = svc.School.Create(new NewSchool(
            "Web3 Academy", "12 Admiralty Way, Lekki", Fixtures.Person("Ada Obi")));
        Assert.Equal(new ManagerId(1), made.Manager);
        Assert.Equal(5, made.SeededCourses);

        // Staff and students join with that code.
        Assert.Equal(made.Code, svc.Registration.VerifySchoolCode(made.Code));
        var teacher = svc.Registration.AddTeacher(made.Code, Fixtures.Person("Bola Ade"));
        var student = svc.Registration.AddStudent(made.Code, Fixtures.Person("Dami Ola"));
        Assert.Equal(new TeacherId(1), teacher);
        Assert.Equal(new StudentId(1), student);

        // The manager wires the teacher to a course; the student enrols.
        svc.Assignment.Assign(made.Code, teacher, Fixtures.Code("RUST"));
        svc.Enrollment.Enroll(made.Code, student, Fixtures.Code("RUST"));

        // They fail first, and the teacher cannot clear them.
        Assert.False(Fixtures.Sit(svc, made.Code, student, "RUST", 4).Passed);
        Assert.Throws<BelowPassMarkException>(
            () => svc.Marking.MarkGraduated(made.Code, teacher, student, Fixtures.Code("RUST")));

        // They retake, and the latest attempt stands.
        var retake = Fixtures.Sit(svc, made.Code, student, "RUST", 9);
        Assert.Equal(2, retake.AttemptNumber);
        Assert.Equal(40, retake.PreviousScore);
        Assert.True(retake.Passed);

        // Now the clearance goes through, and the report agrees.
        Assert.Equal(
            90, svc.Marking.MarkGraduated(made.Code, teacher, student, Fixtures.Code("RUST")));

        var report = svc.Reporting.StudentReport(made.Code, student);
        Assert.True(report.Graduated);
        Assert.Empty(report.Outstanding);
        Assert.Contains(
            "GRADUATED from this school", Render.StudentReport(report), StringComparison.Ordinal);
    }

    [Fact]
    public void RunTwoSchoolsSideBySideWithoutThemTouching()
    {
        var svc = Fixtures.NewServices();
        var a = Fixtures.NewSchool(svc, "Web3 Academy");
        var b = Fixtures.NewSchool(svc, "Lagos Tech");

        var teacherA = Fixtures.TeacherFor(svc, a, "RUST", "Bola Ade");
        var teacherB = Fixtures.TeacherFor(svc, b, "RUST", "Femi Ojo");
        var studentA = Fixtures.StudentIn(svc, a, "Dami Ola", "RUST");
        var studentB = Fixtures.StudentIn(svc, b, "Gbenga Alao", "RUST");

        Fixtures.Sit(svc, a, studentA, "RUST", 9);
        Fixtures.Sit(svc, b, studentB, "RUST", 3);
        svc.Marking.MarkGraduated(a, teacherA, studentA, Fixtures.Code("RUST"));

        Assert.True(svc.Reporting.StudentReport(a, studentA).Graduated);
        Assert.False(svc.Reporting.StudentReport(b, studentB).Graduated);

        // B's teacher rescales B's RUST; A's is untouched.
        svc.Grading.UpdateTemplate(
            b,
            teacherB,
            Fixtures.Code("RUST"),
            [Grades.Of('P', "Pass", 30, 100), Grades.Of('F', "Fail", 0, 29)],
            30);

        Assert.Equal(30, svc.Grading.Template(b, Fixtures.Code("RUST")).PassMark);
        Assert.Equal(50, svc.Grading.Template(a, Fixtures.Code("RUST")).PassMark);
        Assert.True(svc.Reporting.CourseResult(b, studentB, Fixtures.Code("RUST")).Passed);
    }

    [Fact]
    public void WalkAManagerAuthoredCourseFromDraftToGraduation()
    {
        var svc = Fixtures.NewServices();
        var at = Fixtures.NewSchool(svc);
        var student = Fixtures.StudentIn(svc, at, "Dami Ola");

        // Three questions in, it is a draft and nobody can enrol.
        IReadOnlyList<Question> partial =
            [.. Enumerable.Range(0, 3).Select(i => Questions.TrueFalse($"statement {i}", true))];
        Assert.Equal(
            CourseState.Draft,
            svc.School.CreateCourse(at, Fixtures.Code("COBOL"), "COBOL Basics", partial));
        Assert.Throws<CourseNotOpenException>(
            () => svc.Enrollment.Enroll(at, student, Fixtures.Code("COBOL")));

        // Authored in full, it opens.
        IReadOnlyList<Question> full = [.. Enumerable.Range(0, 10)
            .Select(i => Questions.TrueFalse($"statement {i}", i % 2 == 0))];
        Assert.Equal(
            CourseState.Open, svc.School.CreateCourse(at, Fixtures.Code("GO"), "Go Basics", full));

        var teacher = Fixtures.TeacherFor(svc, at, "GO", "Bola Ade");
        svc.Enrollment.Enroll(at, student, Fixtures.Code("GO"));

        var answers = full
            .Select((q, i) =>
            {
                var right = q.Kind is QuestionKind.TrueFalse { Correct: true };
                return (Answer)new Answer.Bool(i < 7 ? right : !right);
            })
            .ToList();

        Assert.Equal(70, svc.Quiz.Submit(at, student, Fixtures.Code("GO"), answers).Score);
        Assert.Equal(70, svc.Marking.MarkGraduated(at, teacher, student, Fixtures.Code("GO")));
    }

    [Fact]
    public void HoldEveryRuleWhenTheyAreHitInSequence()
    {
        var svc = Fixtures.NewServices();
        var at = Fixtures.NewSchool(svc);
        var rust = Fixtures.TeacherFor(svc, at, "RUST", "Bola Ade");
        var web3 = Fixtures.TeacherFor(svc, at, "WEB3", "Chidi Eze");
        var student = Fixtures.StudentIn(svc, at, "Dami Ola", "RUST", "SOLIDITY");

        // Third enrolment refused; dropping one frees the slot.
        Assert.Throws<EnrollmentLimitException>(
            () => svc.Enrollment.Enroll(at, student, Fixtures.Code("WEB3")));
        svc.Enrollment.Drop(at, student, Fixtures.Code("SOLIDITY"));
        svc.Enrollment.Enroll(at, student, Fixtures.Code("WEB3"));

        // A teacher may not touch a course that is not theirs.
        Assert.Throws<NotYourCourseException>(
            () => svc.Marking.MarkGraduated(at, web3, student, Fixtures.Code("RUST")));
        Assert.Throws<NotYourCourseException>(() => svc.Grading.UpdateTemplate(
            at,
            web3,
            Fixtures.Code("RUST"),
            [Grades.Of('P', "Pass", 50, 100), Grades.Of('F', "Fail", 0, 49)],
            50));

        // Both courses passed and cleared: the student graduates the school.
        Fixtures.Sit(svc, at, student, "RUST", 7);
        Fixtures.Sit(svc, at, student, "WEB3", 6);
        svc.Marking.MarkGraduated(at, rust, student, Fixtures.Code("RUST"));
        svc.Marking.MarkGraduated(at, web3, student, Fixtures.Code("WEB3"));
        Assert.True(svc.Reporting.StudentReport(at, student).Graduated);

        // Raising RUST's bar strands them again, and says so.
        var outcome = svc.Grading.UpdateTemplate(
            at,
            rust,
            Fixtures.Code("RUST"),
            [Grades.Of('P', "Pass", 80, 100), Grades.Of('F', "Fail", 0, 79)],
            80);

        Assert.Equal([student], outcome.Revoked);
        Assert.False(svc.Reporting.StudentReport(at, student).Graduated);

        // They retake to the new bar and are cleared again.
        Fixtures.Sit(svc, at, student, "RUST", 9);
        svc.Marking.MarkGraduated(at, rust, student, Fixtures.Code("RUST"));
        Assert.True(svc.Reporting.StudentReport(at, student).Graduated);
    }

    [Fact]
    public void GiveATopScorerTheTopTierAdviceOnTheCoursesOwnScale()
    {
        var svc = Fixtures.NewServices();
        var at = Fixtures.NewSchool(svc);
        var student = Fixtures.StudentIn(svc, at, "Dami Ola", "RUST");
        var outcome = Fixtures.Sit(svc, at, student, "RUST", 10);

        var advice = Render.RetakeAdvice(
            outcome, Grades.TopLetter(svc.Grading.Template(at, Fixtures.Code("RUST"))));

        Assert.Contains("Outstanding", advice, StringComparison.Ordinal);
        Assert.Contains("nothing left to gain", advice, StringComparison.Ordinal);
    }

    [Fact]
    public void KeepTheSchoolRollAndTheCourseRosterAgreeing()
    {
        var svc = Fixtures.NewServices();
        var at = Fixtures.NewSchool(svc);
        var teacher = Fixtures.TeacherFor(svc, at, "RUST", "Bola Ade");
        var first = Fixtures.StudentIn(svc, at, "Dami Ola", "RUST");
        var second = Fixtures.StudentIn(svc, at, "Bisi Eze", "RUST", "WEB3");

        Fixtures.Sit(svc, at, first, "RUST", 8);
        Fixtures.Sit(svc, at, second, "RUST", 2);
        svc.Marking.MarkGraduated(at, teacher, first, Fixtures.Code("RUST"));

        var roll = svc.Reporting.SchoolRoll(at);
        var roster = svc.Reporting.CourseResults(at, Fixtures.Code("RUST"));

        Assert.Equal([first, second], roll.Select(r => r.Student));
        Assert.Equal([first, second], roster.Select(r => r.Student));

        foreach (var row in roster)
        {
            var fromRoll = roll
                .Single(r => r.Student == row.Student)
                .Results
                .Single(r => r.Course == Fixtures.Code("RUST"));

            Assert.Equal(fromRoll, row.Result);
        }
    }

    [Fact]
    public void DriveTheWholeInteractiveGateFromAString()
    {
        // Create a school, register a teacher through the manager's menu, then
        // leave. Everything the portals print comes back in one buffer.
        const string Script = """
            1
            Ada Obi
            ada@web3academy.ng
            08031234567
            Web3 Academy
            12 Admiralty Way, Lekki
            3
            y
            Bola Ade
            bola@web3academy.ng
            08039998888
            0
            0

            """;

        var (term, output) = Fixtures.Console(Script);
        App.Run(term, Fixtures.NewServices());

        var shown = output.Shown;
        Assert.Contains("SCHOOL MANAGEMENT SYSTEM", shown, StringComparison.Ordinal);
        Assert.Contains("Web3 Academy created.", shown, StringComparison.Ordinal);
        Assert.Contains("You are: MGR-001", shown, StringComparison.Ordinal);
        Assert.Contains("5 courses seeded, 10 questions each.", shown, StringComparison.Ordinal);
        Assert.Contains("+ registered as TCH-001", shown, StringComparison.Ordinal);
        Assert.Contains("Goodbye.", shown, StringComparison.Ordinal);
    }

    [Fact]
    public void EndCleanlyWhenTheInputRunsOutMidPrompt()
    {
        var (term, _) = Fixtures.Console("1\nAda Obi\n");
        Assert.Throws<InputClosedException>(() => App.Run(term, Fixtures.NewServices()));
    }
}
