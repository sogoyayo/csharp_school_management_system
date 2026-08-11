using SchoolMs.Domain;

namespace SchoolMs.Tests;

public sealed class AttemptTests
{
    private static readonly Answer[] Answers = [new Answer.Bool(true)];

    [Fact]
    public void ReportNothingWhenEmpty()
    {
        var log = new AttemptLog();
        Assert.True(log.IsEmpty);
        Assert.Equal(0, log.Count);
        Assert.Null(log.Latest);
        Assert.Null(log.Previous);
        Assert.Null(log.LiveScore);
        Assert.Null(log.BestScore);
        Assert.Empty(log.All);
    }

    [Fact]
    public void NumberAttemptsFromOne()
    {
        var log = new AttemptLog();
        Assert.Equal(1, log.Push(Answers, 60).Number);
        Assert.Equal(2, log.Push(Answers, 80).Number);
        Assert.Equal(2, log.Count);
    }

    [Fact]
    public void TreatTheLatestAttemptAsLiveEvenWhenWorse()
    {
        var log = new AttemptLog();
        log.Push(Answers, 90);
        log.Push(Answers, 40);

        Assert.Equal(40, log.LiveScore);
        Assert.Equal(90, log.BestScore);
    }

    [Fact]
    public void ReportNothingBeforeASingleAttempt()
    {
        var log = new AttemptLog();
        log.Push(Answers, 60);
        Assert.Null(log.Previous);
    }

    [Fact]
    public void ReportTheAttemptBeforeTheLiveOne()
    {
        var log = new AttemptLog();
        log.Push(Answers, 60);
        log.Push(Answers, 80);

        Assert.Equal(60, log.Previous?.Score);
    }

    [Fact]
    public void KeepHistoryInOrder()
    {
        var log = new AttemptLog();
        foreach (var score in new[] { 30, 60, 90 })
        {
            log.Push(Answers, score);
        }

        Assert.Equal([30, 60, 90], log.All.Select(a => a.Score));
    }
}
