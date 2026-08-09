using SchoolMs.Domain;

namespace SchoolMs.Cli.Portals;

/// <summary>The prompts and list-builders every portal shares.</summary>
internal static class Shared
{
    /// <summary>
    /// Collects a person's details. Used by all three registration routes so a
    /// teacher and a student are asked for exactly the same things.
    /// </summary>
    public static Contact AskContact(Term term)
    {
        var name = term.AskText("full name", Validate.PersonName);
        var email = term.AskText("email", Validate.Email);
        var phone = term.AskText("phone", Validate.Phone);
        return new Contact(name, email, phone);
    }

    public static IReadOnlyList<Option<CourseCode>> CourseChoices(School school) =>
        school.CoursesSorted
            .Select(c => new Option<CourseCode>(Render.CourseLine(c), c.Code))
            .ToList();

    public static IReadOnlyList<Option<CourseCode>> OpenCourseChoices(School school) =>
        school.CoursesSorted
            .Where(c => c.IsOpen)
            .Select(c => new Option<CourseCode>($"{c.Code,-9} {c.Title}", c.Code))
            .ToList();

    public static IReadOnlyList<Option<TeacherId>> TeacherChoices(School school) =>
        school.TeachersSorted
            .Select(t => new Option<TeacherId>(
                $"{t.Id} {t.Contact.Name,-24} holds {school.CoursesOf(t.Id).Count} course(s)",
                t.Id))
            .ToList();

    public static IReadOnlyList<Option<StudentId>> StudentChoices(School school) =>
        school.StudentsSorted
            .Select(s => new Option<StudentId>(
                $"{s.Id} {s.Contact.Name,-24} " + (s.Enrolments.Count == 0
                    ? "no courses"
                    : string.Join(", ", s.Enrolments)),
                s.Id))
            .ToList();

    /// <summary>Students holding one course.</summary>
    public static IReadOnlyList<Option<StudentId>> RosterChoices(School school, CourseCode course) =>
        school.Roster(course)
            .Select(s =>
            {
                var score = school.LiveScore(s.Id, course);
                var state = score is null ? "not sat" : $"scored {score}";
                var mark = school.IsGraduated(s.Id, course) ? " [graduated]" : string.Empty;
                return new Option<StudentId>($"{s.Id} {s.Contact.Name,-24} {state}{mark}", s.Id);
            })
            .ToList();

    /// <summary>Prints a heading and returns the chosen menu index.</summary>
    public static int Menu(Term term, string title, IReadOnlyList<string> options)
    {
        term.Say(Render.Rule(title));
        for (var i = 0; i < options.Count; i++)
        {
            term.Say($"  {i + 1}) {options[i]}\n");
        }

        term.Say("  0) back\n");
        return term.AskChoice("choose", options.Count);
    }
}
