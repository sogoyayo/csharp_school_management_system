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
}
