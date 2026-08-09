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
}
