using SchoolMs.Domain;

namespace SchoolMs.Tests;

public sealed class GradeTests
{
    private static List<Band> Valid() => [Grades.Of('A', "band", 50, 100), Grades.Of('F', "band", 0, 49)];

    [Fact]
    public void HaveSixBandsAndAPassMarkOf50ByDefault()
    {
        var scale = Grades.DefaultScale();
        Assert.Equal(6, scale.Bands.Count);
        Assert.Equal(50, scale.PassMark);
    }

    [Theory]
    [InlineData(0, 'F')]
    [InlineData(49, 'F')]
    [InlineData(50, 'E')]
    [InlineData(59, 'E')]
    [InlineData(60, 'D')]
    [InlineData(69, 'D')]
    [InlineData(70, 'C')]
    [InlineData(79, 'C')]
    [InlineData(80, 'B')]
    [InlineData(89, 'B')]
    [InlineData(90, 'A')]
    [InlineData(100, 'A')]
    public void GradeEveryBandBoundary(int score, char letter) =>
        Assert.Equal(letter, Grades.GradeFor(Grades.DefaultScale(), score).Letter);

    [Fact]
    public void HaveAnExactPassBoundary()
    {
        Assert.False(Grades.Passed(Grades.DefaultScale(), 49));
        Assert.True(Grades.Passed(Grades.DefaultScale(), 50));
    }

    [Fact]
    public void ClampScoresOutsideTheRange()
    {
        Assert.Equal('A', Grades.GradeFor(Grades.DefaultScale(), 255).Letter);
        Assert.Equal('F', Grades.GradeFor(Grades.DefaultScale(), -5).Letter);
    }

    [Fact]
    public void ReportTheTopLetterAndNoneForAnEmptyScale()
    {
        Assert.Equal('A', Grades.TopLetter(Grades.DefaultScale()));
        Assert.Null(Grades.TopLetter(new GradingTemplate([], 0)));
    }

    [Fact]
    public void SortBandsHighestFirstRegardlessOfInputOrder()
    {
        var scale = Grades.Build(
            [Grades.Of('F', "x", 0, 49), Grades.Of('C', "x", 50, 79), Grades.Of('A', "x", 80, 100)],
            50);

        Assert.Equal(['A', 'C', 'F'], scale.Bands.Select(b => b.Letter));
    }

    [Fact]
    public void AllowASinglePointBandAndAPassMarkOfZero()
    {
        var scale = Grades.Build([Grades.Of('A', "x", 100, 100), Grades.Of('F', "x", 0, 99)], 100);
        Assert.Equal('F', Grades.GradeFor(scale, 99).Letter);
        Assert.Equal('A', Grades.GradeFor(scale, 100).Letter);
        Assert.True(Grades.Passed(Grades.Build(Valid(), 0), 0));
    }

    [Fact]
    public void UppercaseBandLetters() =>
        Assert.Equal('A', Grades.Build([Grades.Of('a', "x", 50, 100), Grades.Of('f', "x", 0, 49)], 50)
            .Bands[0].Letter);

    public static TheoryData<string, Band[], int> Rejections => new()
    {
        { "too few bands", [], 50 },
        { "one band", [Grades.Of('A', "x", 0, 100)], 50 },
        { "an inverted band", [Grades.Of('A', "x", 100, 50), Grades.Of('F', "x", 0, 49)], 50 },
        { "a duplicate letter", [Grades.Of('A', "x", 50, 100), Grades.Of('A', "x", 0, 49)], 50 },
        { "a gap", [Grades.Of('A', "x", 80, 100), Grades.Of('F', "x", 0, 69)], 80 },
        { "an overlap", [Grades.Of('A', "x", 50, 100), Grades.Of('F', "x", 0, 60)], 50 },
        { "no floor", [Grades.Of('A', "x", 50, 100), Grades.Of('F', "x", 10, 49)], 50 },
        { "no ceiling", [Grades.Of('A', "x", 50, 90), Grades.Of('F', "x", 0, 49)], 50 },
        { "a pass mark past 100", [Grades.Of('A', "x", 50, 100), Grades.Of('F', "x", 0, 49)], 101 },
        { "a pass mark below zero", [Grades.Of('A', "x", 50, 100), Grades.Of('F', "x", 0, 49)], -1 },
        { "a pass mark mid-band", [Grades.Of('A', "x", 50, 100), Grades.Of('F', "x", 0, 49)], 75 },
    };
}
