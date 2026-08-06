namespace SchoolMs.Domain;

/// <summary>
/// Name, email and phone — shared rather than repeated three times, so a
/// change to what "contact details" means happens once.
/// </summary>
public sealed record Contact(string Name, string Email, string Phone);

/// <summary>The sole owner of a school. Created with it and not transferable.</summary>
public sealed record Manager(ManagerId Id, Contact Contact);

public sealed record Teacher(TeacherId Id, Contact Contact);

public sealed class Student(StudentId id, Contact contact)
{
    /// <summary>How many courses one student may hold at a time.</summary>
    public const int MaxEnrolments = 2;

    private readonly List<CourseCode> enrolments = [];

    public StudentId Id { get; } = id;

    public Contact Contact { get; } = contact;

    public IReadOnlyList<CourseCode> Enrolments => enrolments;

    public bool HasRoom => enrolments.Count < MaxEnrolments;

    public bool IsEnrolledIn(CourseCode code) => enrolments.Contains(code);

    /// <summary>
    /// Adds a course. Returns <c>false</c> if the student is full or already
    /// holds it — the caller turns that into the right error, since only it
    /// knows which of the two happened.
    /// </summary>
    public bool AddEnrolment(CourseCode code)
    {
        if (!HasRoom || IsEnrolledIn(code))
        {
            return false;
        }

        enrolments.Add(code);
        return true;
    }

    public bool RemoveEnrolment(CourseCode code) => enrolments.Remove(code);
}
