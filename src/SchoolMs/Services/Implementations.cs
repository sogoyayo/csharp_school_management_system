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

internal sealed class DefaultSchoolService(ISchoolStore store) : ISchoolService
{
    public CreatedSchool Create(NewSchool request)
    {
        Guard.Check(Validate.SchoolName(request.Name.Trim()));
        Guard.Check(Validate.Address(request.Address.Trim()));
        Guard.Contact(request.Owner);

        var manager = new Manager(store.NextManagerId(), request.Owner);
        var code = store.FreshSchoolCode();
        var courses = Seed.Catalogue();

        store.InsertSchool(
            new School(code, request.Name.Trim(), request.Address.Trim(), manager, courses));

        return new CreatedSchool(code, manager.Id, courses.Count);
    }

    public CourseState CreateCourse(
        SchoolCode school,
        CourseCode code,
        string title,
        IReadOnlyList<Question> questions)
    {
        Guard.Check(Validate.CourseTitle(title.Trim()));

        var found = store.GetSchool(school);
        if (found.HasCourse(code))
        {
            throw new DuplicateCourseException(code);
        }

        var course = new Course(code, title.Trim(), questions);
        found.AddCourse(course);
        return course.State;
    }
}

internal sealed class DefaultRegistrationService(ISchoolStore store) : IRegistrationService
{
    public SchoolCode VerifySchoolCode(SchoolCode code)
    {
        try
        {
            return store.GetSchool(code).Code;
        }
        catch (SchoolNotFoundException)
        {
            throw new WrongSchoolCodeException();
        }
    }

    public TeacherId AddTeacher(SchoolCode school, Contact contact)
    {
        Guard.Contact(contact);
        store.GetSchool(school); // fail before allocating an ID

        var id = store.NextTeacherId();
        store.AddTeacher(school, new Teacher(id, contact));
        return id;
    }

    public StudentId AddStudent(SchoolCode school, Contact contact)
    {
        Guard.Contact(contact);
        store.GetSchool(school);

        var id = store.NextStudentId();
        store.AddStudent(school, new Student(id, contact));
        return id;
    }
}

internal sealed class DefaultAssignmentService(ISchoolStore store) : IAssignmentService
{
    public void Assign(SchoolCode school, TeacherId teacher, CourseCode course)
    {
        store.AssertTeacherAt(teacher, school);

        var found = store.GetSchool(school);
        found.GetTeacher(teacher);

        if (found.GetCourse(course).Teacher is { } existing)
        {
            throw new CourseAlreadyAssignedException(course, existing);
        }

        store.Link(school, teacher, course);
    }

    public TeacherId Unassign(SchoolCode school, CourseCode course)
    {
        store.GetSchool(school).GetCourse(course);

        return store.Unlink(school, course) ?? throw new CourseNotAssignedException(course);
    }
}

internal sealed class DefaultEnrollmentService(ISchoolStore store) : IEnrollmentService
{
    public void Enroll(SchoolCode school, StudentId student, CourseCode course)
    {
        store.AssertStudentAt(student, school);

        var found = store.GetSchool(school);
        var subject = found.GetCourse(course);
        if (!subject.IsOpen)
        {
            throw new CourseNotOpenException(
                course, subject.Questions.Count, Course.QuestionsPerCourse);
        }

        var learner = found.GetStudent(student);
        if (learner.IsEnrolledIn(course))
        {
            throw new AlreadyEnrolledException(course);
        }

        if (!learner.HasRoom)
        {
            throw new EnrollmentLimitException(Student.MaxEnrolments);
        }

        learner.AddEnrolment(course);
    }

    public void Drop(SchoolCode school, StudentId student, CourseCode course)
    {
        store.AssertStudentAt(student, school);

        var found = store.GetSchool(school);
        var learner = found.GetStudent(student);

        if (!learner.RemoveEnrolment(course))
        {
            throw new NotEnrolledException(student, course);
        }

        found.ForgetRecord(student, course);
    }
}
