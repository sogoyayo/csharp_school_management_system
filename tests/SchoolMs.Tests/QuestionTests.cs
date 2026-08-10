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
}
