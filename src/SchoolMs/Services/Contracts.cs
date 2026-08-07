using SchoolMs.Domain;

namespace SchoolMs.Services;

public sealed record NewSchool(string Name, string Address, Contact Owner);

public sealed record CreatedSchool(SchoolCode Code, ManagerId Manager, int SeededCourses);

/// <param name="PreviousScore">The score this sitting replaced, if any.</param>
/// <param name="BestScore">The highest this student has ever scored on the course.</param>
/// <param name="GraduationRevoked">
/// Set when this sitting cost the student a graduation they already held.
/// </param>
public sealed record QuizOutcome(
    int AttemptNumber,
    int Score,
    char Letter,
    string Label,
    int PassMark,
    bool Passed,
    int? PreviousScore,
    int BestScore,
    bool GraduationRevoked);

/// <param name="Revoked">Students whose graduation this edit took away.</param>
/// <param name="Unreachable">
/// Advisory: bands no score can land in at this question count.
/// </param>
public sealed record TemplateOutcome(
    int PassMark,
    IReadOnlyList<StudentId> Revoked,
    IReadOnlyList<char> Unreachable);

/// <param name="Score">The live score — the latest sitting, not the best.</param>
public sealed record CourseResult(
    CourseCode Course,
    string Title,
    TeacherId? Teacher,
    int Attempts,
    int? Score,
    int? Best,
    char? Letter,
    string? Label,
    int PassMark,
    bool Passed,
    bool Graduated);

/// <param name="Outstanding">
/// One line per reason they have not graduated. Empty once they have.
/// </param>
public sealed record StudentReport(
    StudentId Student,
    string Name,
    IReadOnlyList<CourseResult> Results,
    bool Graduated,
    IReadOnlyList<string> Outstanding);

public sealed record RosterRow(StudentId Student, string Name, CourseResult Result);

/// <summary>
/// Creating a school, and with it its one manager.
/// </summary>
/// <remarks>
/// The manager is built as part of the school and there is no method here to
/// replace them, so "exactly one manager per school, non-transferable" is a
/// rule with no way to be broken rather than one that gets checked.
/// </remarks>
public interface ISchoolService
{
    CreatedSchool Create(NewSchool request);

    /// <summary>
    /// Adds a course the manager authored. It arrives as a draft unless it
    /// already carries a full question set, and a draft can be neither
    /// enrolled in nor examined.
    /// </summary>
    CourseState CreateCourse(
        SchoolCode school,
        CourseCode code,
        string title,
        IReadOnlyList<Question> questions);
}

/// <summary>
/// Teachers and students joining a school.
/// </summary>
/// <remarks>
/// Both routes — the manager adding somebody, or somebody registering
/// themselves with the school's code — end in the same method.
/// </remarks>
public interface IRegistrationService
{
    /// <summary>The gate for self-registration: does this code name a real school?</summary>
    SchoolCode VerifySchoolCode(SchoolCode code);

    TeacherId AddTeacher(SchoolCode school, Contact contact);

    StudentId AddStudent(SchoolCode school, Contact contact);
}

/// <summary>
/// Putting a teacher in charge of a course.
/// </summary>
/// <remarks>
/// A course has at most one teacher; a teacher may hold any number. Handing a
/// course over takes two deliberate steps, so nobody loses one by accident.
/// </remarks>
public interface IAssignmentService
{
    void Assign(SchoolCode school, TeacherId teacher, CourseCode course);

    /// <summary>Frees a course, reporting who held it.</summary>
    TeacherId Unassign(SchoolCode school, CourseCode course);
}

/// <summary>Students taking courses: one or two, never three, and only open ones.</summary>
public interface IEnrollmentService
{
    void Enroll(SchoolCode school, StudentId student, CourseCode course);

    /// <summary>
    /// Drops a course and erases its record — a score and a graduation mark
    /// for a course you no longer hold would be inherited by a later
    /// re-enrolment nobody re-earned.
    /// </summary>
    void Drop(SchoolCode school, StudentId student, CourseCode course);
}

/// <summary>
/// Sitting a quiz.
/// </summary>
/// <remarks>
/// Retakes are unlimited and the latest sitting is the live result, even when
/// it is worse. A student already cleared for graduation who re-sits and drops
/// below the pass mark has that clearance revoked automatically — the
/// alternative would be a graduate whose live score does not qualify.
/// </remarks>
public interface IQuizService
{
    void Eligibility(SchoolCode school, StudentId student, CourseCode course);

    IReadOnlyList<Question> Paper(SchoolCode school, StudentId student, CourseCode course);

    int NextAttemptNumber(SchoolCode school, StudentId student, CourseCode course);

    QuizOutcome Submit(
        SchoolCode school,
        StudentId student,
        CourseCode course,
        IReadOnlyList<Answer> answers);
}

/// <summary>
/// Editing a course's grading scale — owned by the teacher assigned to it.
/// </summary>
/// <remarks>
/// Grades are derived, so a saved scale re-grades the whole course instantly.
/// And raising the pass mark can strand students already cleared to graduate:
/// rather than leave a graduate below the bar, the save revokes exactly those
/// clearances and reports whose.
/// </remarks>
public interface IGradingService
{
    TemplateOutcome UpdateTemplate(
        SchoolCode school,
        TeacherId teacher,
        CourseCode course,
        IReadOnlyList<Band> bands,
        int passMark);

    /// <summary>Open to anyone who can see the course; only its teacher may edit.</summary>
    GradingTemplate Template(SchoolCode school, CourseCode course);
}

/// <summary>
/// Clearing a student to graduate.
/// </summary>
/// <remarks>
/// Scoring is automatic; graduation is a judgement the teacher makes — and one
/// the program checks, refusing below the pass mark with both numbers named.
/// </remarks>
public interface IMarkingService
{
    int MarkGraduated(SchoolCode school, TeacherId teacher, StudentId student, CourseCode course);

    void RevokeGraduation(
        SchoolCode school,
        TeacherId teacher,
        StudentId student,
        CourseCode course);
}

/// <summary>
/// Results, and who graduated.
/// </summary>
/// <remarks>
/// Nothing here is stored — every figure is computed at the moment it is asked
/// for, so a report can never disagree with the data behind it.
/// </remarks>
public interface IReportingService
{
    CourseResult CourseResult(SchoolCode school, StudentId student, CourseCode course);

    StudentReport StudentReport(SchoolCode school, StudentId student);

    IReadOnlyList<StudentReport> SchoolRoll(SchoolCode school);

    IReadOnlyList<RosterRow> CourseResults(SchoolCode school, CourseCode course);
}
