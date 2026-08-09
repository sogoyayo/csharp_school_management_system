using SchoolMs.Domain;
using SchoolMs.Services;

namespace SchoolMs.Cli.Portals;

/// <summary>
/// The manager's portal — the school's owner.
/// </summary>
/// <remarks>
/// Runs the school: courses, people, who teaches what, who takes what. One
/// thing it deliberately cannot do is edit a grading scale; that belongs to
/// the teacher assigned to the course, and the menu reflects it by offering
/// only a read-only view.
/// </remarks>
internal static class ManagerPortal
{
    private static readonly string[] Options =
    [
        "School profile",
        "Courses",
        "Teachers",
        "Students",
        "Assign a teacher to a course",
        "Unassign a teacher from a course",
        "Enrol a student in a course",
        "Drop a student from a course",
        "Create a course",
        "Results and graduation roll",
    ];

    public static void Run(Term term, SchoolServices services, SchoolCode school)
    {
        while (true)
        {
            term.Say($"\n[manager @ {services.Store.GetSchool(school).Name} / {school}]\n");

            switch (Shared.Menu(term, "Manager", Options))
            {
                case 0: return;
                case 1: Profile(term, services, school); break;
                case 2: Courses(term, services, school); break;
                case 3: Teachers(term, services, school); break;
                case 4: Students(term, services, school); break;
                case 5: Assign(term, services, school); break;
                case 6: Unassign(term, services, school); break;
                case 7: Enrol(term, services, school); break;
                case 8: Drop(term, services, school); break;
                case 9: CreateCourse(term, services, school); break;
                case 10: Roll(term, services, school); break;
                default: throw new InvalidOperationException("Menu bounds the choice");
            }
        }
    }

    private static void Profile(Term term, SchoolServices services, SchoolCode school)
    {
        term.Say(Render.Rule("School profile"));
        term.Say(Render.SchoolProfile(services.Store.GetSchool(school)));
    }

    private static void Courses(Term term, SchoolServices services, SchoolCode school)
    {
        term.Say(Render.Rule("Courses"));
        foreach (var course in services.Store.GetSchool(school).CoursesSorted)
        {
            term.Say($"  {Render.CourseLine(course)}\n");
        }

        if (!term.AskConfirm("inspect one? (y/n)"))
        {
            return;
        }

        if (!term.TryPick(
            "Which course?", Shared.CourseChoices(services.Store.GetSchool(school)), out var picked))
        {
            return;
        }

        var chosen = services.Store.GetSchool(school).GetCourse(picked);
        term.Say(Render.Rule($"{chosen.Code} — {chosen.Title}"));
        term.Say("\n  Grading scale (owned by the assigned teacher)\n");
        term.Say(Render.GradingTable(chosen.Grading));
        term.Say("\n  Questions\n");

        for (var i = 0; i < chosen.Questions.Count; i++)
        {
            var question = chosen.Questions[i];
            term.Say($"  {i + 1,2}. [{question.Kind.Label}] {question.Prompt}\n");
            term.Say($"      answer: {Render.CorrectAnswer(question)}\n");
        }
    }

    private static void Teachers(Term term, SchoolServices services, SchoolCode school)
    {
        term.Say(Render.Rule("Teachers"));
        foreach (var option in Shared.TeacherChoices(services.Store.GetSchool(school)))
        {
            term.Say($"  {option.Label}\n");
        }

        if (!term.AskConfirm("add a teacher? (y/n)"))
        {
            return;
        }

        var contact = Shared.AskContact(term);
        if (term.TryReport(() => services.Registration.AddTeacher(school, contact), out var id))
        {
            term.Say($"  + registered as {id}\n");
        }
    }

    private static void Students(Term term, SchoolServices services, SchoolCode school)
    {
        term.Say(Render.Rule("Students"));
        foreach (var option in Shared.StudentChoices(services.Store.GetSchool(school)))
        {
            term.Say($"  {option.Label}\n");
        }

        if (!term.AskConfirm("add a student? (y/n)"))
        {
            return;
        }

        var contact = Shared.AskContact(term);
        if (term.TryReport(() => services.Registration.AddStudent(school, contact), out var id))
        {
            term.Say($"  + registered as {id}\n");
        }
    }

    private static void Assign(Term term, SchoolServices services, SchoolCode school)
    {
        var found = services.Store.GetSchool(school);
        if (!term.TryPick("Which teacher?", Shared.TeacherChoices(found), out var teacher)
            || !term.TryPick("Which course?", Shared.CourseChoices(found), out var course))
        {
            return;
        }

        if (term.ReportDone(() => services.Assignment.Assign(school, teacher, course)))
        {
            term.Say($"  + {teacher} now teaches {course}\n");
        }
    }

