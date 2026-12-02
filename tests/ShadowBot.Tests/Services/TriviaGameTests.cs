using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using ShadowBot.Services;
using ShadowBot.Tests.Helpers;

namespace ShadowBot.Tests.Services;

public sealed class TriviaGameTests
{
    private readonly FakeTimeProvider _time = TestData.Time();

    private TriviaGame Game(int seed = 1) => new(_time, new Random(seed), NullLogger<TriviaGame>.Instance);

    private static Task NoOp(TriviaRound _) => Task.CompletedTask;

    [Fact]
    public void Start_includes_every_answer_once_and_tracks_the_correct_one()
    {
        var question = TestData.MultipleChoice();

        var round = Game().Start(question, NoOp);

        Assert.Equal(["Go", "Java", "Python", "Ruby"], round.Answers.Order());
        Assert.Equal("Python", round.CorrectAnswer);
        Assert.Equal(12, round.Id.Length);
    }

    [Fact]
    public void Answers_are_shuffled()
    {
        var orders = Enumerable.Range(0, 20)
            .Select(seed => string.Join(",", Game(seed).Start(TestData.MultipleChoice(), NoOp).Answers))
            .Distinct();

        Assert.True(orders.Count() > 1);
    }

    [Theory]
    [InlineData("True", 0)]
    [InlineData("False", 1)]
    public void True_false_keeps_true_first(string correct, int expectedIndex)
    {
        var round = Game().Start(TestData.TrueFalse(correct), NoOp);

        Assert.Equal(["True", "False"], round.Answers);
        Assert.Equal(expectedIndex, round.CorrectIndex);
    }

    [Fact]
    public void First_answer_wins_and_later_answers_are_rejected()
    {
        var game = Game();
        var round = game.Start(TestData.MultipleChoice(), NoOp);

        Assert.True(game.TryAnswer(round.Id, round.CorrectIndex, out var first));
        Assert.True(first!.IsCorrect);
        Assert.Equal("Python", first.ChosenAnswer);

        Assert.False(game.TryAnswer(round.Id, 0, out var second));
        Assert.Null(second);
        Assert.Equal(0, game.ActiveRounds);
    }

    [Fact]
    public void Wrong_answer_is_recorded_as_incorrect()
    {
        var game = Game();
        var round = game.Start(TestData.MultipleChoice(), NoOp);
        var wrong = (round.CorrectIndex + 1) % round.Answers.Count;

        Assert.True(game.TryAnswer(round.Id, wrong, out var answer));
        Assert.False(answer!.IsCorrect);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(4)]
    public void Out_of_range_answer_is_rejected_and_round_stays_open(int index)
    {
        var game = Game();
        var round = game.Start(TestData.MultipleChoice(), NoOp);

        Assert.False(game.TryAnswer(round.Id, index, out _));
        Assert.Equal(1, game.ActiveRounds);
    }

    [Fact]
    public void Unknown_round_is_rejected()
    {
        Assert.False(Game().TryAnswer("nope", 0, out _));
    }

    [Fact]
    public async Task Unanswered_round_times_out_after_30_seconds()
    {
        var game = Game();
        var timedOut = new TaskCompletionSource<TriviaRound>(TaskCreationOptions.RunContinuationsAsynchronously);
        var round = game.Start(TestData.MultipleChoice(), r => { timedOut.SetResult(r); return Task.CompletedTask; });

        _time.Advance(TimeSpan.FromSeconds(29));
        Assert.False(timedOut.Task.IsCompleted);
        Assert.Equal(1, game.ActiveRounds);

        _time.Advance(TimeSpan.FromSeconds(1));
        var expired = await timedOut.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        Assert.Same(round, expired);
        Assert.Equal(0, game.ActiveRounds);
        Assert.False(game.TryAnswer(round.Id, round.CorrectIndex, out _));
    }

    [Fact]
    public async Task Answered_round_does_not_time_out()
    {
        var game = Game();
        var calls = 0;
        var round = game.Start(TestData.MultipleChoice(), _ => { Interlocked.Increment(ref calls); return Task.CompletedTask; });
        game.TryAnswer(round.Id, 0, out _);

        _time.Advance(TriviaGame.AnswerWindow + TimeSpan.FromSeconds(1));
        await Task.Delay(50, TestContext.Current.CancellationToken);

        Assert.Equal(0, calls);
    }

    [Fact]
    public async Task Failing_timeout_callback_is_contained()
    {
        var game = Game();
        var called = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        game.Start(TestData.MultipleChoice(), _ => { called.SetResult(); throw new InvalidOperationException("Discord is down"); });

        _time.Advance(TriviaGame.AnswerWindow);
        await called.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        Assert.Equal(0, game.ActiveRounds);
    }
}
