using SchoolMs.Domain;

namespace SchoolMs.Tests;

public sealed class IdentifierTests
{
    [Fact]
    public void RenderWithZeroPadding()
    {
        Assert.Equal("TCH-001", new TeacherId(1).ToString());
        Assert.Equal("STU-042", new StudentId(42).ToString());
        Assert.Equal("MGR-007", new ManagerId(7).ToString());
        Assert.Equal("WEB3-7314", new SchoolCode(7314).ToString());
    }

    [Fact]
    public void RenderNumbersWiderThanThePad() =>
        Assert.Equal("TCH-1234", new TeacherId(1234).ToString());

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(9)]
    [InlineData(10)]
    [InlineData(999)]
    [InlineData(1000)]
    [InlineData(65535)]
    public void RoundTripThroughRenderAndParse(int value) =>
        Assert.Equal(new StudentId(value), StudentId.Parse(new StudentId(value).ToString()));

    [Fact]
    public void ParseCaseInsensitivelyAndTrim() =>
        Assert.Equal(new TeacherId(5), TeacherId.Parse("  tch-005 "));

    [Fact]
    public void RejectTheWrongPrefix() =>
        Assert.Throws<IdParseException>(() => TeacherId.Parse("STU-001"));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("TCH001")]
    [InlineData("TCH-")]
    [InlineData("TCH-abc")]
    [InlineData("TCH-1a")]
    [InlineData("TCH--1")]
    public void RejectMalformedIds(string raw) =>
        Assert.Throws<IdParseException>(() => TeacherId.Parse(raw));

    [Fact]
    public void RejectNumbersTooLargeForTheirKind() =>
        Assert.Throws<IdParseException>(() => SchoolCode.Parse("WEB3-70000"));

    [Fact]
    public void ParseEachKindThroughItsOwnPrefix()
    {
        Assert.Equal(new ManagerId(3), ManagerId.Parse("MGR-003"));
        Assert.Equal(new SchoolCode(7314), SchoolCode.Parse("web3-7314"));
        Assert.Equal(new StudentId(42), StudentId.Parse("STU-042"));
        Assert.Throws<IdParseException>(() => ManagerId.Parse("TCH-003"));
    }

    [Fact]
    public void CompareByValueSoDictionaryKeysWork()
    {
        var seen = new Dictionary<TeacherId, int> { [new TeacherId(1)] = 1 };

        Assert.Equal(1, seen[new TeacherId(1)]);
        Assert.False(seen.ContainsKey(new TeacherId(2)));
    }

    [Fact]
    public void PadInsideATemplateKeepingTableColumnsAligned()
    {
        Assert.Equal("[TCH-001   ]", $"[{new TeacherId(1),-10}]");
        Assert.Equal("[RUST     ]", $"[{Fixtures.Code("RUST"),-9}]");
        Assert.Equal("[SOLIDITY ]", $"[{Fixtures.Code("SOLIDITY"),-9}]");
    }

    [Fact]
    public void OrderByNumberRatherThanText()
    {
        var ordered = new[] { new TeacherId(12), new TeacherId(2), new TeacherId(1) }
            .OrderBy(id => id)
            .Select(id => id.ToString());

        Assert.Equal(["TCH-001", "TCH-002", "TCH-012"], ordered);
    }

    [Theory]
    [InlineData(" rust ", "RUST")]
    [InlineData("solidity", "SOLIDITY")]
    [InlineData("RU", "RU")]
    [InlineData("TWELVECHARSX", "TWELVECHARSX")]
    [InlineData("WEB2", "WEB2")]
    public void NormaliseCourseCodesToUppercase(string raw, string expected) =>
        Assert.Equal(expected, CourseCode.Parse(raw).ToString());

    [Theory]
    [InlineData("R")]
    [InlineData("")]
    [InlineData("THIRTEENCHARS")]
    [InlineData("WEB 3")]
    [InlineData("RUST-101")]
    public void RejectMalformedCourseCodes(string raw) =>
        Assert.Throws<IdParseException>(() => CourseCode.Parse(raw));

    [Fact]
    public void ADefaultCourseCodeIsEmptyRatherThanNull() =>
        Assert.Equal(string.Empty, default(CourseCode).ToString());
}
