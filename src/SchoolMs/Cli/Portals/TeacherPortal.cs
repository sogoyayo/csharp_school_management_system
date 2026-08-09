using SchoolMs.Domain;
using SchoolMs.Services;

namespace SchoolMs.Cli.Portals;

/// <summary>
/// The teacher's portal.
/// </summary>
/// <remarks>
/// Everything here is scoped to the courses this teacher actually holds. The
/// menus only ever list those — and the services check again anyway, so the
/// rule survives even if a menu were wrong.
/// </remarks>
internal static class TeacherPortal
{
    private static readonly string[] Options =
    [
        "My courses",
        "Roster and results",
        "Edit a grading scale",
        "Mark a student as graduated",
        "Revoke a graduation",
    ];

    public static void Run(
        Term term,
        SchoolServices services,
        SchoolCode school,
        TeacherId teacher)
    {
        term.Say($"\nWelcome back, {services.Store.GetSchool(school).GetTeacher(teacher).Contact.Name}.\n");

        while (true)
        {
            var held = MyCourses(services, school, teacher).Count;
            term.Say($"\n[{teacher} @ {school}] holding {held} course(s)\n");

            switch (Shared.Menu(term, "Teacher", Options))
            {
                case 0: return;
                case 1: ListCourses(term, services, school, teacher); break;
                case 2: Roster(term, services, school, teacher); break;
                case 3: EditScale(term, services, school, teacher); break;
                case 4: Graduate(term, services, school, teacher); break;
                case 5: Revoke(term, services, school, teacher); break;
                default: throw new InvalidOperationException("Menu bounds the choice");
            }
        }
    }

    /// <summary>The only courses this portal will ever offer.</summary>
    private static IReadOnlyList<Option<CourseCode>> MyCourses(
        SchoolServices services,
        SchoolCode school,
        TeacherId teacher) => services.Store.GetSchool(school)
            .CoursesOf(teacher)
            .Select(c => new Option<CourseCode>($"{c.Code,-9} {c.Title}", c.Code))
            .ToList();

    private static void ListCourses(
        Term term,
        SchoolServices services,
        SchoolCode school,
        TeacherId id)
    {
        term.Say(Render.Rule("My courses"));
        var held = services.Store.GetSchool(school).CoursesOf(id);
        if (held.Count == 0)
        {
            term.Say("  (the manager has not assigned you a course yet)\n");
            return;
        }

        foreach (var course in held)
        {
            term.Say($"  {Render.CourseLine(course)}\n");
            term.Say(Render.GradingTable(course.Grading));
        }
    }

    private static void Roster(
        Term term,
        SchoolServices services,
        SchoolCode school,
        TeacherId id)
    {
        if (!term.TryPick(
            "Which of your courses?", MyCourses(services, school, id), out var course))
        {
            return;
        }

        term.Say(Render.Rule($"{course} roster"));
        var rows = services.Reporting.CourseResults(school, course);
        if (rows.Count == 0)
        {
            term.Say("  (nobody is enrolled yet)\n");
            return;
        }

        foreach (var row in rows)
        {
            term.Say($"  {row.Student,-9} {row.Name,-24}\n");
            term.Say($"{Render.ResultLine(row.Result)}\n");
        }
    }

    private static void EditScale(
        Term term,
        SchoolServices services,
        SchoolCode school,
        TeacherId id)
    {
        if (!term.TryPick(
            "Rescale which of your courses?", MyCourses(services, school, id), out var course))
        {
            return;
        }

        term.Say(Render.Rule($"{course} grading scale"));
        term.Say("  Current:\n");
        term.Say(Render.GradingTable(services.Grading.Template(school, course)));
        term.Say(
            "\n  Bands must cover 0-100 with no gaps or overlaps, and the pass mark\n"
            + "  must sit on a band's lower edge.\n");

        var count = term.AskInt("how many bands", 2, 8);
        var bands = new List<Band>();
        for (var i = 1; i <= count; i++)
        {
            term.Say($"\n  Band {i} of {count}\n");
            var letter = term.AskText(
                "letter",
                value => value.Length == 1 && char.IsLetter(value[0]) ? null : "a single letter");
            var label = term.AskText("label", Validate.GradeLabel);
            var low = term.AskInt("lowest score", 0, 100);
            var high = term.AskInt("highest score", 0, 100);
            bands.Add(Grades.Of(letter[0], label, low, high));
        }

        var passMark = term.AskInt("pass mark", 0, 1000);

        if (!term.TryReport(
            () => services.Grading.UpdateTemplate(school, id, course, bands, passMark),
            out var outcome))
        {
            term.Say("  (the existing scale is unchanged)\n");
            return;
        }

        term.Say($"\n  + {course} rescaled; pass mark is now {outcome.PassMark}\n");
        term.Say(Render.GradingTable(services.Grading.Template(school, course)));

        if (outcome.Unreachable.Count > 0)
        {
            term.Say(
                $"  ! warning: with {Course.PointsPerQuestion}-point questions, no score can "
                + $"land in band(s) {string.Join(", ", outcome.Unreachable)}\n");
        }

        if (outcome.Revoked.Count == 0)
        {
            term.Say("  no graduations were affected.\n");
        }
        else
        {
            term.Say($"  ! {outcome.Revoked.Count} graduation(s) revoked — now below the pass mark:\n");
            foreach (var student in outcome.Revoked)
            {
                term.Say(
                    $"    - {student} {services.Store.GetSchool(school).GetStudent(student).Contact.Name}\n");
            }
        }
    }

    private static void Graduate(
        Term term,
        SchoolServices services,
        SchoolCode school,
        TeacherId id)
    {
        if (!term.TryPick(
                "Which of your courses?", MyCourses(services, school, id), out var course)
            || !term.TryPick(
                "Graduate which student?",
                Shared.RosterChoices(services.Store.GetSchool(school), course),
                out var student))
        {
            return;
        }

        if (!term.TryReport(
            () => services.Marking.MarkGraduated(school, id, student, course), out var score))
        {
            return;
        }

        term.Say($"  + {student} graduated {course} with {score}\n");
        var report = services.Reporting.StudentReport(school, student);
        if (report.Graduated)
        {
            term.Say("  ** they have now graduated from the school **\n");
        }
        else
        {
            term.Say("  still outstanding elsewhere:\n");
            foreach (var reason in report.Outstanding)
            {
                term.Say($"    - {reason}\n");
            }
        }
    }

    private static void Revoke(
        Term term,
        SchoolServices services,
        SchoolCode school,
        TeacherId id)
    {
        if (!term.TryPick(
                "Which of your courses?", MyCourses(services, school, id), out var course)
            || !term.TryPick(
                "Revoke whose graduation?",
                Shared.RosterChoices(services.Store.GetSchool(school), course),
                out var student))
        {
            return;
        }

        if (term.ReportDone(() => services.Marking.RevokeGraduation(school, id, student, course)))
        {
            term.Say($"  - {student}'s {course} graduation was revoked\n");
        }
    }
}
