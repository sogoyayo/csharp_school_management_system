using SchoolMs.Domain;

namespace SchoolMs.Tests;

public sealed class RegistryTests
{
    private static Manager Owner(int n) => new(new ManagerId(n), Fixtures.Person("Ada Obi"));

    private static School Bare(int code, int manager = 1) =>
        new(new SchoolCode(code), "S", "addr", Owner(manager), []);

    [Fact]
    public void StartEmpty()
    {
        var registry = new Registry(1);
        Assert.Equal(0, registry.Count);
        Assert.True(registry.IsEmpty);
        Assert.Empty(registry.Schools());
    }

    [Fact]
    public void HandOutIdsFromGlobalCountersOneSequenceEach()
    {
        var registry = new Registry(1);
        Assert.Equal(new ManagerId(1), registry.NextManagerId());
        Assert.Equal(new TeacherId(1), registry.NextTeacherId());
        Assert.Equal(new StudentId(1), registry.NextStudentId());
        Assert.Equal(new TeacherId(2), registry.NextTeacherId());
        Assert.Equal(new ManagerId(2), registry.NextManagerId());
    }

    [Fact]
    public void NeverRepeatASchoolCode()
    {
        var registry = new Registry(7);
        var seen = new HashSet<SchoolCode>();

        for (var i = 0; i < 40; i++)
        {
            var code = registry.FreshSchoolCode();
            Assert.True(seen.Add(code));
            registry.InsertSchool(Bare(code.Value, i + 1));
        }

        Assert.Equal(40, registry.Count);
    }

    [Fact]
    public void SeedItselfWhenNobodySaysHow()
    {
        // The parameterless constructor is what the running program uses.
        var registry = new Registry();
        Assert.InRange(registry.FreshSchoolCode().Value, 1000, 9999);
        Assert.Equal(new ManagerId(1), registry.NextManagerId());
    }

    [Fact]
    public void GenerateTheSameCodesTwiceFromTheSameSeed() =>
        Assert.Equal(new Registry(99).FreshSchoolCode(), new Registry(99).FreshSchoolCode());

    [Fact]
    public void ProduceCodesInsideTheFourDigitRange()
    {
        var registry = new Registry(3);
        for (var i = 0; i < 200; i++)
        {
            Assert.InRange(registry.FreshSchoolCode().Value, 1000, 9999);
        }
    }

    [Fact]
    public void StillTerminateWhenEveryCodeIsTaken()
    {
        var registry = new Registry(5);
        for (var n = 1000; n <= 9999; n++)
        {
            registry.InsertSchool(Bare(n, n));
        }

        // The random probe cannot find a free code, the linear sweep finds
        // none either, and the call still returns rather than spinning.
        Assert.Equal(new SchoolCode(0), registry.FreshSchoolCode());
    }

    [Fact]
    public void FallBackToALinearSweepWhenTheRandomProbeKeepsColliding()
    {
        var registry = new Registry(5);
        for (var n = 1000; n <= 9999; n++)
        {
            if (n != 4242)
            {
                registry.InsertSchool(Bare(n, n));
            }
        }

        Assert.Equal(new SchoolCode(4242), registry.FreshSchoolCode());
    }

    [Fact]
    public void StoreAndFindASchoolAndNameOneItDoesNotHold()
    {
        var registry = new Registry(1);
        var school = Bare(1000);
        registry.InsertSchool(school);

        Assert.Same(school, registry.GetSchool(new SchoolCode(1000)));
        Assert.Equal(1, registry.Count);
        Assert.False(registry.IsEmpty);
        Assert.Throws<SchoolNotFoundException>(() => registry.GetSchool(new SchoolCode(9999)));
    }

    [Fact]
    public void ListSchoolsByCodeNumber()
    {
        var registry = new Registry(1);
        var manager = 1;
        foreach (var n in new[] { 3000, 1000, 2000 })
        {
            registry.InsertSchool(Bare(n, manager++));
        }

        Assert.Equal(
            ["WEB3-1000", "WEB3-2000", "WEB3-3000"],
            registry.Schools().Select(s => s.Code.ToString()));
    }

