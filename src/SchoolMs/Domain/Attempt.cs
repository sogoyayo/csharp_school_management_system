namespace SchoolMs.Domain;

/// <summary>One completed sitting. 1-based, shown to the student as "attempt 2".</summary>
public sealed record Attempt(int Number, IReadOnlyList<Answer> Responses, int Score);

/// <summary>
/// A student's sittings of one course's quiz.
/// </summary>
/// <remarks>
/// Attempts are auto-scored on submission, so there is no in-progress state to
/// model — an <see cref="Attempt"/> only ever exists as a completed record.
///
/// Retakes append rather than overwrite: the history is kept, and the
/// <em>last</em> entry is the student's live standing, even when an earlier
/// attempt scored higher. Only the raw score is stored; the letter is derived
/// later.
/// </remarks>
public sealed class AttemptLog
{
    private readonly List<Attempt> attempts = [];

    /// <summary>The attempt that counts.</summary>
    public Attempt? Latest => attempts.Count > 0 ? attempts[^1] : null;

    /// <summary>The one before the live attempt, for "previous attempt: 60" lines.</summary>
    public Attempt? Previous => attempts.Count >= 2 ? attempts[^2] : null;

    public IReadOnlyList<Attempt> All => attempts;

    public int Count => attempts.Count;

    public bool IsEmpty => attempts.Count == 0;

    /// <summary>The score that counts, or null if the quiz has not been sat.</summary>
    public int? LiveScore => Latest?.Score;

    /// <summary>
    /// Best score ever achieved — shown alongside the live one so a student
    /// whose retake went down can see what happened.
    /// </summary>
    public int? BestScore => attempts.Count == 0 ? null : attempts.Max(a => a.Score);

    /// <summary>Records a sitting. The new attempt immediately becomes the live one.</summary>
    public Attempt Push(IReadOnlyList<Answer> responses, int score)
    {
        var attempt = new Attempt(attempts.Count + 1, responses, score);
        attempts.Add(attempt);
        return attempt;
    }
}
