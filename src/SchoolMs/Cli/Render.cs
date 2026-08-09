using System.Text;
using SchoolMs.Domain;
using SchoolMs.Services;

namespace SchoolMs.Cli;

/// <summary>
/// Turning domain values into text.
/// </summary>
/// <remarks>
/// Every method here returns a string and does no I/O, so the layout can be
/// checked in one place instead of being scattered through the portals.
/// </remarks>
public static class Render
{
    public const string Banner = """
        +--------------------------------------------+
        |      C# SCHOOL MANAGEMENT SYSTEM           |
        +--------------------------------------------+

        """;

    public const string Tick = "✅";
    public const string Cross = "❌";

    public static string Rule(string title) =>
        $"\n-- {title} {new string('-', Math.Max(0, 44 - title.Length))}\n";

    public static string CourseLine(Course course)
    {
        var teacher = course.Teacher?.ToString() ?? "unassigned";
        var state = course.IsOpen
            ? $"{course.Questions.Count} questions"
            : $"draft, {course.Questions.Count}/{Course.QuestionsPerCourse} questions";

        return $"{course.Code,-9} {course.Title,-28} {state,-20} {teacher}";
    }

    /// <summary>
    /// Immediate feedback for one answered question.
    /// </summary>
    /// <remarks>
    /// Correctness comes from <see cref="Question.IsCorrect"/> — the very same
    /// method the marker uses when the paper is submitted. There is no second
    /// opinion to drift out of step with the mark the student is eventually
    /// given.
    ///
    /// The right answer is deliberately <em>not</em> shown. Retakes are
    /// unlimited, so revealing it mid-paper would turn a second attempt into
    /// transcription rather than learning. Staff see the full key through
    /// <see cref="CorrectAnswer"/>.
    /// </remarks>
    public static string Verdict(Question question, Answer answer) =>
        question.IsCorrect(answer) ? $"  {Tick} Correct answer." : $"  {Cross} Incorrect answer.";

    /// <summary>
    /// The right answer, shaped for whichever kind of question it belongs to.
    /// For staff eyes only: the manager's course inspection, and nothing a
    /// student can reach.
    /// </summary>
    public static string CorrectAnswer(Question question) => question.Kind switch
    {
        // Numbered, so it matches what the student was looking at.
        QuestionKind.MultipleChoice mcq =>
            mcq.Correct >= 0 && mcq.Correct < mcq.Options.Count
                ? $"{mcq.Correct + 1}) {mcq.Options[mcq.Correct]}"
                : "(none)",
        QuestionKind.TrueFalse trueFalse => trueFalse.Correct ? "true" : "false",
        QuestionKind.FillInGap gap when gap.Accepted.Count == 0 => "(none)",
        QuestionKind.FillInGap gap when gap.Accepted.Count == 1 => gap.Accepted[0],
        QuestionKind.FillInGap gap =>
            $"{gap.Accepted[0]}   (also accepted: {string.Join(", ", gap.Accepted.Skip(1))})",
        _ => throw new System.Diagnostics.UnreachableException($"unhandled kind: {question.Kind}"),
    };

    /// <summary>
    /// Closing advice after a paper is marked.
    /// </summary>
    /// <remarks>
    /// Three tiers, keyed off the course's <em>own</em> scale rather than any
    /// hardcoded number, so a teacher who moves the pass mark moves this
    /// message with it.
    ///
    /// Every tier that mentions retaking also states that the latest attempt
    /// replaces the last. For somebody who just scored well that is a warning,
    /// not a footnote — a worse retake really does become their standing
    /// score.
    /// </remarks>
    public static string RetakeAdvice(QuizOutcome outcome, char? topLetter)
    {
        if (!outcome.Passed)
        {
            return $"\n  You scored {outcome.Score}, below the pass mark of {outcome.PassMark}.\n"
                + "  Don't stop here — you can retake this quiz as many times as you need,\n"
                + "  and a better attempt replaces this one. Have another go.\n";
        }

        if (topLetter is not null && topLetter == outcome.Letter)
        {
            return $"\n  Outstanding — {outcome.Score} is the highest grade on this course "
                + $"({outcome.Letter}, {outcome.Label}).\n"
                + "  You can retake it, but there is nothing left to gain, and the latest\n"
                + "  attempt always replaces the last.\n";
        }

        return $"\n  You passed with {outcome.Score} ({outcome.Letter}, {outcome.Label}), "
            + $"above the pass mark of {outcome.PassMark}.\n"
            + "  Think you can do better? You are welcome to retake it.\n"
            + "  Just note the latest attempt always replaces the last — even a lower one.\n";
    }

    public static string SchoolProfile(School school) =>
        $"  code      {school.Code}\n"
        + $"  name      {school.Name}\n"
        + $"  address   {school.Address}\n"
        + $"  manager   {school.Manager.Contact.Name} ({school.Manager.Id})\n"
        + $"  courses   {school.CourseCount}   teachers {school.TeacherCount}   "
        + $"students {school.StudentCount}\n";

    public static string GradingTable(GradingTemplate template)
    {
        var rows = new StringBuilder();
        foreach (var band in template.Bands)
        {
            rows.Append(
                CultureInfo.InvariantCulture,
                $"  {band.Letter}  {band.Min,3}-{band.Max,-3}  {band.Label}\n");
        }

        return $"{rows}  pass mark: {template.PassMark}\n";
    }

    public static string ResultLine(CourseResult result)
    {
        var score = result.Score is { } value && result.Letter is { } letter
            ? $"{value,3} ({letter})"
            : "  - (-)";

        var standing = result switch
        {
            { Graduated: true } => "GRADUATED",
            { Score: null } => "not sat",
            { Passed: true } => "passed, awaiting clearance",
            _ => "failed",
        };

        return $"  {result.Course,-9} {score,-10} "
            + $"attempts {result.Attempts,-3} "
            + $"pass {result.PassMark,-4} {standing}";
    }

    public static string StudentReport(StudentReport report)
    {
        var text = new StringBuilder($"\n  {report.Name} ({report.Student})\n");
        foreach (var result in report.Results)
        {
            text.Append(ResultLine(result)).Append('\n');
        }

        if (report.Graduated)
        {
            text.Append("\n  ** GRADUATED from this school **\n");
        }
        else
        {
            text.Append("\n  Not yet graduated:\n");
            foreach (var reason in report.Outstanding)
            {
                text.Append(CultureInfo.InvariantCulture, $"    - {reason}\n");
            }
        }

        return text.ToString();
    }
}
