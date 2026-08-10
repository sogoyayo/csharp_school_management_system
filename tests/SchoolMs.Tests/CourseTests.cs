using SchoolMs.Domain;

namespace SchoolMs.Tests;

public sealed class CourseTests
{
    private static Course Of(int questionCount) => new(
        Fixtures.Code("TEST"),
        "Test Course",
        [.. Enumerable.Range(0, questionCount).Select(i => Questions.TrueFalse($"statement {i}", true))]);

    private static List<Answer> Answers(int right, int total) =>
        [.. Enumerable.Range(0, total).Select(i => (Answer)new Answer.Bool(i < right))];

    [Fact]
    public void MatchPointsPerQuestionToTheQuestionCount()
    {
        Assert.Equal(10, Course.PointsPerQuestion);
        Assert.Equal(100, Course.QuestionsPerCourse * Course.PointsPerQuestion);
    }

    [Theory]
    [InlineData(0, CourseState.Draft)]
    [InlineData(9, CourseState.Draft)]
    [InlineData(10, CourseState.Open)]
    public void DeriveStateFromTheQuestionCount(int questionCount, CourseState expected) =>
        Assert.Equal(expected, Of(questionCount).State);

    [Fact]
    public void StartWithNoTeacherAndTheDefaultScale()
    {
        var course = Of(10);
        Assert.True(course.IsOpen);
        Assert.Null(course.Teacher);
        Assert.Equal(50, course.Grading.PassMark);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(9)]
    [InlineData(10)]
    public void ScoreEachNumberOfCorrectAnswers(int right) =>
        Assert.Equal(right * 10, Of(10).Score(Answers(right, 10)));

    [Fact]
    public void CountMissingAnswersAsWrongAndIgnoreSurplus()
    {
        Assert.Equal(40, Of(10).Score(Answers(4, 4)));
        Assert.Equal(0, Of(10).Score([]));
        Assert.Equal(100, Of(10).Score(Answers(50, 50)));
    }

    [Fact]
    public void ScoreAnEmptyCourseAsZeroRatherThanDividingByZero() =>
        Assert.Equal(0, Of(0).Score(Answers(1, 1)));

    [Fact]
    public void ScoreANonStandardQuestionCountAsAPercentage() =>
        Assert.Equal(75, Of(4).Score(Answers(3, 4)));
}
