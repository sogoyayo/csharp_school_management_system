using SchoolMs.Domain;

namespace SchoolMs;

/// <summary>Why a grading scale was rejected.</summary>
/// <remarks>
/// Separate from <see cref="AppException"/> on purpose: a bad scale is caught
/// by the grading service and re-thrown as <see cref="InvalidTemplateException"/>,
/// so the layer that built it decides how to present it.
/// </remarks>
public abstract class TemplateException(string message) : Exception(message);

public sealed class TooFewBandsException(int count)
    : TemplateException($"a grading template needs at least 2 bands, got {count}")
{
    public int Count { get; } = count;
}

public sealed class InvertedBandException(char letter, int min, int max)
    : TemplateException($"band {letter} has min {min} above max {max}")
{
    public char Letter { get; } = letter;

    public int Min { get; } = min;

    public int Max { get; } = max;
}

public sealed class DuplicateLetterException(char letter)
    : TemplateException($"grade letter {letter} is used more than once")
{
    public char Letter { get; } = letter;
}

public sealed class GapException(int after, int before)
    : TemplateException($"gap in the scale: nothing covers {after + 1}..{before - 1}")
{
    public int After { get; } = after;

    public int Before { get; } = before;
}

public sealed class OverlapException(char upper, char lower, int at)
    : TemplateException($"bands {upper} and {lower} both cover score {at}")
{
    public char Upper { get; } = upper;

    public char Lower { get; } = lower;

    public int At { get; } = at;
}

public sealed class MissingFloorException(int lowest)
    : TemplateException($"scale must reach 0, but the lowest band starts at {lowest}")
{
    public int Lowest { get; } = lowest;
}

public sealed class MissingCeilingException(int highest)
    : TemplateException($"scale must end at exactly 100, but the highest band ends at {highest}")
{
    public int Highest { get; } = highest;
}

public sealed class PassMarkOutOfRangeException(int passMark)
    : TemplateException($"pass mark {passMark} is outside 0..100")
{
    public int PassMark { get; } = passMark;
}

public sealed class PassMarkOffBoundaryException(int passMark, char band)
    : TemplateException(
        $"pass mark {passMark} falls inside band {band} instead of on its lower edge")
{
    public int PassMark { get; } = passMark;

    public char Band { get; } = band;
}

/// <summary>
/// Base of everything the application refuses to do.
/// </summary>
/// <remarks>
/// Rust returns <c>Result&lt;T, AppError&gt;</c>; the C# equivalent is to
/// throw, so every service throws one of these and the CLI catches the base
/// type in one place. Each subclass carries the data needed to explain itself
/// — a refusal that reads "score 40 is below the pass mark of 50" is worth ten
/// that read "not allowed".
/// </remarks>
public class AppException(string message) : Exception(message);

/// <summary>Input reached the end (Ctrl-D, or piped input ran dry).</summary>
public sealed class InputClosedException() : AppException("input stream closed");

/// <summary>
/// A prompt loop hit its retry ceiling. Structural guard: unreachable in
/// practice, and exists so a logic bug surfaces as an error rather than a hung
/// terminal.
/// </summary>
public sealed class TooManyRetriesException(string label, int limit)
    : AppException($"gave up reading \"{label}\" after {limit} attempts")
{
    public string Label { get; } = label;

    public int Limit { get; } = limit;
}

public sealed class SchoolNotFoundException(SchoolCode code)
    : AppException($"no school with code {code}")
{
    public SchoolCode Code { get; } = code;
}

public sealed class ManagerNotFoundException(ManagerId id)
    : AppException($"no manager with ID {id}")
{
    public ManagerId Id { get; } = id;
}

public sealed class TeacherNotFoundException(TeacherId id)
    : AppException($"no teacher with ID {id}")
{
    public TeacherId Id { get; } = id;
}

public sealed class StudentNotFoundException(StudentId id)
    : AppException($"no student with ID {id}")
{
    public StudentId Id { get; } = id;
}

public sealed class CourseNotFoundException(CourseCode code)
    : AppException($"no course with code {code}")
{
    public CourseCode Code { get; } = code;
}

/// <summary>An ID that exists, but belongs to a different school.</summary>
public sealed class WrongSchoolException(string id, SchoolCode belongsTo, SchoolCode usedAt)
    : AppException($"{id} belongs to school {belongsTo} and cannot be used at {usedAt}")
{
    public string Id { get; } = id;

    public SchoolCode BelongsTo { get; } = belongsTo;

    public SchoolCode UsedAt { get; } = usedAt;
}

public sealed class WrongSchoolCodeException() : AppException("that school code is not recognised");

public sealed class CourseAlreadyAssignedException(CourseCode course, TeacherId teacher)
    : AppException($"{course} is already assigned to {teacher} — unassign them first")
{
    public CourseCode Course { get; } = course;

    public TeacherId Teacher { get; } = teacher;
}

public sealed class CourseNotAssignedException(CourseCode course)
    : AppException($"{course} has no teacher assigned")
{
    public CourseCode Course { get; } = course;
}

public sealed class NotYourCourseException(TeacherId teacher, CourseCode course)
    : AppException($"{teacher} is not the assigned teacher for {course}")
{
    public TeacherId Teacher { get; } = teacher;

    public CourseCode Course { get; } = course;
}

public sealed class EnrollmentLimitException(int max)
    : AppException($"a student may not hold more than {max} courses")
{
    public int Max { get; } = max;
}

public sealed class AlreadyEnrolledException(CourseCode course)
    : AppException($"already enrolled in {course}")
{
    public CourseCode Course { get; } = course;
}

public sealed class NotEnrolledException(StudentId student, CourseCode course)
    : AppException($"{student} is not enrolled in {course}")
{
    public StudentId Student { get; } = student;

    public CourseCode Course { get; } = course;
}

public sealed class CourseNotOpenException(CourseCode course, int has, int needs)
    : AppException($"{course} is still a draft — it has {has} of {needs} questions")
{
    public CourseCode Course { get; } = course;

    public int Has { get; } = has;

    public int Needs { get; } = needs;
}

public sealed class NoAttemptException(StudentId student, CourseCode course)
    : AppException($"{student} has not sat the {course} quiz yet")
{
    public StudentId Student { get; } = student;

    public CourseCode Course { get; } = course;
}

public sealed class BelowPassMarkException(int score, int required)
    : AppException($"score {score} is below the pass mark of {required} — cannot graduate")
{
    public int Score { get; } = score;

    public int Required { get; } = required;
}

public sealed class NotGraduatedException(StudentId student, CourseCode course)
    : AppException($"{student} is not marked as graduated in {course}")
{
    public StudentId Student { get; } = student;

    public CourseCode Course { get; } = course;
}

public sealed class AlreadyGraduatedException(StudentId student, CourseCode course)
    : AppException($"{student} is already marked as graduated in {course}")
{
    public StudentId Student { get; } = student;

    public CourseCode Course { get; } = course;
}

public sealed class InvalidTemplateException(TemplateException reason)
    : AppException($"invalid grading template: {reason.Message}")
{
    public TemplateException Reason { get; } = reason;
}

public sealed class DuplicateCourseException(CourseCode code)
    : AppException($"this school already has a course {code}")
{
    public CourseCode Code { get; } = code;
}

public sealed class ValidationException(string message) : AppException(message);
