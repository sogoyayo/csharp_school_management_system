using SchoolMs.Domain;

namespace SchoolMs;

/// <summary>One tenant.</summary>
public sealed class School
{
    private readonly Dictionary<CourseCode, Course> courses = [];
    private readonly Dictionary<TeacherId, Teacher> teachers = [];
    private readonly Dictionary<StudentId, Student> students = [];

    /// <summary>"Which courses does this teacher hold?" in O(1) rather than a scan.</summary>
    private readonly Dictionary<TeacherId, HashSet<CourseCode>> teacherCourses = [];
    private readonly Dictionary<StudentId, Dictionary<CourseCode, AttemptLog>> attempts = [];
    private readonly Dictionary<StudentId, HashSet<CourseCode>> graduations = [];

    public School(
        SchoolCode code,
        string name,
        string address,
        Manager manager,
        IReadOnlyList<Course> seeded)
    {
        Code = code;
        Name = name;
        Address = address;
        Manager = manager;
        foreach (var course in seeded)
        {
            courses[course.Code] = course;
        }
    }

    public SchoolCode Code { get; }

    public string Name { get; }

    public string Address { get; }

    /// <summary>Set at creation and never transferable — hence no setter.</summary>
    public Manager Manager { get; }

    /// <summary>Deterministic order, so every listing renders the same way.</summary>
    public IReadOnlyList<Course> CoursesSorted =>
        courses.Values.OrderBy(c => c.Code).ToList();

    public IReadOnlyList<Teacher> TeachersSorted =>
        teachers.Values.OrderBy(t => t.Id).ToList();

    public IReadOnlyList<Student> StudentsSorted =>
        students.Values.OrderBy(s => s.Id).ToList();

    public int CourseCount => courses.Count;

    public int TeacherCount => teachers.Count;

    public int StudentCount => students.Count;

    public Course GetCourse(CourseCode code) =>
        courses.TryGetValue(code, out var found) ? found : throw new CourseNotFoundException(code);

    public bool HasCourse(CourseCode code) => courses.ContainsKey(code);

    public Teacher GetTeacher(TeacherId id) =>
        teachers.TryGetValue(id, out var found) ? found : throw new TeacherNotFoundException(id);

    public Student GetStudent(StudentId id) =>
        students.TryGetValue(id, out var found) ? found : throw new StudentNotFoundException(id);

    public void AddCourse(Course course) => courses[course.Code] = course;

    public void AddTeacher(Teacher who) => teachers[who.Id] = who;

    public void AddStudent(Student who) => students[who.Id] = who;

    /// <summary>
    /// Points a course at a teacher and records it in the index. Callers must
    /// have checked the course is free; this is storage, not policy.
    /// </summary>
    public void LinkTeacher(TeacherId who, CourseCode what)
    {
        if (!courses.TryGetValue(what, out var course))
        {
            return;
        }

        course.Teacher = who;
        if (!teacherCourses.TryGetValue(who, out var held))
        {
            held = [];
            teacherCourses[who] = held;
        }

        held.Add(what);
    }

    public TeacherId? UnlinkTeacher(CourseCode what)
    {
        if (!courses.TryGetValue(what, out var course) || course.Teacher is not { } previous)
        {
            return null;
        }

        course.Teacher = null;
        if (teacherCourses.TryGetValue(previous, out var held))
        {
            held.Remove(what);
            if (held.Count == 0)
            {
                teacherCourses.Remove(previous);
            }
        }

        return previous;
    }

    public IReadOnlyList<Course> CoursesOf(TeacherId who) =>
        teacherCourses.TryGetValue(who, out var held)
            ? CoursesSorted.Where(c => held.Contains(c.Code)).ToList()
            : [];

    public bool Teaches(TeacherId who, CourseCode what) =>
        teacherCourses.TryGetValue(who, out var held) && held.Contains(what);

