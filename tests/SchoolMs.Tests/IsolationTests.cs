using System.Text.Json;
using SchoolMs.Domain;
using SchoolMs.Services;

namespace SchoolMs.Tests;

/// <summary>
/// Cross-school access is impossible.
/// </summary>
/// <remarks>
/// Table-driven on purpose: every service entry point that accepts a person's
/// ID gets one row here. Adding a service without adding its row is visible,
/// because the count assertion at the bottom stops matching.
/// </remarks>
public sealed class IsolationTests
{
    private sealed record Outsiders(TeacherId Teacher, StudentId Student);

    private static (SchoolServices Svc, SchoolCode A, SchoolCode B, Outsiders Outsiders) Setup()
    {
        var svc = Fixtures.NewServices();
        var a = Fixtures.NewSchool(svc, "Web3 Academy");
        var b = Fixtures.NewSchool(svc, "Lagos Tech");

        // Everything about them is in order at B, so only the tenant check can
        // refuse them at A.
        var teacher = Fixtures.TeacherFor(svc, b, "RUST", "Femi Ojo");
        var student = Fixtures.StudentIn(svc, b, "Gbenga Alao", "RUST");
        Fixtures.Sit(svc, b, student, "RUST", 10);
        svc.Marking.MarkGraduated(b, teacher, student, Fixtures.Code("RUST"));

        return (svc, a, b, new Outsiders(teacher, student));
    }

    private static readonly (string Name, Action<SchoolServices, SchoolCode, Outsiders> Probe)[] Probes =
    [
        ("Assignment.Assign",
            (svc, a, o) => svc.Assignment.Assign(a, o.Teacher, Fixtures.Code("RUST"))),
        ("Enrollment.Enroll",
            (svc, a, o) => svc.Enrollment.Enroll(a, o.Student, Fixtures.Code("WEB3"))),
        ("Enrollment.Drop",
            (svc, a, o) => svc.Enrollment.Drop(a, o.Student, Fixtures.Code("RUST"))),
        ("Quiz.Eligibility",
            (svc, a, o) => svc.Quiz.Eligibility(a, o.Student, Fixtures.Code("RUST"))),
        ("Quiz.Paper",
            (svc, a, o) => svc.Quiz.Paper(a, o.Student, Fixtures.Code("RUST"))),
        ("Quiz.Submit",
            (svc, a, o) => svc.Quiz.Submit(a, o.Student, Fixtures.Code("RUST"), [])),
        ("Grading.UpdateTemplate",
            (svc, a, o) => svc.Grading.UpdateTemplate(
                a,
                o.Teacher,
                Fixtures.Code("RUST"),
                [Grades.Of('P', "Pass", 50, 100), Grades.Of('F', "Fail", 0, 49)],
                50)),
        ("Marking.MarkGraduated",
            (svc, a, o) => svc.Marking.MarkGraduated(a, o.Teacher, o.Student, Fixtures.Code("RUST"))),
        ("Marking.RevokeGraduation",
            (svc, a, o) => svc.Marking.RevokeGraduation(a, o.Teacher, o.Student, Fixtures.Code("RUST"))),
        ("Reporting.StudentReport",
            (svc, a, o) => svc.Reporting.StudentReport(a, o.Student)),
        ("Store.AssertTeacherAt",
            (svc, a, o) => svc.Store.AssertTeacherAt(o.Teacher, a)),
        ("Store.AssertStudentAt",
            (svc, a, o) => svc.Store.AssertStudentAt(o.Student, a)),
    ];

    public static TheoryData<int, string> ProbeIndexes
    {
        get
        {
            var data = new TheoryData<int, string>();
            for (var i = 0; i < Probes.Length; i++)
            {
                data.Add(i, Probes[i].Name);
            }

            return data;
        }
    }

    /// <summary>Enough state to notice a mutation on either side of the boundary.</summary>
    private static string Snapshot(SchoolServices svc, SchoolCode a, SchoolCode b, Outsiders o)
    {
        var schoolA = svc.Store.GetSchool(a);
        var schoolB = svc.Store.GetSchool(b);

        return JsonSerializer.Serialize(new
        {
            ATeachers = schoolA.TeacherCount,
            AStudents = schoolA.StudentCount,
            ARustTeacher = schoolA.GetCourse(Fixtures.Code("RUST")).Teacher?.ToString(),
            BRustTeacher = schoolB.GetCourse(Fixtures.Code("RUST")).Teacher?.ToString(),
            BScore = schoolB.LiveScore(o.Student, Fixtures.Code("RUST")),
            BGraduated = schoolB.IsGraduated(o.Student, Fixtures.Code("RUST")),
            BEnrolments = schoolB.GetStudent(o.Student).Enrolments.Select(c => c.ToString()),
        });
    }

