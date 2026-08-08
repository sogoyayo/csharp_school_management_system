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

internal sealed class DefaultQuizService(ISchoolStore store) : IQuizService
{
    public void Eligibility(SchoolCode school, StudentId student, CourseCode course)
    {
        store.AssertStudentAt(student, school);

        var found = store.GetSchool(school);
        var subject = found.GetCourse(course);
        if (!subject.IsOpen)
        {
            throw new CourseNotOpenException(
                course, subject.Questions.Count, Course.QuestionsPerCourse);
        }

        if (!found.GetStudent(student).IsEnrolledIn(course))
        {
            throw new NotEnrolledException(student, course);
        }
    }

    public IReadOnlyList<Question> Paper(SchoolCode school, StudentId student, CourseCode course)
    {
        Eligibility(school, student, course);
        return store.GetSchool(school).GetCourse(course).Questions;
    }

    public int NextAttemptNumber(SchoolCode school, StudentId student, CourseCode course)
    {
        try
        {
            return (store.GetSchool(school).Attempts(student, course)?.Count ?? 0) + 1;
        }
        catch (AppException)
        {
            // Nothing has been sat at a school that does not exist.
            return 1;
        }
    }

    public QuizOutcome Submit(
        SchoolCode school,
        StudentId student,
        CourseCode course,
        IReadOnlyList<Answer> answers)
    {
        Eligibility(school, student, course);

        var found = store.GetSchool(school);
        var subject = found.GetCourse(course);

        var score = subject.Score(answers);
        var previousScore = found.LiveScore(student, course);
        var heldGraduation = found.IsGraduated(student, course);

        var attempt = found.AttemptsMut(student, course).Push(answers, score);

        var template = subject.Grading;
        var band = Grades.GradeFor(template, score);
        var didPass = Grades.Passed(template, score);
        var best = found.Attempts(student, course)?.BestScore ?? score;

        // A retake that drops below the bar takes the clearance with it.
        var graduationRevoked = heldGraduation && !didPass;
        if (graduationRevoked)
        {
            found.ClearGraduated(student, course);
        }

        return new QuizOutcome(
            attempt.Number,
            score,
            band.Letter,
            band.Label,
            template.PassMark,
            didPass,
            previousScore,
            best,
            graduationRevoked);
    }
}

internal sealed class DefaultGradingService(ISchoolStore store) : IGradingService
{
    public TemplateOutcome UpdateTemplate(
        SchoolCode school,
        TeacherId teacher,
        CourseCode course,
        IReadOnlyList<Band> bands,
        int passMark)
    {
        Guard.CourseOwner(store, school, teacher, course);

        // Build and validate before touching anything, so a rejected scale
        // leaves the course exactly as it was.
        GradingTemplate built;
        try
        {
            built = Grades.Build(bands, passMark);
        }
        catch (TemplateException reason)
        {
            throw new InvalidTemplateException(reason);
        }

        var unreachable = Grades.UnreachableBands(built, Course.PointsPerQuestion);

        var found = store.GetSchool(school);
        found.GetCourse(course).Grading = built;

        // Anyone already cleared who no longer meets the bar loses it.
        var revoked = found.GraduatesOf(course)
            .Where(student => (found.LiveScore(student, course) ?? -1) < built.PassMark)
            .ToList();

        foreach (var student in revoked)
        {
            found.ClearGraduated(student, course);
        }

        return new TemplateOutcome(built.PassMark, revoked, unreachable);
    }

    public GradingTemplate Template(SchoolCode school, CourseCode course) =>
        store.GetSchool(school).GetCourse(course).Grading;
}

internal sealed class DefaultMarkingService(ISchoolStore store) : IMarkingService
{
    public int MarkGraduated(
        SchoolCode school,
        TeacherId teacher,
        StudentId student,
        CourseCode course)
    {
        Guard.CourseOwner(store, school, teacher, course);
        var score = Examinable(school, student, course);

        var found = store.GetSchool(school);
        if (found.IsGraduated(student, course))
        {
            throw new AlreadyGraduatedException(student, course);
        }

        var required = found.GetCourse(course).Grading.PassMark;
        if (score < required)
        {
            throw new BelowPassMarkException(score, required);
        }

        found.SetGraduated(student, course);
        return score;
    }

    public void RevokeGraduation(
        SchoolCode school,
        TeacherId teacher,
        StudentId student,
        CourseCode course)
    {
        Guard.CourseOwner(store, school, teacher, course);
        store.AssertStudentAt(student, school);

        var found = store.GetSchool(school);
        found.GetStudent(student);

        if (!found.ClearGraduated(student, course))
        {
            throw new NotGraduatedException(student, course);
        }
    }

    /// <summary>Checks the student side of marking: at this school, enrolled, and sat.</summary>
    private int Examinable(SchoolCode school, StudentId student, CourseCode course)
    {
        store.AssertStudentAt(student, school);

        var found = store.GetSchool(school);
        if (!found.GetStudent(student).IsEnrolledIn(course))
        {
            throw new NotEnrolledException(student, course);
        }

        return found.LiveScore(student, course) ?? throw new NoAttemptException(student, course);
    }
}

internal sealed class DefaultReportingService(ISchoolStore store) : IReportingService
{
    public CourseResult CourseResult(SchoolCode school, StudentId student, CourseCode course)
    {
        var found = store.GetSchool(school);
        var subject = found.GetCourse(course);
        var log = found.Attempts(student, course);

        var score = log?.LiveScore;
        var band = score is null ? null : Grades.GradeFor(subject.Grading, score.Value);

        return new CourseResult(
            course,
            subject.Title,
            subject.Teacher,
            log?.Count ?? 0,
            score,
            log?.BestScore,
            band?.Letter,
            band?.Label,
            subject.Grading.PassMark,
            score is not null && Grades.Passed(subject.Grading, score.Value),
            found.IsGraduated(student, course));
    }

    public StudentReport StudentReport(SchoolCode school, StudentId student)
    {
        store.AssertStudentAt(student, school);
        var found = store.GetSchool(school);
        var learner = found.GetStudent(student);

        var results = learner.Enrolments
            .Select(code => CourseResult(school, student, code))
            .ToList();

        var outstanding = new List<string>();
        if (results.Count == 0)
        {
            outstanding.Add("not enrolled in any course");
        }

        foreach (var result in results)
        {
            if (result.Graduated)
            {
                continue;
            }

            if (result.Score is not { } score)
            {
                outstanding.Add($"{result.Course} — quiz not sat yet");
            }
            else if (score < result.PassMark)
            {
                outstanding.Add(
                    $"{result.Course} — scored {score}, below the pass mark of {result.PassMark}");
            }
            else
            {
                outstanding.Add(
                    $"{result.Course} — passed with {score}, awaiting the teacher's clearance");
            }
        }

        return new StudentReport(
            student,
            learner.Contact.Name,
            results,
            results.Count > 0 && outstanding.Count == 0,
            outstanding);
    }

    public IReadOnlyList<StudentReport> SchoolRoll(SchoolCode school) => store.GetSchool(school)
        .StudentsSorted
        .Select(s => StudentReport(school, s.Id))
        .ToList();

    public IReadOnlyList<RosterRow> CourseResults(SchoolCode school, CourseCode course)
    {
        var found = store.GetSchool(school);
        found.GetCourse(course);

        return found.Roster(course)
            .Select(s => new RosterRow(s.Id, s.Contact.Name, CourseResult(school, s.Id, course)))
            .ToList();
    }
}