    private static (Registry Registry, SchoolCode A, SchoolCode B) TwoSchools()
    {
        var registry = new Registry(1);
        var a = new School(new SchoolCode(1000), "A", "addr", Owner(1), Seed.Catalogue());
        var b = new School(new SchoolCode(2000), "B", "addr", Owner(2), Seed.Catalogue());
        registry.InsertSchool(a);
        registry.InsertSchool(b);

        registry.AddTeacher(a.Code, new Teacher(new TeacherId(1), Fixtures.Person("Bola Ade")));
        registry.AddStudent(a.Code, new Student(new StudentId(1), Fixtures.Person("Dami Ola")));
        registry.AddTeacher(b.Code, new Teacher(new TeacherId(2), Fixtures.Person("Femi Ojo")));
        registry.AddStudent(b.Code, new Student(new StudentId(2), Fixtures.Person("Gbenga Alao")));

        return (registry, a.Code, b.Code);
    }

    [Fact]
    public void RouteEveryPersonToTheirOwnSchool()
    {
        var (registry, a, b) = TwoSchools();

        Assert.Equal(a, registry.SchoolOfManager(new ManagerId(1)));
        Assert.Equal(a, registry.SchoolOfTeacher(new TeacherId(1)));
        Assert.Equal(a, registry.SchoolOfStudent(new StudentId(1)));
        Assert.Equal(b, registry.SchoolOfManager(new ManagerId(2)));
        Assert.Equal(b, registry.SchoolOfTeacher(new TeacherId(2)));
        Assert.Equal(b, registry.SchoolOfStudent(new StudentId(2)));
    }

    [Fact]
    public void NameAnIdItHasNeverSeen()
    {
        var (registry, _, _) = TwoSchools();

        Assert.Throws<ManagerNotFoundException>(() => registry.SchoolOfManager(new ManagerId(99)));
        Assert.Throws<TeacherNotFoundException>(() => registry.SchoolOfTeacher(new TeacherId(99)));
        Assert.Throws<StudentNotFoundException>(() => registry.SchoolOfStudent(new StudentId(99)));
    }

    [Fact]
    public void PassAnIdUsedAtItsOwnSchool()
    {
        var (registry, a, _) = TwoSchools();
        registry.AssertTeacherAt(new TeacherId(1), a);
        registry.AssertStudentAt(new StudentId(1), a);
    }

    [Fact]
    public void RefuseAnIdUsedAtAnotherSchoolNamingBoth()
    {
        var (registry, a, b) = TwoSchools();

        var problem = Assert.Throws<WrongSchoolException>(
            () => registry.AssertTeacherAt(new TeacherId(1), b));
        Assert.Contains("WEB3-1000", problem.Message, StringComparison.Ordinal);
        Assert.Contains("WEB3-2000", problem.Message, StringComparison.Ordinal);

        Assert.Throws<WrongSchoolException>(() => registry.AssertStudentAt(new StudentId(1), b));
        Assert.Throws<WrongSchoolException>(() => registry.AssertStudentAt(new StudentId(2), a));
    }

    [Fact]
    public void AddPeopleToTheSchoolAndTheRoutingIndexTogether()
    {
        var (registry, a, _) = TwoSchools();
        Assert.Equal(1, registry.GetSchool(a).TeacherCount);
        Assert.Equal("Dami Ola", registry.GetSchool(a).GetStudent(new StudentId(1)).Contact.Name);
    }

    [Fact]
    public void ForwardCourseAndLinkWorkToTheNamedSchool()
    {
        var registry = new Registry(1);
        registry.InsertSchool(new School(
            new SchoolCode(1000), "Web3 Academy", "addr", Owner(1), Seed.Catalogue()));
        var at = new SchoolCode(1000);

        registry.AddCourse(at, new Course(Fixtures.Code("COBOL"), "COBOL Basics", []));
        Assert.Equal(6, registry.GetSchool(at).CourseCount);

        registry.Link(at, new TeacherId(1), Fixtures.Code("RUST"));
        Assert.True(registry.GetSchool(at).Teaches(new TeacherId(1), Fixtures.Code("RUST")));
        Assert.Equal(new TeacherId(1), registry.Unlink(at, Fixtures.Code("RUST")));
        Assert.Null(registry.Unlink(at, Fixtures.Code("RUST")));
    }
}
