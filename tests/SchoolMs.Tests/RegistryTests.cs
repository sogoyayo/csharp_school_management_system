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
}
