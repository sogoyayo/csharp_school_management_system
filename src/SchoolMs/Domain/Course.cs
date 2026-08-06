namespace SchoolMs.Domain;

public enum CourseState
{
    Draft,
    Open,
}

/// <summary>
/// The unit everything else hangs off: a teacher is assigned to one, a student
/// enrols in one, a quiz belongs to one, and a grading scale lives on one.
/// </summary>
/// <remarks>
/// A nullable <see cref="Teacher"/> is the whole of the exclusivity rule — a
/// single field cannot hold two teachers, so the invariant is carried by the
/// shape of the data rather than by a check somebody might forget.
/// </remarks>
public sealed class Course(CourseCode code, string title, IReadOnlyList<Question> questions)
{
    /// <summary>A full question set. Courses below this are drafts.</summary>
    public const int QuestionsPerCourse = 10;

    /// <summary>Score granularity, and the step used when warning about unreachable bands.</summary>
    public const int PointsPerQuestion = 100 / QuestionsPerCourse;

    public CourseCode Code { get; } = code;

    public string Title { get; set; } = title;

    public IReadOnlyList<Question> Questions { get; set; } = questions;

    public TeacherId? Teacher { get; set; }

    public GradingTemplate Grading { get; set; } = Grades.DefaultScale();

    /// <summary>
    /// Derived from the question count rather than stored, so it cannot
    /// disagree with the questions actually present.
    /// </summary>
    public CourseState State =>
        Questions.Count >= QuestionsPerCourse ? CourseState.Open : CourseState.Draft;

    public bool IsOpen => State == CourseState.Open;

    /// <summary>
    /// Marks a full set of answers, as a percentage.
    /// </summary>
    /// <remarks>
    /// Expressed as a percentage rather than <c>correct * 10</c> so that a
    /// course with a different question count still yields a score the bands
    /// can interpret. Unanswered questions count as wrong; surplus answers are
    /// ignored.
    /// </remarks>
    public int Score(IReadOnlyList<Answer> answers)
    {
        var total = Questions.Count;
        if (total == 0)
        {
            return 0;
        }

        var correct = 0;
        var checkedCount = Math.Min(total, answers.Count);
        for (var i = 0; i < checkedCount; i++)
        {
            if (Questions[i].IsCorrect(answers[i]))
            {
                correct++;
            }
        }

        return correct * 100 / total;
    }
}
