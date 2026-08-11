using SchoolMs.Domain;

namespace SchoolMs.Tests;

public sealed class RegistrationTests
{
    [Fact]
    public void AcceptARealSchoolCodeAndRefuseAnythingElse()
    {
        var svc = Fixtures.NewServices();
        var school = Fixtures.NewSchool(svc);

        Assert.Equal(school, svc.Registration.VerifySchoolCode(school));
        Assert.Throws<WrongSchoolCodeException>(
            () => svc.Registration.VerifySchoolCode(new SchoolCode(1)));
    }

    [Fact]
    public void NumberTeachersAndStudentsFromSeparateSequences()
    {
        var svc = Fixtures.NewServices();
        var school = Fixtures.NewSchool(svc);

        Assert.Equal(
            new TeacherId(1), svc.Registration.AddTeacher(school, Fixtures.Person("Bola Ade")));
        Assert.Equal(
            new StudentId(1), svc.Registration.AddStudent(school, Fixtures.Person("Dami Ola")));
        Assert.Equal(
            new TeacherId(2), svc.Registration.AddTeacher(school, Fixtures.Person("Chidi Eze")));

        Assert.Equal(2, svc.Store.GetSchool(school).TeacherCount);
        Assert.Equal(1, svc.Store.GetSchool(school).StudentCount);
    }

    [Fact]
    public void NumberPeopleGloballySoALoginResolvesItsSchoolInOneLookup()
    {
        var svc = Fixtures.NewServices();
        var a = Fixtures.NewSchool(svc, "Web3 Academy");
        var b = Fixtures.NewSchool(svc, "Lagos Tech");

        var first = svc.Registration.AddTeacher(a, Fixtures.Person("Bola Ade"));
        var second = svc.Registration.AddTeacher(b, Fixtures.Person("Chidi Eze"));

        Assert.Equal(new TeacherId(1), first);
        Assert.Equal(new TeacherId(2), second);
        Assert.Equal(a, svc.Store.SchoolOfTeacher(first));
        Assert.Equal(b, svc.Store.SchoolOfTeacher(second));
    }

    [Fact]
    public void ValidateContactDetailsBeforeAllocatingAnId()
    {
        var svc = Fixtures.NewServices();
        var school = Fixtures.NewSchool(svc);

        Assert.Throws<ValidationException>(() => svc.Registration.AddTeacher(
            school, new Contact("B", "b@c.ng", "08031234567")));

        Assert.Equal(
            new TeacherId(1),
            svc.Registration.AddTeacher(school, Fixtures.Person("Bola Ade")));
    }

    [Fact]
    public void RefuseToRegisterIntoASchoolThatDoesNotExist()
    {
        var svc = Fixtures.NewServices();

        Assert.Throws<SchoolNotFoundException>(
            () => svc.Registration.AddTeacher(new SchoolCode(1), Fixtures.Person("Bola Ade")));
        Assert.Throws<SchoolNotFoundException>(
            () => svc.Registration.AddStudent(new SchoolCode(1), Fixtures.Person("Dami Ola")));
    }
}
