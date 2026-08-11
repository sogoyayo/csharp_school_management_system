using SchoolMs.Domain;

namespace SchoolMs.Tests;

public sealed class StoreTests
{
    private static Manager Owner(int n) => new(new ManagerId(n), Fixtures.Person("Ada Obi"));

    private static Teacher Staff(int n) => new(new TeacherId(n), Fixtures.Person("Bola Ade"));

    private static Student Learner(int n, string name = "Dami Ola") =>
        new(new StudentId(n), Fixtures.Person(name));

    private static School NewSchool(int n = 1000) => new(
        new SchoolCode(n), "Web3 Academy", "12 Admiralty Way, Lekki", Owner(1), Seed.Catalogue());

    [Fact]
    public void OpenWithTheSeededCatalogueAndNobodyInIt()
    {
        var school = NewSchool();
        Assert.Equal(5, school.CourseCount);
        Assert.Equal(0, school.TeacherCount);
        Assert.Equal(0, school.StudentCount);
    }

    [Fact]
    public void KeepTheIdentityItWasCreatedWith()
    {
        var school = NewSchool(7314);
        Assert.Equal(new SchoolCode(7314), school.Code);
        Assert.Equal("Web3 Academy", school.Name);
        Assert.Equal("12 Admiralty Way, Lekki", school.Address);
        Assert.Equal(new ManagerId(1), school.Manager.Id);
    }

    [Fact]
    public void FindWhatItHoldsAndNameWhatItDoesNot()
    {
        var school = NewSchool();
        Assert.Equal("Rust Programming", school.GetCourse(Fixtures.Code("RUST")).Title);
        Assert.True(school.HasCourse(Fixtures.Code("RUST")));
        Assert.False(school.HasCourse(Fixtures.Code("COBOL")));
        Assert.Throws<CourseNotFoundException>(() => school.GetCourse(Fixtures.Code("COBOL")));
        Assert.Throws<TeacherNotFoundException>(() => school.GetTeacher(new TeacherId(9)));
        Assert.Throws<StudentNotFoundException>(() => school.GetStudent(new StudentId(9)));
    }

    [Fact]
    public void ListCoursesAlphabeticallyAndPeopleByIdNumber()
    {
        var school = NewSchool();
        Assert.Equal(
            ["PROMPT", "RUST", "SOLIDITY", "WEB2", "WEB3"],
            school.CoursesSorted.Select(c => c.Code.ToString()));

        foreach (var n in new[] { 3, 1, 12, 2 })
        {
            school.AddTeacher(Staff(n));
            school.AddStudent(Learner(n));
        }

        Assert.Equal(
            ["TCH-001", "TCH-002", "TCH-003", "TCH-012"],
            school.TeachersSorted.Select(t => t.Id.ToString()));
        Assert.Equal(
            ["STU-001", "STU-002", "STU-003", "STU-012"],
            school.StudentsSorted.Select(s => s.Id.ToString()));
    }

    [Fact]
    public void AcceptACourseTheManagerAuthored()
    {
        var school = NewSchool();
        school.AddCourse(new Course(
            Fixtures.Code("COBOL"), "COBOL Basics", [Questions.TrueFalse("statement", true)]));

        Assert.Equal(6, school.CourseCount);
        Assert.Equal("COBOL Basics", school.GetCourse(Fixtures.Code("COBOL")).Title);
    }

    [Fact]
    public void SetTheCourseTeacherAndTheReverseIndexTogether()
    {
        var school = NewSchool();
        school.AddTeacher(Staff(1));
        school.LinkTeacher(new TeacherId(1), Fixtures.Code("RUST"));

        Assert.Equal(new TeacherId(1), school.GetCourse(Fixtures.Code("RUST")).Teacher);
        Assert.True(school.Teaches(new TeacherId(1), Fixtures.Code("RUST")));
        Assert.Equal(["RUST"], school.CoursesOf(new TeacherId(1)).Select(c => c.Code.ToString()));
    }

    [Fact]
    public void LetOneTeacherHoldSeveralCoursesListedInOrder()
    {
        var school = NewSchool();
        school.LinkTeacher(new TeacherId(1), Fixtures.Code("WEB3"));
        school.LinkTeacher(new TeacherId(1), Fixtures.Code("RUST"));

        Assert.Equal(
            ["RUST", "WEB3"], school.CoursesOf(new TeacherId(1)).Select(c => c.Code.ToString()));
    }

    [Fact]
    public void ClearBothSidesOnUnlinkAndReportWhoHeldIt()
    {
        var school = NewSchool();
        school.LinkTeacher(new TeacherId(1), Fixtures.Code("RUST"));

        Assert.Equal(new TeacherId(1), school.UnlinkTeacher(Fixtures.Code("RUST")));
        Assert.Null(school.GetCourse(Fixtures.Code("RUST")).Teacher);
        Assert.False(school.Teaches(new TeacherId(1), Fixtures.Code("RUST")));
        Assert.Empty(school.CoursesOf(new TeacherId(1)));
    }

    [Fact]
    public void ReportNothingWhenUnlinkingAFreeOrUnknownCourse()
    {
        var school = NewSchool();
        Assert.Null(school.UnlinkTeacher(Fixtures.Code("RUST")));
        Assert.Null(school.UnlinkTeacher(Fixtures.Code("COBOL")));
    }

    [Fact]
    public void IgnoreALinkToACourseThisSchoolDoesNotHave()
    {
        var school = NewSchool();
        school.LinkTeacher(new TeacherId(1), Fixtures.Code("COBOL"));
        Assert.False(school.Teaches(new TeacherId(1), Fixtures.Code("COBOL")));
    }

