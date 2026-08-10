using SchoolMs.Domain;

namespace SchoolMs.Tests;

public sealed class QuestionTests
{
    private static Question Mcq() => Questions.MultipleChoice(
        "Which keyword makes a binding mutable?", ["let", "mut", "var", "const"], 1);

    private static Question Tf(bool correct) => Questions.TrueFalse("statement", correct);

    private static Question Gap(params string[] accepted) =>
        Questions.FillInGap("a smart ___", accepted);

    [Theory]
    [InlineData(1, true)]
    [InlineData(0, false)]
    [InlineData(99, false)]
    public void MarkTheRightMultipleChoiceIndex(int index, bool expected) =>
        Assert.Equal(expected, Mcq().IsCorrect(new Answer.Choice(index)));

    [Theory]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    [InlineData(true, true, true)]
    public void MarkTrueFalseBothWays(bool correct, bool given, bool expected) =>
        Assert.Equal(expected, Tf(correct).IsCorrect(new Answer.Bool(given)));

    [Theory]
    [InlineData("contract")]
    [InlineData("smart contract")]
    [InlineData("Contract")]
    [InlineData("  CONTRACT  ")]
    [InlineData("contract.")]
    [InlineData("contract!")]
    [InlineData("Smart   Contract")]
    public void AcceptAnyListedGapSpelling(string typed) =>
        Assert.True(Gap("contract", "smart contract").IsCorrect(new Answer.Text(typed)));

    [Theory]
    [InlineData("token")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("...")]
    public void RejectAWrongOrEmptyGapAnswer(string typed) =>
        Assert.False(Gap("contract").IsCorrect(new Answer.Text(typed)));

    [Fact]
    public void TreatAMismatchedAnswerShapeAsWrongRatherThanAnError()
    {
        Assert.False(Mcq().IsCorrect(new Answer.Bool(true)));
        Assert.False(Mcq().IsCorrect(new Answer.Text("mut")));
        Assert.False(Tf(true).IsCorrect(new Answer.Choice(0)));
        Assert.False(Gap("contract").IsCorrect(new Answer.Choice(0)));
    }

    [Theory]
    [InlineData("  Smart   Contract.  ", "smart contract")]
    [InlineData("REST", "rest")]
    [InlineData("a\tb\nc", "a b c")]
    [InlineData("...", "")]
    [InlineData("", "")]
    public void NormaliseExactlyAsPromised(string raw, string expected) =>
        Assert.Equal(expected, Questions.Normalise(raw));

    [Fact]
    public void RenderTheExpectedAnswerPerKind()
    {
        Assert.Equal("mut", Mcq().ExpectedAnswer());
        Assert.Equal("false", Tf(false).ExpectedAnswer());
        Assert.Equal("contract", Gap("contract").ExpectedAnswer());
    }

    [Fact]
    public void SurviveAMalformedQuestion()
    {
        Assert.Equal("(none)", Questions.MultipleChoice("?", ["a"], 9).ExpectedAnswer());
        Assert.Equal("(none)", Questions.FillInGap("?").ExpectedAnswer());
        Assert.False(Questions.FillInGap("?").IsCorrect(new Answer.Text("anything")));
    }

    [Fact]
    public void LabelEachKindStably()
    {
        Assert.Equal("multiple choice", Mcq().Kind.Label);
        Assert.Equal("true / false", Tf(true).Kind.Label);
        Assert.Equal("fill in the gap", Gap("x").Kind.Label);
    }

    [Fact]
    public void TheKindHierarchyIsClosed()
    {
        // Nothing outside Question.cs can add a fourth variant: the base
        // record's only constructor is private, so the switch expressions
        // that mark answers cannot be quietly bypassed.
        var derived = typeof(QuestionKind).Assembly.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(QuestionKind)))
            .Select(t => t.Name)
            .OrderBy(name => name, StringComparer.Ordinal);

        Assert.Equal(["FillInGap", "MultipleChoice", "TrueFalse"], derived);
        Assert.Empty(typeof(QuestionKind).GetConstructors());
        Assert.Empty(typeof(Answer).GetConstructors());
    }
}
