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
}
