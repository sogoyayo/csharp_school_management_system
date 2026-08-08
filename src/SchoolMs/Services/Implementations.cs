using SchoolMs.Domain;

namespace SchoolMs.Services;

/// <summary>Shared guards. Written once so every service refuses the same way.</summary>
internal static class Guard
{
    /// <summary>Lifts a field-validation message into an application error.</summary>
    public static void Check(string? message)
    {
        if (message is not null)
        {
            throw new ValidationException(message);
        }
    }

    public static void Contact(Contact contact)
    {
        Check(Validate.PersonName(contact.Name));
        Check(Validate.Email(contact.Email));
        Check(Validate.Phone(contact.Phone));
    }

    /// <summary>
    /// The permission check behind "a Rust teacher cannot touch Solidity".
    /// </summary>
    /// <remarks>
    /// Shared by the two things a teacher can do, so the rule is written once.
    /// Note the order: an outsider's ID is refused as <c>WrongSchool</c>
    /// before we ever ask whether they teach the course, so a cross-tenant
    /// probe learns nothing.
    /// </remarks>
    public static void CourseOwner(
        ISchoolStore store,
        SchoolCode school,
        TeacherId teacher,
        CourseCode course)
    {
        store.AssertTeacherAt(teacher, school);

        var found = store.GetSchool(school);
        found.GetTeacher(teacher);
        found.GetCourse(course);

        if (!found.Teaches(teacher, course))
        {
            throw new NotYourCourseException(teacher, course);
        }
    }
}
