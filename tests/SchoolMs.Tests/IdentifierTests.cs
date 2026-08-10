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
}
