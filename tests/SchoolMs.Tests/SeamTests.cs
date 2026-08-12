using SchoolMs.Domain;
using SchoolMs.Services;

namespace SchoolMs.Tests;

/// <summary>
/// Proves the storage seam is real rather than decorative.
/// </summary>
/// <remarks>
/// An interface only earns its place if something other than the original
/// class can sit behind it. This builds the whole service layer over a
/// hand-written <see cref="ISchoolStore"/> that records what it was asked,
/// with no reference to <see cref="Registry"/> above it — and the services
/// work unchanged. If somebody later reaches past the interface for a
/// <c>Registry</c> method, this file stops compiling. That is the point.
/// </remarks>
public sealed class SeamTests
{
    private class RecordingStore(ISchoolStore inner) : ISchoolStore
    {
        public List<string> Calls { get; } = [];

        public int Count => Record("Count", inner.Count);

        public bool IsEmpty => Record("IsEmpty", inner.IsEmpty);

        public ManagerId NextManagerId() => Record("NextManagerId", inner.NextManagerId());

        public TeacherId NextTeacherId() => Record("NextTeacherId", inner.NextTeacherId());

        public StudentId NextStudentId() => Record("NextStudentId", inner.NextStudentId());

        public SchoolCode FreshSchoolCode() => Record("FreshSchoolCode", inner.FreshSchoolCode());

        public void InsertSchool(School school)
        {
            Calls.Add("InsertSchool");
            inner.InsertSchool(school);
        }

        public virtual School GetSchool(SchoolCode code) => Record("GetSchool", inner.GetSchool(code));

        public IReadOnlyList<School> Schools() => Record("Schools", inner.Schools());

        public SchoolCode SchoolOfManager(ManagerId id) =>
            Record("SchoolOfManager", inner.SchoolOfManager(id));

        public SchoolCode SchoolOfTeacher(TeacherId id) =>
            Record("SchoolOfTeacher", inner.SchoolOfTeacher(id));

        public SchoolCode SchoolOfStudent(StudentId id) =>
            Record("SchoolOfStudent", inner.SchoolOfStudent(id));

        public void AssertTeacherAt(TeacherId id, SchoolCode school)
        {
            Calls.Add("AssertTeacherAt");
            inner.AssertTeacherAt(id, school);
        }

        public void AssertStudentAt(StudentId id, SchoolCode school)
        {
            Calls.Add("AssertStudentAt");
            inner.AssertStudentAt(id, school);
        }

        public void AddTeacher(SchoolCode school, Teacher who)
        {
            Calls.Add("AddTeacher");
            inner.AddTeacher(school, who);
        }

        public void AddStudent(SchoolCode school, Student who)
        {
            Calls.Add("AddStudent");
            inner.AddStudent(school, who);
        }

        public void AddCourse(SchoolCode school, Course course)
        {
            Calls.Add("AddCourse");
            inner.AddCourse(school, course);
        }

        public void Link(SchoolCode school, TeacherId who, CourseCode what)
        {
            Calls.Add("Link");
            inner.Link(school, who, what);
        }

        public TeacherId? Unlink(SchoolCode school, CourseCode what) =>
            Record("Unlink", inner.Unlink(school, what));

        private T Record<T>(string name, T value)
        {
            Calls.Add(name);
            return value;
        }
    }

    /// <summary>A store whose lookups fail the way a genuine bug would.</summary>
    private sealed class FaultyStore(ISchoolStore inner) : RecordingStore(inner)
    {
        public override School GetSchool(SchoolCode code) =>
            throw new InvalidOperationException("storage is broken");
    }

    [Fact]
    public void RunTheWholeServiceLayerOverASubstitutedStore()
    {
        var svc = new SchoolServices(new RecordingStore(new Registry(2026)));
        var at = Fixtures.NewSchool(svc);
        var teacher = Fixtures.TeacherFor(svc, at, "RUST", "Bola Ade");
        var student = Fixtures.StudentIn(svc, at, "Dami Ola", "RUST");

        Assert.Equal(80, Fixtures.Sit(svc, at, student, "RUST", 8).Score);
        Assert.Equal(80, svc.Marking.MarkGraduated(at, teacher, student, Fixtures.Code("RUST")));
        Assert.True(svc.Reporting.StudentReport(at, student).Graduated);
    }

    [Fact]
    public void ReallyGoThroughTheInterface()
    {
        var store = new RecordingStore(new Registry(2026));
        var svc = new SchoolServices(store);
        var at = Fixtures.NewSchool(svc);
        Fixtures.TeacherFor(svc, at, "RUST", "Bola Ade");
        svc.Assignment.Unassign(at, Fixtures.Code("RUST"));

        string[] expected =
        [
            "FreshSchoolCode", "InsertSchool", "NextManagerId", "NextTeacherId",
            "AddTeacher", "AssertTeacherAt", "Link", "Unlink",
        ];

        foreach (var call in expected)
        {
            Assert.Contains(call, store.Calls, StringComparer.Ordinal);
        }
    }

    [Fact]
    public void ExposeTheStoreItWasBuiltOver()
    {
        ISchoolStore store = new RecordingStore(new Registry(1));
        Assert.Same(store, new SchoolServices(store).Store);
    }

    [Fact]
    public void KeepTheRulesAboveTheSeamNotInsideIt()
    {
        var svc = new SchoolServices(new RecordingStore(new Registry(2026)));
        var at = Fixtures.NewSchool(svc);
        var first = Fixtures.TeacherFor(svc, at, "RUST", "Bola Ade");
        var second = svc.Registration.AddTeacher(at, Fixtures.Person("Chidi Eze"));

        // The store would happily overwrite the link; the service refuses.
        Assert.Throws<CourseAlreadyAssignedException>(
            () => svc.Assignment.Assign(at, second, Fixtures.Code("RUST")));
        Assert.Equal(first, svc.Store.GetSchool(at).GetCourse(Fixtures.Code("RUST")).Teacher);
    }

    [Fact]
    public void LetARealBugThroughRatherThanReportingAttemptOne()
    {
        var svc = new SchoolServices(new FaultyStore(new Registry(1)));

        Assert.Throws<InvalidOperationException>(() => svc.Quiz.NextAttemptNumber(
            new SchoolCode(1000), new StudentId(1), Fixtures.Code("RUST")));
    }
}
