namespace SchoolMs.Domain;

/// <summary>A string that does not name a valid identifier.</summary>
public sealed class IdParseException(string message) : Exception(message);

/// <summary>
/// The shape of one identifier kind: how it is rendered, and what it will
/// accept back.
/// </summary>
/// <remarks>
/// Written once and shared by all four kinds, so <c>TCH-1</c> and <c>STU-1</c>
/// cannot drift apart in how forgiving they are.
/// </remarks>
internal readonly record struct IdShape(string Prefix, int Width, int Ceiling)
{
    public string Render(int value) =>
        string.Concat(Prefix, "-", value.ToString(CultureInfo.InvariantCulture).PadLeft(Width, '0'));

    public int Parse(string raw)
    {
        var text = raw.Trim();
        if (text.Length == 0)
        {
            throw new IdParseException("an ID is required");
        }

        var dash = text.IndexOf('-', StringComparison.Ordinal);
        if (dash < 0 || !text[..dash].Equals(Prefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new IdParseException($"expected an ID starting with {Prefix}-");
        }

        var tail = text[(dash + 1)..];
        if (tail.Length == 0 || !tail.All(char.IsAsciiDigit))
        {
            throw new IdParseException("the part after the dash must be digits");
        }

        if (!int.TryParse(tail, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
            || value > Ceiling)
        {
            throw new IdParseException($"that {Prefix} number is too large");
        }

        return value;
    }
}

/// <summary>
/// The code a school is known by, and the only thing staff and students need
/// in order to join it.
/// </summary>
/// <remarks>
/// A <c>readonly record struct</c> is what C# offers in place of a Rust
/// newtype: value equality and hashing for free — so it works as a dictionary
/// key, which is what nearly every lookup here needs — with no allocation, and
/// a distinct type, so passing a <see cref="StudentId"/> where a
/// <see cref="TeacherId"/> belongs will not compile.
/// </remarks>
public readonly record struct SchoolCode(int Value) : IComparable<SchoolCode>
{
    internal static IdShape Shape => new("WEB3", 4, 65_535);

    public static SchoolCode Parse(string raw) => new(Shape.Parse(raw));

    public int CompareTo(SchoolCode other) => Value.CompareTo(other.Value);

    public override string ToString() => Shape.Render(Value);
}

/// <summary>A school's sole owner. Issued once, at creation.</summary>
public readonly record struct ManagerId(int Value) : IComparable<ManagerId>
{
    internal static IdShape Shape => new("MGR", 3, int.MaxValue);

    public static ManagerId Parse(string raw) => new(Shape.Parse(raw));

    public int CompareTo(ManagerId other) => Value.CompareTo(other.Value);

    public override string ToString() => Shape.Render(Value);
}

public readonly record struct TeacherId(int Value) : IComparable<TeacherId>
{
    internal static IdShape Shape => new("TCH", 3, int.MaxValue);

    public static TeacherId Parse(string raw) => new(Shape.Parse(raw));

    public int CompareTo(TeacherId other) => Value.CompareTo(other.Value);

    public override string ToString() => Shape.Render(Value);
}

public readonly record struct StudentId(int Value) : IComparable<StudentId>
{
    internal static IdShape Shape => new("STU", 3, int.MaxValue);

    public static StudentId Parse(string raw) => new(Shape.Parse(raw));

    public int CompareTo(StudentId other) => Value.CompareTo(other.Value);

    public override string ToString() => Shape.Render(Value);
}

/// <summary>
/// A course's short code, e.g. <c>RUST</c>.
/// </summary>
/// <remarks>
/// Scoped to its school: <c>RUST</c> at one school is a different course from
/// <c>RUST</c> at another. Normalised to uppercase by the only constructor
/// there is, so an unnormalised value cannot exist.
/// </remarks>
public readonly record struct CourseCode : IComparable<CourseCode>
{
    public const int MinLength = 2;
    public const int MaxLength = 12;

    private readonly string? text;

    private CourseCode(string text) => this.text = text;

    public string Text => text ?? string.Empty;

    public static CourseCode Parse(string raw)
    {
        var trimmed = raw.Trim();
        var ok = trimmed.Length >= MinLength
            && trimmed.Length <= MaxLength
            && trimmed.All(char.IsAsciiLetterOrDigit);

        if (!ok)
        {
            throw new IdParseException(
                $"\"{trimmed}\" is not a valid course code ({MinLength}-{MaxLength} letters or digits)");
        }

        return new CourseCode(trimmed.ToUpperInvariant());
    }

    public int CompareTo(CourseCode other) => string.CompareOrdinal(Text, other.Text);

    public override string ToString() => Text;
}
