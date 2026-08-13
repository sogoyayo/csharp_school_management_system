# C# School Management System

An interactive, terminal-driven school manager written in **C# on .NET 10 with
no runtime dependencies at all** — the base class library only. xUnit and
coverlet are test-scope packages; the program that ships references nothing.

A faithful port of
[rust_school_management_system](https://github.com/sogoyayo/rust_school_management_system),
[python_school_management_system](https://github.com/sogoyayo/python_school_management_system),
[java_school_management_system](https://github.com/sogoyayo/java_school_management_system)
and [node_school_management_system](https://github.com/sogoyayo/node_school_management_system),
written the way C# would write it rather than transliterated.

One process hosts many schools. Somebody creates a school and becomes its sole
manager; teachers and students join with that school's code; the manager wires
teachers to courses; students enrol and sit a ten-question quiz; the course's
teacher clears them to graduate.

```bash
dotnet run --project src/SchoolMs
```

## Design

Four layers, dependencies pointing one way only:

| Layer | Responsibility | Boundary |
|---|---|---|
| `Cli` | Prompts, menus, rendering — the only code that knows a terminal exists | takes `SchoolServices` |
| `Services` | Use cases and every business rule | eight interfaces, one impl each |
| `ISchoolStore` | In-memory state, multi-tenant | interface, `Registry` implements |
| `Domain` | Types, closed hierarchies, scoring — no I/O, no state | — |

Every layer names the layer below it by **interface**. The `Default*` service
classes are `internal sealed` and never returned by name, so nothing outside
the assembly can depend on one, and nothing above `ISchoolStore` mentions
`Registry` — swapping either is a change in `SchoolServices` and nowhere else.

Because the rules never touch the console, each one is provable by a three-line
unit test rather than by driving a menu. Every service re-checks its
preconditions even where the menus already make the bad path unreachable.

### Rules the system enforces

- One manager per school, fixed at creation
- A course has at most one teacher; a teacher may hold any number of courses
- A student holds one or two courses, never three
- Only the assigned teacher may rescale a course or clear a student
- Graduation is refused below the course's pass mark, with both numbers named
- Retakes are unlimited and the latest attempt is the live result
- A failed retake revokes a graduation already held
- Dropping a course erases its score and graduation mark
- A grading scale must cover 0–100 with no gaps or overlaps
- No ID from one school can be used at another

### Notable choices

**`readonly record struct` for identifiers.** This is what C# offers in place
of a Rust newtype: value equality and hashing for free — which is what makes
them usable as `Dictionary` keys, and nearly every lookup here is one — with no
allocation per ID, and a distinct type, so passing a `StudentId` where a
`TeacherId` belongs will not compile. `ToString()` renders `TCH-001`, and
because alignment in an interpolated string pads whatever `ToString()` returns,
`$"{id,-9}"` lines up table columns with no extra work.

**A closed record hierarchy for question kinds.** C# has no sealed-hierarchy
keyword, so `QuestionKind` is an abstract record whose only constructor is
`private` — nothing outside that file can derive from it, which makes the three
nested records the whole of the type. `TreatWarningsAsErrors` then turns a
non-exhaustive `switch` expression (CS8509) into a build failure. `QuestionTests`
asserts the hierarchy stays closed, by reflection, so nobody can widen it
quietly.

**Grades are derived, never stored.** An attempt keeps only its raw score; the
letter is computed through the course's *current* scale. Editing a scale
re-grades the whole course instantly, and a stale grade is not representable.

**`Try` methods instead of nullable returns.** The other ports have the
terminal return `T | null` from "run this and report a refusal". In C# that
would need two overloads — one constrained to `class`, one to `struct` — so
`Term` follows the framework's own convention instead: `TryReport`, `TryPick`
and `ReportDone` report success and hand the value back through an `out`
parameter, which works uniformly for a `TeacherId` and a `string` alike.

**Synchronous console input, for free.** `Console.In.ReadLine()` already blocks
and already returns `null` at end of input — exactly the contract `ILines`
asks for. The TypeScript port had to read file descriptor 0 by hand to get the
same behaviour; here `ConsoleLines` is a three-line wrapper that exists only so
the CLI depends on an interface the tests can substitute.

## How it differs from the other ports

| | Rust | Python | Java | TypeScript | C# |
|---|---|---|---|---|---|
| Errors | `Result<T, AppError>` | raised exceptions | unchecked `AppException` | thrown `AppError` | thrown `AppException` |
| Sum types | `enum` with payloads | union + `match` | sealed interface | discriminated union | abstract record, private ctor |
| Identity | newtype structs | `NewType` | records | branded strings | `readonly record struct` |
| Immutability | ownership, `&`/`&mut` | frozen dataclasses | records | `readonly` | records, `IReadOnlyList<T>` |
| Column padding | `Formatter::pad` | `__format__` | `String.format` | `String.padEnd` | `$"{x,-9}"` |
| Internal visibility | `pub(crate)` | `_private` | package-private | unexported | `internal sealed` |
| Refusal reporting | `Result` | exception | exception | `T \| null` | `Try` + `out` |

Two rows worth expanding.

**Sum types.** Rust's `match` is exhaustive by the compiler's own rules, and
Java 21 gets the same from `sealed interface`. C# has neither, so closure is
achieved by making the base constructor private and exhaustiveness by promoting
CS8509 to an error. The `default:` arm that remains throws
`UnreachableException` — and is genuinely unreachable, which is why it shows up
as the only uncovered line in `Render` and `Question`.

**Identity.** Rust, Java and C# can all wrap a value in a type and keep value
equality. TypeScript cannot — a wrapper object would break every `Map` lookup —
which is why that port brands strings instead. C# gets the strongest version of
the three: a struct, so there is no allocation, and `IComparable<T>` so
`OrderBy` sorts `TCH-012` after `TCH-002` by number rather than by text.

Behaviour is otherwise identical. Running the same scripted walkthrough through
all five programs produces **byte-identical output**, save for the banner and
the randomly generated school code.

## Testing

```bash
dotnet test                              # 428 tests
dotnet test /p:CollectCoverage=true      # plus the coverlet gate at 90%
```

**428 tests, 99.6% line coverage and 99.6% method coverage**, with
`Cli/Portals`, `App.cs` and `Program.cs` excluded (menu wiring, covered by the
manual walkthrough instead) along with generated code. `Domain`, `Services`,
`Errors`, `Seed` and `Cli/Input` are all at 100%; the handful of uncovered
lines elsewhere are the `UnreachableException` arms described above, which the
closed hierarchy makes impossible to reach even from a test.

Every rule has a passing *and* a failing test — a test proving assignment works
is worth little without its twin proving a second teacher is refused. Beyond
that:

- `IsolationTests` is table-driven over every entry point that takes a person's
  ID, and asserts twice per row: that a foreign ID is refused, and that the
  refusal changed nothing at either school. Adding a service without adding its
  row fails the count assertion.
- `SeamTests` builds the entire service layer over a hand-written
  `ISchoolStore` that records what it was asked, proving the interface is
  substitutable rather than decorative.
- `InputTests` drives the prompt loop through its `ILines`/`IOutput` seam: end
  of input raises `InputClosedException` instead of spinning, a broken
  validator hits a bounded retry ceiling instead of hanging, and menu bounds
  are checked at `0`, `max` and `max + 1`.
- `IntegrationTests` drives the whole interactive gate — school creation, the
  manager portal, registration — from a single string of canned input.
