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
}
