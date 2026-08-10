using SchoolMs.Cli;
using SchoolMs.Domain;
using SchoolMs.Services;

namespace SchoolMs.Tests;

/// <summary>
/// Builders shared by the whole suite.
/// </summary>
/// <remarks>
/// These go through <see cref="SchoolServices"/> and the
/// <see cref="ISchoolStore"/> interface, never a concrete implementation — so
/// the tests exercise the same seam the CLI does. A test wanting a student who
/// scored 70 makes them sit a real quiz and answer seven questions correctly.
/// </remarks>
internal static class Fixtures
{
    public static CourseCode Code(string value) => CourseCode.Parse(value);

    public static Contact Person(string name) => new(name, "person@example.com", "08031234567");

    /// <summary>A service layer over a freshly seeded in-memory store.</summary>
    public static SchoolServices NewServices(int seed = 2026) => new(new Registry(seed));

    public static SchoolCode NewSchool(SchoolServices svc, string name = "Web3 Academy") =>
        svc.School.Create(new NewSchool(name, "12 Admiralty Way, Lekki", Person("Ada Obi"))).Code;

    public static TeacherId TeacherFor(
        SchoolServices svc,
        SchoolCode school,
        string course,
        string name)
    {
        var id = svc.Registration.AddTeacher(school, Person(name));
        svc.Assignment.Assign(school, id, Code(course));
        return id;
    }

    public static StudentId StudentIn(
        SchoolServices svc,
        SchoolCode school,
        string name,
        params string[] courses)
    {
        var id = svc.Registration.AddStudent(school, Person(name));
        foreach (var course in courses)
        {
            svc.Enrollment.Enroll(school, id, Code(course));
        }

        return id;
    }

    /// <summary>
    /// A paper for a course with exactly <paramref name="right"/> questions
    /// answered correctly and the rest deliberately wrong.
    /// </summary>
    public static IReadOnlyList<Answer> AnswersFor(
        SchoolServices svc,
        SchoolCode school,
        CourseCode course,
        int right) => svc.Store
            .GetSchool(school)
            .GetCourse(course)
            .Questions
            .Select((question, i) =>
            {
                var correct = i < right;
                return (Answer)(question.Kind switch
                {
                    QuestionKind.MultipleChoice mcq =>
                        new Answer.Choice(correct ? mcq.Correct : mcq.Correct + 50),
                    QuestionKind.TrueFalse trueFalse =>
                        new Answer.Bool(correct ? trueFalse.Correct : !trueFalse.Correct),
                    QuestionKind.FillInGap gap =>
                        new Answer.Text(correct ? gap.Accepted[0] : "definitely wrong"),
                    _ => throw new InvalidOperationException("unhandled kind"),
                });
            })
            .ToList();

    /// <summary>Sits a real quiz, scoring <c>right * 10</c>.</summary>
    public static QuizOutcome Sit(
        SchoolServices svc,
        SchoolCode school,
        StudentId student,
        string course,
        int right)
    {
        var subject = Code(course);
        return svc.Quiz.Submit(school, student, subject, AnswersFor(svc, school, subject, right));
    }

    /// <summary>A terminal reading canned input, plus the buffer capturing its output.</summary>
    public static (Term Term, StringOutput Output) Console(string input)
    {
        var output = new StringOutput();
        return (new Term(new StringLines(input), output), output);
    }
}
