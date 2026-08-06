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
}