    [Fact]
    public void BuildARosterFromEnrolmentsInIdOrder()
    {
        var school = NewSchool();
        var (one, two, three) = (Learner(2, "Bisi"), Learner(1, "Ada"), Learner(3, "Chidi"));
        foreach (var who in new[] { one, two, three })
        {
            school.AddStudent(who);
        }

        one.AddEnrolment(Fixtures.Code("RUST"));
        two.AddEnrolment(Fixtures.Code("RUST"));
        three.AddEnrolment(Fixtures.Code("WEB3"));

        Assert.Equal(
            ["STU-001", "STU-002"],
            school.Roster(Fixtures.Code("RUST")).Select(s => s.Id.ToString()));
        Assert.Empty(school.Roster(Fixtures.Code("PROMPT")));
    }

    [Fact]
    public void ReportNothingBeforeTheFirstSitting()
    {
        var school = NewSchool();
        Assert.Null(school.Attempts(new StudentId(1), Fixtures.Code("RUST")));
        Assert.Null(school.LiveScore(new StudentId(1), Fixtures.Code("RUST")));
    }

    [Fact]
    public void CreateAnAttemptLogOnDemandAndReturnTheSameOneThereafter()
    {
        var school = NewSchool();
        var log = school.AttemptsMut(new StudentId(1), Fixtures.Code("RUST"));
        log.Push([], 70);

        Assert.Same(log, school.AttemptsMut(new StudentId(1), Fixtures.Code("RUST")));
        Assert.Equal(1, school.Attempts(new StudentId(1), Fixtures.Code("RUST"))?.Count);
        Assert.Equal(70, school.LiveScore(new StudentId(1), Fixtures.Code("RUST")));
    }

    [Fact]
    public void KeepEachStudentCoursePairSeparate()
    {
        var school = NewSchool();
        school.AttemptsMut(new StudentId(1), Fixtures.Code("RUST")).Push([], 70);
        school.AttemptsMut(new StudentId(1), Fixtures.Code("WEB3")).Push([], 30);
        school.AttemptsMut(new StudentId(2), Fixtures.Code("RUST")).Push([], 90);

        Assert.Equal(70, school.LiveScore(new StudentId(1), Fixtures.Code("RUST")));
        Assert.Equal(30, school.LiveScore(new StudentId(1), Fixtures.Code("WEB3")));
        Assert.Equal(90, school.LiveScore(new StudentId(2), Fixtures.Code("RUST")));
        Assert.Null(school.LiveScore(new StudentId(2), Fixtures.Code("WEB3")));
    }

    [Fact]
    public void RecordAndClearAGraduationMark()
    {
        var school = NewSchool();
        Assert.False(school.IsGraduated(new StudentId(1), Fixtures.Code("RUST")));
        school.SetGraduated(new StudentId(1), Fixtures.Code("RUST"));
        Assert.True(school.IsGraduated(new StudentId(1), Fixtures.Code("RUST")));
        Assert.True(school.ClearGraduated(new StudentId(1), Fixtures.Code("RUST")));
        Assert.False(school.IsGraduated(new StudentId(1), Fixtures.Code("RUST")));
    }

    [Fact]
    public void ReportNoChangeWhenClearingAMarkNobodyHolds()
    {
        var school = NewSchool();
        Assert.False(school.ClearGraduated(new StudentId(1), Fixtures.Code("RUST")));
        school.SetGraduated(new StudentId(1), Fixtures.Code("RUST"));
        Assert.False(school.ClearGraduated(new StudentId(1), Fixtures.Code("WEB3")));
    }

    [Fact]
    public void MarkGraduationIdempotently()
    {
        var school = NewSchool();
        school.SetGraduated(new StudentId(1), Fixtures.Code("RUST"));
        school.SetGraduated(new StudentId(1), Fixtures.Code("RUST"));
        Assert.Equal([new StudentId(1)], school.GraduatesOf(Fixtures.Code("RUST")));
    }

    [Fact]
    public void ListACoursesGraduatesInIdOrder()
    {
        var school = NewSchool();
        foreach (var n in new[] { 3, 1, 2 })
        {
            school.SetGraduated(new StudentId(n), Fixtures.Code("RUST"));
        }

        school.SetGraduated(new StudentId(4), Fixtures.Code("WEB3"));

        Assert.Equal(
            [new StudentId(1), new StudentId(2), new StudentId(3)],
            school.GraduatesOf(Fixtures.Code("RUST")));
        Assert.Empty(school.GraduatesOf(Fixtures.Code("PROMPT")));
    }

    [Fact]
    public void EraseScoreAndGraduationTogetherWhenACourseIsDropped()
    {
        var school = NewSchool();
        school.AttemptsMut(new StudentId(1), Fixtures.Code("RUST")).Push([], 90);
        school.AttemptsMut(new StudentId(1), Fixtures.Code("WEB3")).Push([], 80);
        school.SetGraduated(new StudentId(1), Fixtures.Code("RUST"));
        school.SetGraduated(new StudentId(1), Fixtures.Code("WEB3"));

        school.ForgetRecord(new StudentId(1), Fixtures.Code("RUST"));

        Assert.Null(school.Attempts(new StudentId(1), Fixtures.Code("RUST")));
        Assert.False(school.IsGraduated(new StudentId(1), Fixtures.Code("RUST")));
        Assert.Equal(80, school.LiveScore(new StudentId(1), Fixtures.Code("WEB3")));
        Assert.True(school.IsGraduated(new StudentId(1), Fixtures.Code("WEB3")));
    }

    [Fact]
    public void ForgetARecordThatWasNeverThereWithoutComplaint()
    {
        var school = NewSchool();
        school.ForgetRecord(new StudentId(1), Fixtures.Code("RUST"));
        Assert.Null(school.Attempts(new StudentId(1), Fixtures.Code("RUST")));
    }
}
