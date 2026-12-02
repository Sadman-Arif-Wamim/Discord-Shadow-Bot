using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using ShadowBot.Clients;

namespace ShadowBot.Services;

/// <summary>A trivia question in play, with its answers in display order.</summary>
public sealed record TriviaRound(string Id, TriviaQuestion Question, IReadOnlyList<string> Answers, int CorrectIndex)
{
    public string CorrectAnswer => Answers[CorrectIndex];
}

/// <summary>The outcome of the first valid answer to a round.</summary>
public sealed record TriviaAnswer(TriviaRound Round, int ChosenIndex)
{
    public bool IsCorrect => ChosenIndex == Round.CorrectIndex;

    public string ChosenAnswer => Round.Answers[ChosenIndex];
}

/// <summary>
/// Keeps the trivia rounds that are waiting for an answer. The first click wins; a round
/// nobody answers ends after <see cref="AnswerWindow"/>.
/// </summary>
public sealed class TriviaGame(TimeProvider timeProvider, Random random, ILogger<TriviaGame> logger)
{
    public static readonly TimeSpan AnswerWindow = TimeSpan.FromSeconds(30);

    private readonly ConcurrentDictionary<string, TriviaRound> _rounds = new();

    public int ActiveRounds => _rounds.Count;

    /// <summary>
    /// Opens a round. If nobody answers within <see cref="AnswerWindow"/>, the round is closed
    /// and <paramref name="onTimeout"/> runs (for example, to disable the buttons).
    /// </summary>
    public TriviaRound Start(TriviaQuestion question, Func<TriviaRound, Task> onTimeout)
    {
        var answers = OrderAnswers(question);
        var round = new TriviaRound(
            Guid.NewGuid().ToString("N")[..12],
            question,
            answers,
            answers.IndexOf(question.CorrectAnswer));

        _rounds[round.Id] = round;
        _ = ExpireAsync(round, onTimeout);
        return round;
    }

    /// <summary>
    /// Records an answer. Returns false if the round is unknown, already answered or timed out,
    /// or the answer index is out of range.
    /// </summary>
    public bool TryAnswer(string roundId, int answerIndex, out TriviaAnswer? answer)
    {
        answer = null;
        if (!_rounds.TryGetValue(roundId, out var round) || answerIndex < 0 || answerIndex >= round.Answers.Count)
        {
            return false;
        }

        // Only one caller can remove the round, so only the first click counts.
        if (!_rounds.TryRemove(roundId, out round))
        {
            return false;
        }

        answer = new TriviaAnswer(round, answerIndex);
        return true;
    }

    private List<string> OrderAnswers(TriviaQuestion question)
    {
        if (question.IsTrueFalse)
        {
            return ["True", "False"];
        }

        var answers = question.IncorrectAnswers.Append(question.CorrectAnswer).ToList();
        for (var i = answers.Count - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (answers[i], answers[j]) = (answers[j], answers[i]);
        }

        return answers;
    }

    private async Task ExpireAsync(TriviaRound round, Func<TriviaRound, Task> onTimeout)
    {
        try
        {
            await Task.Delay(AnswerWindow, timeProvider);
            if (_rounds.TryRemove(round.Id, out _))
            {
                await onTimeout(round);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to close trivia round {RoundId} after timeout", round.Id);
        }
    }
}
