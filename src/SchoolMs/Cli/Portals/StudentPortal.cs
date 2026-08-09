using System.Diagnostics;
using SchoolMs.Domain;
using SchoolMs.Services;

namespace SchoolMs.Cli.Portals;

/// <summary>The student's portal — enrolling, sitting quizzes, and checking standing.</summary>
internal static class StudentPortal
{
    private static readonly string[] Options =
    [
        "My profile",
        "Enrol in a course",
        "Take or retake a quiz",
        "My results",
        "Graduation status",
    ];

    public static void Run(
        Term term,
        SchoolServices services,
        SchoolCode school,
        StudentId student)
    {
        term.Say($"\nWelcome back, {services.Store.GetSchool(school).GetStudent(student).Contact.Name}.\n");

        while (true)
        {
            var held = Enrolled(services, school, student).Count;
            term.Say($"\n[{student} @ {school}] {held} of {Student.MaxEnrolments} course(s)\n");

            switch (Shared.Menu(term, "Student", Options))
            {
                case 0: return;
                case 1: Profile(term, services, school, student); break;
                case 2: Enrol(term, services, school, student); break;
                case 3: SitQuiz(term, services, school, student); break;
                case 4: Results(term, services, school, student); break;
                case 5: Status(term, services, school, student); break;
                default: throw new InvalidOperationException("Menu bounds the choice");
            }
        }
    }

    private static IReadOnlyList<Option<CourseCode>> Enrolled(
        SchoolServices services,
        SchoolCode school,
        StudentId student)
    {
        var found = services.Store.GetSchool(school);
        return found.GetStudent(student).Enrolments
            .Select(code => new Option<CourseCode>(
                $"{code,-9} {found.GetCourse(code).Title}", code))
            .ToList();
    }

    private static void Profile(
        Term term,
        SchoolServices services,
        SchoolCode school,
        StudentId id)
    {
        var found = services.Store.GetSchool(school);
        var me = found.GetStudent(id);

        term.Say(Render.Rule("My profile"));
        term.Say($"  id       {id}\n");
        term.Say($"  name     {me.Contact.Name}\n");
        term.Say($"  email    {me.Contact.Email}\n");
        term.Say($"  phone    {me.Contact.Phone}\n");
        term.Say($"  school   {found.Name} ({school})\n");

        term.Say($"\n  Enrolled in {me.Enrolments.Count} of {Student.MaxEnrolments}:\n");
        foreach (var code in me.Enrolments)
        {
            var course = found.GetCourse(code);
            var teacher = course.Teacher?.ToString() ?? "no teacher yet";
            term.Say($"    {course.Code,-9} {course.Title,-28} {teacher}\n");
        }
    }

    private static void Enrol(
        Term term,
        SchoolServices services,
        SchoolCode school,
        StudentId id)
    {
        if (!term.TryPick(
            "Enrol in which course?",
            Shared.OpenCourseChoices(services.Store.GetSchool(school)),
            out var course))
        {
            return;
        }

        if (term.ReportDone(() => services.Enrollment.Enroll(school, id, course)))
        {
            term.Say($"  + enrolled in {course}\n");
        }
    }