    private static void Unassign(Term term, SchoolServices services, SchoolCode school)
    {
        var found = services.Store.GetSchool(school);
        if (!term.TryPick("Free which course?", Shared.CourseChoices(found), out var course))
        {
            return;
        }

        if (term.TryReport(() => services.Assignment.Unassign(school, course), out var was))
        {
            term.Say($"  - {was} no longer teaches {course}\n");
        }
    }

    private static void Enrol(Term term, SchoolServices services, SchoolCode school)
    {
        var found = services.Store.GetSchool(school);
        if (!term.TryPick("Which student?", Shared.StudentChoices(found), out var student)
            || !term.TryPick("Into which course?", Shared.OpenCourseChoices(found), out var course))
        {
            return;
        }

        if (term.ReportDone(() => services.Enrollment.Enroll(school, student, course)))
        {
            term.Say($"  + {student} is enrolled in {course}\n");
        }
    }

    private static void Drop(Term term, SchoolServices services, SchoolCode school)
    {
        var found = services.Store.GetSchool(school);
        if (!term.TryPick("Which student?", Shared.StudentChoices(found), out var student))
        {
            return;
        }

        var held = found.GetStudent(student).Enrolments
            .Select(code => new Option<CourseCode>(code.ToString(), code))
            .ToList();

        if (!term.TryPick("Drop which course?", held, out var course))
        {
            return;
        }

        term.Say($"  ! dropping also erases their {course} score and any graduation\n");
        if (!term.AskConfirm("proceed? (y/n)"))
        {
            return;
        }

        if (term.ReportDone(() => services.Enrollment.Drop(school, student, course)))
        {
            term.Say($"  - {student} dropped {course}\n");
        }
    }

    private static void CreateCourse(Term term, SchoolServices services, SchoolCode school)
    {
        term.Say(Render.Rule("Create a course"));
        var code = term.Ask("course code", CourseCode.Parse);
        var title = term.AskText("title", Validate.CourseTitle);

        term.Say(
            $"\n  A course needs {Course.QuestionsPerCourse} questions before anyone can enrol or sit it.\n");
        var questions = AuthorQuestions(term, Course.QuestionsPerCourse);

        if (term.TryReport(
            () => services.School.CreateCourse(school, code, title, questions), out var state))
        {
            term.Say($"  + {code} created ({(state == CourseState.Open ? "open" : "draft")})\n");
        }
    }

    /// <summary>Walks the manager through authoring a question set.</summary>
    private static IReadOnlyList<Question> AuthorQuestions(Term term, int count)
    {
        var kinds = new List<Option<int>>
        {
            new("multiple choice", 1),
            new("true / false", 2),
            new("fill in the gap", 3),
        };

        var questions = new List<Question>();
        while (questions.Count < count)
        {
            term.Say($"\n  Question {questions.Count + 1} of {count}\n");

            if (!term.TryPick("Question type", kinds, out var kind))
            {
                term.Say("  ! a type is required\n");
                continue;
            }

            var prompt = term.AskText("question", Validate.QuestionText);

            if (kind == 1)
            {
                var n = term.AskInt("how many options", 2, 6);
                var options = new List<string>();
                for (var i = 1; i <= n; i++)
                {
                    options.Add(term.AskText($"option {i}", Validate.AnswerText));
                }

                var correct = term.AskInt("correct option", 1, n);
                questions.Add(Questions.MultipleChoice(prompt, options, correct - 1));
            }
            else if (kind == 2)
            {
                questions.Add(Questions.TrueFalse(prompt, term.AskConfirm("is it true? (y/n)")));
            }
            else
            {
                var n = term.AskInt("how many accepted answers", 1, 4);
                var accepted = new List<string>();
                for (var i = 1; i <= n; i++)
                {
                    accepted.Add(term.AskText($"answer {i}", Validate.AnswerText));
                }

                questions.Add(Questions.FillInGap(prompt, [.. accepted]));
            }
        }

        return questions;
    }

    private static void Roll(Term term, SchoolServices services, SchoolCode school)
    {
        term.Say(Render.Rule("Results and graduation roll"));
        var reports = services.Reporting.SchoolRoll(school);
        if (reports.Count == 0)
        {
            term.Say("  (no students yet)\n");
            return;
        }

        var graduated = reports.Count(r => r.Graduated);
        foreach (var report in reports)
        {
            term.Say(Render.StudentReport(report));
        }

        term.Say($"\n  {graduated} of {reports.Count} students have graduated.\n");

        term.Say(Render.Rule("Grading scales"));
        foreach (var course in services.Store.GetSchool(school).CoursesSorted)
        {
            var owner = course.Teacher?.ToString() ?? "unassigned";
            var passMark = services.Grading.Template(school, course.Code).PassMark;
            term.Say($"  {course.Code,-9} pass mark {passMark,-4} scale owned by {owner}\n");
        }
    }
}