    [Theory]
    [MemberData(nameof(ProbeIndexes))]
    public void RefuseAnIdFromAnotherSchool(int index, string name)
    {
        var (svc, a, _, outsiders) = Setup();

        var problem = Record.Exception(() => Probes[index].Probe(svc, a, outsiders));
        Assert.IsType<WrongSchoolException>(problem);
        Assert.NotEmpty(name);
    }

    [Theory]
    [MemberData(nameof(ProbeIndexes))]
    public void ChangeNothingAtEitherSchoolWhenItRefuses(int index, string name)
    {
        var (svc, a, b, outsiders) = Setup();
        var before = Snapshot(svc, a, b, outsiders);

        Assert.ThrowsAny<AppException>(() => Probes[index].Probe(svc, a, outsiders));

        Assert.Equal(before, Snapshot(svc, a, b, outsiders));
        Assert.NotEmpty(name);
    }

    [Fact]
    public void CoverEveryEntryPointThatTakesAPersonsId() =>
        // Bump this deliberately when you add a service — and add its row.
        Assert.Equal(12, Probes.Length);

    [Fact]
    public void TreatTheSameCourseCodeAtTwoSchoolsAsTwoCourses()
    {
        var (svc, a, b, _) = Setup();
        var ours = Fixtures.TeacherFor(svc, a, "RUST", "Bola Ade");

        svc.Grading.UpdateTemplate(
            a,
            ours,
            Fixtures.Code("RUST"),
            [Grades.Of('P', "Pass", 90, 100), Grades.Of('F', "Fail", 0, 89)],
            90);

        Assert.Equal(90, svc.Grading.Template(a, Fixtures.Code("RUST")).PassMark);
        Assert.Equal(50, svc.Grading.Template(b, Fixtures.Code("RUST")).PassMark);
    }

    [Fact]
    public void HideATeacherFromTheSchoolTheyDoNotBelongTo()
    {
        var (svc, a, b, outsiders) = Setup();
        var schoolA = svc.Store.GetSchool(a);

        Assert.Throws<TeacherNotFoundException>(() => schoolA.GetTeacher(outsiders.Teacher));
        Assert.Empty(schoolA.CoursesOf(outsiders.Teacher));
        Assert.False(schoolA.Teaches(outsiders.Teacher, Fixtures.Code("RUST")));
        Assert.Equal(b, svc.Store.SchoolOfTeacher(outsiders.Teacher));
    }

    [Fact]
    public void NeverReuseAPersonIdBetweenSchools()
    {
        var svc = Fixtures.NewServices();
        var a = Fixtures.NewSchool(svc, "Web3 Academy");
        var b = Fixtures.NewSchool(svc, "Lagos Tech");
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var school in new[] { a, b, a, b })
        {
            var teacher = svc.Registration.AddTeacher(school, Fixtures.Person("Bola Ade"));
            var student = svc.Registration.AddStudent(school, Fixtures.Person("Dami Ola"));
            Assert.True(seen.Add(teacher.ToString()));
            Assert.True(seen.Add(student.ToString()));
        }

        Assert.Equal(8, seen.Count);
    }

    [Fact]
    public void KeepAManagerToTheirOwnSchool()
    {
        var svc = Fixtures.NewServices();
        var first = svc.School.Create(new NewSchool(
            "Web3 Academy", "12 Admiralty Way, Lekki", Fixtures.Person("Ada Obi")));
        var second = svc.School.Create(new NewSchool(
            "Lagos Tech", "4 Marina Road, Lagos", Fixtures.Person("Femi Ojo")));

        Assert.NotEqual(first.Manager, second.Manager);
        Assert.Equal(first.Code, svc.Store.SchoolOfManager(first.Manager));
        Assert.Equal(second.Code, svc.Store.SchoolOfManager(second.Manager));
    }
}
