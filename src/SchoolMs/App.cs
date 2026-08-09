using SchoolMs.Cli;
using SchoolMs.Cli.Portals;
using SchoolMs.Domain;
using SchoolMs.Services;

namespace SchoolMs;

/// <summary>
/// The top-level gate: create a school, or enter as one of the three roles.
/// </summary>
/// <remarks>
/// Lives here rather than in <c>Program</c> so the whole interactive flow can
/// be driven from a test with canned input. Takes a
/// <see cref="Services.SchoolServices"/> rather than a store, so nothing here names
/// a concrete service implementation.
/// </remarks>
public static class App
{
    private static readonly string[] Gate =
    [
        "Create a school",
        "Manager login",
        "Teacher portal",
        "Student portal",
    ];

    /// <summary>The top-level loop: pick a school to create, or a role to enter as.</summary>
    public static void Run(Term term, SchoolServices services)
    {
        term.Say(Render.Banner);

        while (true)
        {
            term.Say($"\n  Schools registered: {services.Store.Count}\n");
            foreach (var found in services.Store.Schools())
            {
                term.Say($"    {found.Code} {found.Name}\n");
            }

            switch (Shared.Menu(term, "Main menu", Gate))
            {
                case 0:
                    term.Say("\nGoodbye.\n");
                    return;
                case 1: CreateSchool(term, services); break;
                case 2: ManagerLogin(term, services); break;
                case 3: TeacherLogin(term, services); break;
                case 4: StudentLogin(term, services); break;
                default: throw new InvalidOperationException("Menu bounds the choice");
            }
        }
    }

    private static void CreateSchool(Term term, SchoolServices services)
    {
        term.Say(Render.Rule("Create a school"));
        term.Say("  You will be its manager.\n\n");

        var owner = Shared.AskContact(term);
        var name = term.AskText("school name", Validate.SchoolName);
        var address = term.AskText("school address", Validate.Address);

        if (!term.TryReport(
            () => services.School.Create(new NewSchool(name, address, owner)),
            out var made))
        {
            return;
        }

        term.Say($"\n  + {services.Store.GetSchool(made.Code).Name} created.\n");
        term.Say($"    Code:    {made.Code}   (share with staff and students)\n");
        term.Say($"    You are: {made.Manager}\n");
        term.Say($"    {made.SeededCourses} courses seeded, 10 questions each.\n");

        ManagerPortal.Run(term, services, made.Code);
    }

    private static void ManagerLogin(Term term, SchoolServices services)
    {
        var id = term.Ask("manager ID", ManagerId.Parse);
        if (term.TryReport(() => services.Store.SchoolOfManager(id), out var school))
        {
            ManagerPortal.Run(term, services, school);
        }
    }

    /// <summary><c>TCH-001</c>, or <c>r</c> to join a school with its code.</summary>
    private static void TeacherLogin(Term term, SchoolServices services)
    {
        var typed = term.AskText(
            "teacher ID or 'r'",
            value => IdOrRegister(value, raw => TeacherId.Parse(raw), "TCH-001"));

        TeacherId id;
        if (IsRegister(typed))
        {
            if (!TryRegister(term, services, services.Registration.AddTeacher, out id))
            {
                return;
            }
        }
        else
        {
            id = TeacherId.Parse(typed);
        }

        if (term.TryReport(() => services.Store.SchoolOfTeacher(id), out var school))
        {
            TeacherPortal.Run(term, services, school, id);
        }
    }

    private static void StudentLogin(Term term, SchoolServices services)
    {
        var typed = term.AskText(
            "student ID or 'r'",
            value => IdOrRegister(value, raw => StudentId.Parse(raw), "STU-001"));

        StudentId id;
        if (IsRegister(typed))
        {
            if (!TryRegister(term, services, services.Registration.AddStudent, out id))
            {
                return;
            }
        }
        else
        {
            id = StudentId.Parse(typed);
        }

        if (term.TryReport(() => services.Store.SchoolOfStudent(id), out var school))
        {
            StudentPortal.Run(term, services, school, id);
        }
    }

    private static bool IsRegister(string value) =>
        value.Equals("r", StringComparison.OrdinalIgnoreCase);

    private static string? IdOrRegister(string value, Action<string> parse, string example)
    {
        if (IsRegister(value))
        {
            return null;
        }

        try
        {
            parse(value);
            return null;
        }
        catch (IdParseException)
        {
            return $"an ID like {example}, or 'r' to register";
        }
    }

    /// <summary>Shared by both self-registration routes.</summary>
    private static bool TryRegister<T>(
        Term term,
        SchoolServices services,
        Func<SchoolCode, Contact, T> join,
        out T id)
    {
        id = default!;

        var code = term.Ask("school code", SchoolCode.Parse);
        if (!term.TryReport(() => services.Registration.VerifySchoolCode(code), out _))
        {
            return false;
        }

        var contact = Shared.AskContact(term);
        if (!term.TryReport(() => join(code, contact), out id))
        {
            return false;
        }

        term.Say($"\n  + registered at {code} as {id}. Use that ID to log in.\n");
        return true;
    }
}
