using SchoolMs.Domain;
using SchoolMs.Services;

namespace SchoolMs.Tests;

public sealed class SchoolServiceTests
{
    private static IReadOnlyList<Question> Paper(int n = Course.QuestionsPerCourse) =>
        [.. Enumerable.Range(0, n).Select(i => Questions.TrueFalse($"statement {i}", true))];

    [Fact]
    public void ReturnACodeAManagerAndTheSeededCourseCount()
    {
        var svc = Fixtures.NewServices();
        var made = svc.School.Create(
            new NewSchool("Web3 Academy", "12 Admiralty Way, Lekki", Fixtures.Person("Ada Obi")));

        Assert.InRange(made.Code.Value, 1000, 9999);
        Assert.Equal(new ManagerId(1), made.Manager);
        Assert.Equal(5, made.SeededCourses);
        Assert.Equal(5, svc.Store.GetSchool(made.Code).CourseCount);
    }

    [Fact]
    public void InstallTheOwnerAsTheSchoolsOneManager()
    {
        var svc = Fixtures.NewServices();
        var made = svc.School.Create(
            new NewSchool("Web3 Academy", "12 Admiralty Way, Lekki", Fixtures.Person("Ada Obi")));

        var school = svc.Store.GetSchool(made.Code);
        Assert.Equal(made.Manager, school.Manager.Id);
        Assert.Equal("Ada Obi", school.Manager.Contact.Name);
        Assert.Equal(made.Code, svc.Store.SchoolOfManager(made.Manager));
    }

    [Fact]
    public void TrimTheNameAndAddressItStores()
    {
        var svc = Fixtures.NewServices();
        var made = svc.School.Create(new NewSchool(
            "  Web3 Academy  ", "  12 Admiralty Way, Lekki  ", Fixtures.Person("Ada Obi")));

        Assert.Equal("Web3 Academy", svc.Store.GetSchool(made.Code).Name);
        Assert.Equal("12 Admiralty Way, Lekki", svc.Store.GetSchool(made.Code).Address);
    }

    public static TheoryData<string, NewSchool> BadRequests => new()
    {
        {
            "a two-letter name",
            new NewSchool("Ac", "12 Admiralty Way", Fixtures.Person("Ada Obi"))
        },
        {
            "a four-letter address",
            new NewSchool("Web3 Academy", "Lekk", Fixtures.Person("Ada Obi"))
        },
        {
            "a one-letter owner",
            new NewSchool("Web3 Academy", "12 Admiralty Way", Fixtures.Person("A"))
        },
        {
            "a malformed owner email",
            new NewSchool(
                "Web3 Academy", "12 Admiralty Way", new Contact("Ada Obi", "ada", "08031234567"))
        },
        {
            "a too-short owner phone",
            new NewSchool(
                "Web3 Academy", "12 Admiralty Way", new Contact("Ada Obi", "ada@web3.ng", "123"))
        },
    };

    [Theory]
    [MemberData(nameof(BadRequests))]
    public void RefuseAMalformedRequestAndStoreNothing(string why, NewSchool request)
    {
        Assert.NotEmpty(why);

        var svc = Fixtures.NewServices();
        Assert.Throws<ValidationException>(() => svc.School.Create(request));
        Assert.True(svc.Store.IsEmpty);
    }

    [Fact]
    public void KeepTwoSchoolsEntirelyIndependent()
    {
        var svc = Fixtures.NewServices();
        var a = Fixtures.NewSchool(svc, "Web3 Academy");
        var b = Fixtures.NewSchool(svc, "Lagos Tech");

        Assert.NotEqual(a, b);
        Assert.Equal(2, svc.Store.Count);

        Fixtures.TeacherFor(svc, a, "RUST", "Bola Ade");

        Assert.Equal(new TeacherId(1), svc.Store.GetSchool(a).GetCourse(Fixtures.Code("RUST")).Teacher);
        Assert.Null(svc.Store.GetSchool(b).GetCourse(Fixtures.Code("RUST")).Teacher);
    }

    [Fact]
    public void LandAnAuthoredCourseAsADraftUntilItHasAFullQuestionSet()
    {
        var svc = Fixtures.NewServices();
        var school = Fixtures.NewSchool(svc);

        Assert.Equal(
            CourseState.Draft,
            svc.School.CreateCourse(school, Fixtures.Code("COBOL"), "COBOL Basics", Paper(3)));
        Assert.Equal(
            CourseState.Open,
            svc.School.CreateCourse(school, Fixtures.Code("GO"), "Go Basics", Paper()));
        Assert.Equal(7, svc.Store.GetSchool(school).CourseCount);
    }

    [Fact]
    public void RefuseACodeTheSchoolAlreadyUses()
    {
        var svc = Fixtures.NewServices();
        var school = Fixtures.NewSchool(svc);

        Assert.Throws<DuplicateCourseException>(
            () => svc.School.CreateCourse(school, Fixtures.Code("RUST"), "Rust Again", Paper()));
    }

    [Fact]
    public void RefuseATitleTooShortToMeanAnything()
    {
        var svc = Fixtures.NewServices();
        var school = Fixtures.NewSchool(svc);

        Assert.Throws<ValidationException>(
            () => svc.School.CreateCourse(school, Fixtures.Code("COBOL"), "Co", Paper()));
        Assert.False(svc.Store.GetSchool(school).HasCourse(Fixtures.Code("COBOL")));
    }

    [Fact]
    public void RefuseToAuthorIntoASchoolThatDoesNotExist() => Assert.Throws<SchoolNotFoundException>(
        () => Fixtures.NewServices().School.CreateCourse(
            new SchoolCode(1), Fixtures.Code("COBOL"), "COBOL Basics", Paper()));
}