    private static void SitQuiz(
        Term term,
        SchoolServices services,
        SchoolCode school,
        StudentId id)
    {
        if (!term.TryPick("Sit which quiz?", Enrolled(services, school, id), out var course))
        {
            return;
        }

        if (!term.ReportDone(() => services.Quiz.Eligibility(school, id, course)))
        {
            return;
        }

        var attempt = services.Quiz.NextAttemptNumber(school, id, course);
        if (attempt > 1)
        {
            var previous = services.Store.GetSchool(school).LiveScore(id, course);
            term.Say($"\n  This is attempt {attempt}. ");
            term.Say(previous is null
                ? "\n"
                : $"Your current score is {previous}; a retake replaces it.\n");

            if (!term.AskConfirm("continue? (y/n)"))
            {
                return;
            }
        }

        var answers = AskPaper(term, services, school, id, course, attempt);
        if (!term.TryReport(
            () => services.Quiz.Submit(school, id, course, answers), out var outcome))
        {
            return;
        }

        term.Say(Render.Rule("Finished"));
        term.Say(
            $"  Score {outcome.Score}/100   Grade {outcome.Letter} ({outcome.Label})   "
            + $"Pass mark {outcome.PassMark} -> {(outcome.Passed ? "PASSED" : "FAILED")}\n");

        if (outcome.PreviousScore is { } previousScore)
        {
            term.Say($"  Previous attempt: {previousScore}. This attempt now stands.\n");
            if (outcome.BestScore > outcome.Score)
            {
                term.Say(
                    $"  (your best was {outcome.BestScore} — the latest sitting is what counts)\n");
            }
        }

        if (outcome.GraduationRevoked)
        {
            term.Say(
                $"  ! this score is below the pass mark, so your graduation in {course} was revoked\n");
        }
        else if (outcome.Passed)
        {
            term.Say("  Awaiting graduation clearance from your teacher.\n");
        }

        // Keyed off this course's own scale, so it follows the teacher's pass mark.
        term.Say(Render.RetakeAdvice(
            outcome, Grades.TopLetter(services.Grading.Template(school, course))));
    }

    /// <summary>Puts the paper in front of the student and collects one answer per question.</summary>
    private static IReadOnlyList<Answer> AskPaper(
        Term term,
        SchoolServices services,
        SchoolCode school,
        StudentId student,
        CourseCode course,
        int attempt)
    {
        var questions = services.Quiz.Paper(school, student, course);
        var total = questions.Count;
        var answers = new List<Answer>();
        var right = 0;

        for (var i = 0; i < total; i++)
        {
            var question = questions[i];
            term.Say(
                $"\n{course} — Question {i + 1} of {total}   "
                + $"[{question.Kind.Label}]   attempt {attempt}\n");
            term.Say($"{question.Prompt}\n");

            Answer answer;
            switch (question.Kind)
            {
                case QuestionKind.MultipleChoice mcq:
                    for (var n = 0; n < mcq.Options.Count; n++)
                    {
                        term.Say($"  {n + 1}) {mcq.Options[n]}\n");
                    }

                    answer = new Answer.Choice(term.AskInt("answer", 1, mcq.Options.Count) - 1);
                    break;

                case QuestionKind.TrueFalse:
                    answer = new Answer.Bool(term.AskConfirm("true? (y/n)"));
                    break;

                case QuestionKind.FillInGap:
                    answer = new Answer.Text(term.AskText("answer", Validate.AnswerText));
                    break;

                default:
                    throw new UnreachableException($"unhandled question kind: {question.Kind}");
            }

            term.Say($"{Render.Verdict(question, answer)}\n");
            if (question.IsCorrect(answer))
            {
                right++;
            }

            answers.Add(answer);
        }

        term.Say($"\n  {right} of {total} correct. Marking...\n");
        return answers;
    }

    private static void Results(
        Term term,
        SchoolServices services,
        SchoolCode school,
        StudentId id)
    {
        term.Say(Render.Rule("My results"));
        var report = services.Reporting.StudentReport(school, id);
        if (report.Results.Count == 0)
        {
            term.Say("  (you are not enrolled in anything yet)\n");
            return;
        }

        foreach (var result in report.Results)
        {
            term.Say($"{Render.ResultLine(result)}\n");
            var log = services.Store.GetSchool(school).Attempts(id, result.Course);
            foreach (var attempt in log?.All ?? [])
            {
                term.Say($"        attempt {attempt.Number} — {attempt.Score}\n");
            }
        }
    }

    private static void Status(
        Term term,
        SchoolServices services,
        SchoolCode school,
        StudentId id)
    {
        term.Say(Render.Rule("Graduation status"));
        term.Say(Render.StudentReport(services.Reporting.StudentReport(school, id)));
    }
}