    /// <summary>Students holding a given course, in ID order.</summary>
    public IReadOnlyList<Student> Roster(CourseCode what) =>
        StudentsSorted.Where(s => s.IsEnrolledIn(what)).ToList();

    public AttemptLog? Attempts(StudentId who, CourseCode what) =>
        attempts.TryGetValue(who, out var theirs) && theirs.TryGetValue(what, out var log)
            ? log
            : null;

    public AttemptLog AttemptsMut(StudentId who, CourseCode what)
    {
        if (!attempts.TryGetValue(who, out var theirs))
        {
            theirs = [];
            attempts[who] = theirs;
        }

        if (!theirs.TryGetValue(what, out var log))
        {
            log = new AttemptLog();
            theirs[what] = log;
        }

        return log;
    }

    public int? LiveScore(StudentId who, CourseCode what) => Attempts(who, what)?.LiveScore;

    public bool IsGraduated(StudentId who, CourseCode what) =>
        graduations.TryGetValue(who, out var held) && held.Contains(what);

    public void SetGraduated(StudentId who, CourseCode what)
    {
        if (!graduations.TryGetValue(who, out var held))
        {
            held = [];
            graduations[who] = held;
        }

        held.Add(what);
    }

    public bool ClearGraduated(StudentId who, CourseCode what) =>
        graduations.TryGetValue(who, out var held) && held.Remove(what);

    /// <summary>
    /// Erases a student's history for one course. Used when they drop it:
    /// keeping a stale score and graduation mark for a course they no longer
    /// hold would let a re-enrolment inherit a grade nobody re-earned.
    /// </summary>
    public void ForgetRecord(StudentId who, CourseCode what)
    {
        if (attempts.TryGetValue(who, out var theirs))
        {
            theirs.Remove(what);
        }

        ClearGraduated(who, what);
    }

    /// <summary>Every student currently marked as graduated in a given course.</summary>
    public IReadOnlyList<StudentId> GraduatesOf(CourseCode what) => graduations
        .Where(entry => entry.Value.Contains(what))
        .Select(entry => entry.Key)
        .OrderBy(id => id)
        .ToList();
}

/// <summary>The storage boundary the service layer depends on.</summary>
public interface ISchoolStore
{
    int Count { get; }

    bool IsEmpty { get; }

    ManagerId NextManagerId();

    TeacherId NextTeacherId();

    StudentId NextStudentId();

    /// <summary>A code not already in use. Guaranteed to terminate.</summary>
    SchoolCode FreshSchoolCode();

    void InsertSchool(School school);

    School GetSchool(SchoolCode code);

    IReadOnlyList<School> Schools();

    SchoolCode SchoolOfManager(ManagerId id);

    SchoolCode SchoolOfTeacher(TeacherId id);

    SchoolCode SchoolOfStudent(StudentId id);

    /// <summary>
    /// The isolation gate. Every service taking a teacher ID runs this first,
    /// so an ID from another tenant is refused even if the menu never offered
    /// it.
    /// </summary>
    void AssertTeacherAt(TeacherId id, SchoolCode school);

    void AssertStudentAt(StudentId id, SchoolCode school);

    void AddTeacher(SchoolCode school, Teacher who);

    void AddStudent(SchoolCode school, Student who);

    void AddCourse(SchoolCode school, Course course);

    void Link(SchoolCode school, TeacherId who, CourseCode what);

    TeacherId? Unlink(SchoolCode school, CourseCode what);
}

/// <summary>
/// The in-memory <see cref="ISchoolStore"/>.
/// </summary>
/// <remarks>
/// Person IDs come from <em>global</em> counters, which makes <c>TCH-001</c>
/// unique across the whole system and lets a login resolve its tenant with a
/// single dictionary lookup instead of searching every school.
/// </remarks>
public sealed class Registry : ISchoolStore
{
    private readonly Dictionary<SchoolCode, School> schools = [];
    private readonly Dictionary<ManagerId, SchoolCode> managerIndex = [];
    private readonly Dictionary<TeacherId, SchoolCode> teacherIndex = [];
    private readonly Dictionary<StudentId, SchoolCode> studentIndex = [];

