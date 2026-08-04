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
