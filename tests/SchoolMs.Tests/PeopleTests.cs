using SchoolMs.Domain;

namespace SchoolMs.Tests;

public sealed class PeopleTests
{
    private static Student Someone() => new(new StudentId(1), Fixtures.Person("Ada Obi"));

    [Fact]
    public void StartEmptyWithRoom()
    {
        var student = Someone();
        Assert.Empty(student.Enrolments);
        Assert.True(student.HasRoom);
    }

    [Fact]
    public void AcceptUpToTheCapThenRefuse()
    {
        var student = Someone();
        Assert.True(student.AddEnrolment(Fixtures.Code("RUST")));
        Assert.True(student.AddEnrolment(Fixtures.Code("SOLIDITY")));
        Assert.False(student.HasRoom);
        Assert.False(student.AddEnrolment(Fixtures.Code("WEB3")));
        Assert.Equal(Student.MaxEnrolments, student.Enrolments.Count);
    }

    [Fact]
    public void RefuseADuplicateEvenWithRoomToSpare()
    {
        var student = Someone();
        student.AddEnrolment(Fixtures.Code("RUST"));
        Assert.False(student.AddEnrolment(Fixtures.Code("RUST")));
        Assert.Single(student.Enrolments);
    }

    [Fact]
    public void FreeASlotWhenDropping()
    {
        var student = Someone();
        student.AddEnrolment(Fixtures.Code("RUST"));
        student.AddEnrolment(Fixtures.Code("SOLIDITY"));

        Assert.True(student.RemoveEnrolment(Fixtures.Code("RUST")));
        Assert.True(student.AddEnrolment(Fixtures.Code("WEB3")));
        Assert.Equal(
            [Fixtures.Code("SOLIDITY"), Fixtures.Code("WEB3")], student.Enrolments);
    }

    [Fact]
    public void ReportNoChangeWhenDroppingSomethingNotHeld() =>
        Assert.False(Someone().RemoveEnrolment(Fixtures.Code("RUST")));

    [Fact]
    public void MatchOnlyTheHeldCourses()
    {
        var student = Someone();
        student.AddEnrolment(Fixtures.Code("RUST"));
        Assert.True(student.IsEnrolledIn(Fixtures.Code("RUST")));
        Assert.False(student.IsEnrolledIn(Fixtures.Code("WEB3")));
    }
}