    private int nextManager;
    private int nextTeacher;
    private int nextStudent;
    private uint seed;

    /// <summary>Seeded explicitly in tests so generated codes are reproducible.</summary>
    public Registry(int seed) => this.seed = (uint)seed == 0 ? 1u : (uint)seed;

    public Registry()
        : this(Environment.TickCount)
    {
    }

    public int Count => schools.Count;

    public bool IsEmpty => schools.Count == 0;

    public ManagerId NextManagerId() => new(++nextManager);

    public TeacherId NextTeacherId() => new(++nextTeacher);

    public StudentId NextStudentId() => new(++nextStudent);

    /// <summary>
    /// The linear probe at the end is what guarantees this terminates rather
    /// than merely being very likely to.
    /// </summary>
    public SchoolCode FreshSchoolCode()
    {
        for (var i = 0; i < 64; i++)
        {
            var candidate = new SchoolCode(1000 + (int)(NextRandom() * 9000));
            if (!schools.ContainsKey(candidate))
            {
                return candidate;
            }
        }

        for (var n = 1000; n <= 9999; n++)
        {
            var candidate = new SchoolCode(n);
            if (!schools.ContainsKey(candidate))
            {
                return candidate;
            }
        }

        return new SchoolCode(0);
    }

    public void InsertSchool(School school)
    {
        managerIndex[school.Manager.Id] = school.Code;
        schools[school.Code] = school;
    }

    public School GetSchool(SchoolCode code) =>
        schools.TryGetValue(code, out var found) ? found : throw new SchoolNotFoundException(code);

    public IReadOnlyList<School> Schools() => schools.Values.OrderBy(s => s.Code).ToList();

    public SchoolCode SchoolOfManager(ManagerId id) =>
        managerIndex.TryGetValue(id, out var found) ? found : throw new ManagerNotFoundException(id);

    public SchoolCode SchoolOfTeacher(TeacherId id) =>
        teacherIndex.TryGetValue(id, out var found) ? found : throw new TeacherNotFoundException(id);

    public SchoolCode SchoolOfStudent(StudentId id) =>
        studentIndex.TryGetValue(id, out var found) ? found : throw new StudentNotFoundException(id);

    public void AssertTeacherAt(TeacherId id, SchoolCode school)
    {
        var owner = SchoolOfTeacher(id);
        if (owner != school)
        {
            throw new WrongSchoolException(id.ToString(), owner, school);
        }
    }

    public void AssertStudentAt(StudentId id, SchoolCode school)
    {
        var owner = SchoolOfStudent(id);
        if (owner != school)
        {
            throw new WrongSchoolException(id.ToString(), owner, school);
        }
    }

    public void AddTeacher(SchoolCode school, Teacher who)
    {
        GetSchool(school).AddTeacher(who);
        teacherIndex[who.Id] = school;
    }

    public void AddStudent(SchoolCode school, Student who)
    {
        GetSchool(school).AddStudent(who);
        studentIndex[who.Id] = school;
    }

    public void AddCourse(SchoolCode school, Course course) => GetSchool(school).AddCourse(course);

    public void Link(SchoolCode school, TeacherId who, CourseCode what) =>
        GetSchool(school).LinkTeacher(who, what);

    public TeacherId? Unlink(SchoolCode school, CourseCode what) =>
        GetSchool(school).UnlinkTeacher(what);

    /// <summary>
    /// A small deterministic PRNG. No dependency on <see cref="Random"/>, so a
    /// seeded registry generates the same school codes on every platform and
    /// in every run.
    /// </summary>
    private double NextRandom()
    {
        seed = unchecked((seed * 1_664_525) + 1_013_904_223);
        return seed / 4_294_967_296.0;
    }
}
