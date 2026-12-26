using Xunit;

[Collection("Console output tests")]
public sealed class AsyncCommandSourceTests
{
    [Fact]
    public async Task RunnerWaitsForIncompleteCommandWithoutChangingGame()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        TaskCompletionSource<CommandSourceResult> answer = new(
            TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<CommandSourceResult> next = new(
            TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<bool> secondRequest = new(
            TaskCreationOptions.RunContinuationsAsynchronously);
        int reads = 0;
        RecordingSource active = new((_, _, _) =>
        {
            if (Interlocked.Increment(ref reads) == 1)
            {
                return answer.Task;
            }
            secondRequest.TrySetResult(true);
            return next.Task;
        });
        RecordingSource opponent = new();
        CardInstance[] hand = fixture.Active.Hand.GetCards().ToArray();

        Task<MatchRunResult> run = Runner(fixture, active, opponent)
            .RunAsync(fixture.Game, fixture.First, fixture.Second);

        Assert.False(run.IsCompleted);
        Assert.Single(active.Requests);
        Assert.Empty(opponent.Requests);
        Assert.Equal(hand, fixture.Active.Hand.GetCards());
        Assert.Equal(GameInstance.GamePhases.Main, fixture.Game.GetCurrentPhase);
        Assert.Equal(GameInstance.GameStatus.active, fixture.Game.GetCurrentGameStatus);

        answer.SetResult(CommandSourceResult.FromCommand("advance"));
        await secondRequest.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(GameInstance.GamePhases.Combat, fixture.Game.GetCurrentPhase);
        Assert.False(run.IsCompleted);
        next.SetResult(CommandSourceResult.Quit());

        Assert.Equal(MatchRunOutcome.Interrupted, (await run).Outcome);
        Assert.Empty(opponent.Requests);
    }

    [Fact]
    public async Task CancellationWhileWaitingStopsMatchWithoutAnotherRequest()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        using CancellationTokenSource cancellation = new();
        TaskCompletionSource<CommandSourceResult> answer = new(
            TaskCreationOptions.RunContinuationsAsynchronously);
        RecordingSource active = new((_, _, token) =>
        {
            token.Register(() => answer.TrySetCanceled(token));
            return answer.Task;
        });
        RecordingSource opponent = new();

        Task<MatchRunResult> run = Runner(fixture, active, opponent)
            .RunAsync(fixture.Game, fixture.First, fixture.Second, cancellation.Token);
        Assert.False(run.IsCompleted);
        Assert.Single(active.Requests);
        cancellation.Cancel();

        Assert.Equal(new MatchRunResult(MatchRunOutcome.Interrupted,
            "Match was cancelled."), await run);
        Assert.Single(active.Requests);
        Assert.Empty(opponent.Requests);
        Assert.Equal(GameInstance.GamePhases.Main, fixture.Game.GetCurrentPhase);
    }

    [Fact]
    public async Task PreCancelledTokenDoesNotRequestACommand()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        using CancellationTokenSource cancellation = new();
        cancellation.Cancel();
        RecordingSource active = new((_, _, token) =>
        {
            token.ThrowIfCancellationRequested();
            return Task.FromResult(CommandSourceResult.Quit());
        });
        RecordingSource opponent = new();

        MatchRunResult result = await Runner(fixture, active, opponent)
            .RunAsync(fixture.Game, fixture.First, fixture.Second, cancellation.Token);

        Assert.Equal(MatchRunOutcome.Interrupted, result.Outcome);
        Assert.Empty(active.Requests);
        Assert.Empty(opponent.Requests);
    }

    [Fact]
    public async Task ConsoleReadCancellationIsNotReportedAsEofOrQuit()
    {
        using CancellationTokenSource cancellation = new();
        using BlockingReader input = new();
        using StringWriter output = new();
        ConsolePlayerCommandSource source = new(input, output);

        Task<CommandSourceResult> read = source.GetCommandAsync(
            "Observation", "Prompt", cancellation.Token);
        Assert.False(read.IsCompleted);
        Assert.Equal(cancellation.Token, input.ReceivedToken);
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => read);
        Assert.Contains("Observation", output.ToString());
        Assert.Contains("Prompt", output.ToString());
    }

    [Fact]
    public async Task AsyncDelegateReceivesOriginalTokenAndIsAwaited()
    {
        using CancellationTokenSource cancellation = new();
        TaskCompletionSource<CommandSourceResult> answer = new(
            TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken observed = default;
        DelegatePlayerCommandSource source = new((observation, prompt, token) =>
        {
            observed = token;
            Assert.Equal("state", observation);
            Assert.Equal("command?", prompt);
            return answer.Task;
        }, _ => Assert.Fail("Unexpected feedback."));

        Task<CommandSourceResult> read = source.GetCommandAsync(
            "state", "command?", cancellation.Token);
        Assert.Equal(cancellation.Token, observed);
        Assert.False(read.IsCompleted);
        answer.SetResult(CommandSourceResult.FromCommand("advance"));
        Assert.Equal(CommandSourceResult.FromCommand("advance"), await read);
    }

    [Fact]
    public async Task DisconnectDuringFirstMulliganPreservesDetailAndSkipsSecondSeat()
    {
        CliGame fixture = GameEngineCliHarness.CreateMulliganGame();
        RecordingSource first = Fixed(CommandSourceResult.Disconnected("Seat one transport closed."));
        RecordingSource second = new();

        MatchRunResult result = await new GameCliRunner(first, second)
            .RunAsync(fixture.Game, fixture.First, fixture.Second);

        Assert.Equal(new MatchRunResult(MatchRunOutcome.Disconnected,
            "Seat one transport closed."), result);
        Assert.Contains("Player 1: type keep or redraw.",
            Assert.Single(first.Requests).Prompt);
        Assert.Empty(second.Requests);
        Assert.Equal(GameInstance.GameStatus.mulligan,
            fixture.Game.GetCurrentGameStatus);
    }

    [Fact]
    public async Task DisconnectDuringBlockersDoesNotContinueCombat()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(
            GameInstance.GamePhases.Combat);
        CardInstance attacker = GameEngineCliHarness.InPlay(
            fixture, fixture.Active, BiomeType.Plains);
        Assert.True(fixture.Game.DeclareAttackers(fixture.Active,
            new List<CardInstance> { attacker }));
        RecordingSource active = new();
        RecordingSource defender = Fixed(CommandSourceResult.Disconnected("Defender left."));

        MatchRunResult result = await Runner(fixture, active, defender)
            .RunAsync(fixture.Game, fixture.First, fixture.Second);

        Assert.Equal(new MatchRunResult(MatchRunOutcome.Disconnected,
            "Defender left."), result);
        Assert.Empty(active.Requests);
        Assert.Contains("block <attackerID>", Assert.Single(defender.Requests).Prompt);
        Assert.Equal(GameInstance.CombatStep.DeclareBlockers,
            fixture.Game.CombatState.Step);
        Assert.Empty(fixture.Game.CombatState.Blockers[attacker]);
    }

    [Fact]
    public async Task FailureDuringPendingChoiceLeavesChoiceUnresolved()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance selectable = GameEngineCliHarness.Dinosaur(
            new[] { Traits.Carnivore });
        Assert.True(fixture.Opponent.Deck.Push(selectable));
        long id = BeachedTestFixtures.NextInstanceId();
        CardInstance instant = new CardInstance(new EffectCardData(
            "Scent", TestCardIDs.FromInt((int)id), 0, -1, CardType.Instant)
        {
            AbilityKeys = new[] { "scent-on-the-wind-effect" }
        }, id);
        GameEngineCliHarness.InHand(fixture.Opponent, instant);
        Assert.True(fixture.Game.OpenResponseWindow(fixture.Opponent));
        Assert.True(fixture.Game.PlayMappedInstant(fixture.Opponent, instant));
        Assert.True(fixture.Game.PassPriority(fixture.Active));
        Assert.True(fixture.Game.PassPriority(fixture.Opponent));
        PendingCardChoice choice = Assert.IsType<PendingCardChoice>(
            fixture.Game.GetPendingCardChoice(fixture.Opponent));
        RecordingSource active = new();
        RecordingSource chooser = Fixed(CommandSourceResult.Failed("Choice channel failed."));

        MatchRunResult result = await Runner(fixture, active, chooser)
            .RunAsync(fixture.Game, fixture.First, fixture.Second);

        Assert.Equal(new MatchRunResult(MatchRunOutcome.Failed,
            "Choice channel failed."), result);
        Assert.Empty(active.Requests);
        Assert.Contains(choice.Prompt, Assert.Single(chooser.Requests).Prompt);
        Assert.Same(choice, fixture.Game.GetPendingCardChoice(fixture.Opponent));
        Assert.Equal(CardZones.Stack, instant.GetCurrentZoneName());
    }

    [Theory]
    [InlineData(CommandSourceStatus.Failed, "Read failed.", MatchRunOutcome.Failed)]
    [InlineData(CommandSourceStatus.EndOfInput, null, MatchRunOutcome.Interrupted)]
    [InlineData(CommandSourceStatus.Quit, null, MatchRunOutcome.Interrupted)]
    [InlineData(CommandSourceStatus.Disconnected, "Remote disconnected.", MatchRunOutcome.Disconnected)]
    public async Task TurnTransportStopMakesNoActionAndNeverRequestsOtherSeat(
        CommandSourceStatus status, string? detail, MatchRunOutcome expected)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance[] hand = fixture.Active.Hand.GetCards().ToArray();
        RecordingSource active = Fixed(new CommandSourceResult(status, Detail: detail));
        RecordingSource opponent = new();

        MatchRunResult result = await Runner(fixture, active, opponent)
            .RunAsync(fixture.Game, fixture.First, fixture.Second);

        Assert.Equal(expected, result.Outcome);
        if (detail != null)
        {
            Assert.Equal(detail, result.Detail);
        }
        Assert.Single(active.Requests);
        Assert.Empty(opponent.Requests);
        Assert.Equal(hand, fixture.Active.Hand.GetCards());
        Assert.Equal(GameInstance.GamePhases.Main, fixture.Game.GetCurrentPhase);
    }

    [Theory]
    [InlineData(999, null)]
    [InlineData((int)CommandSourceStatus.Command, null)]
    [InlineData((int)CommandSourceStatus.Command, "  ")]
    public async Task UnknownStatusOrBlankCommandFailsWithoutChangingGame(
        int status, string? command)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        RecordingSource active = Fixed(new CommandSourceResult(
            (CommandSourceStatus)status, command));
        RecordingSource opponent = new();

        MatchRunResult result = await Runner(fixture, active, opponent)
            .RunAsync(fixture.Game, fixture.First, fixture.Second);

        Assert.Equal(MatchRunOutcome.Failed, result.Outcome);
        Assert.Contains(status == 999 ? "unknown status" : "empty command",
            result.Detail, StringComparison.OrdinalIgnoreCase);
        Assert.Single(active.Requests);
        Assert.Empty(opponent.Requests);
        Assert.Equal(GameInstance.GamePhases.Main, fixture.Game.GetCurrentPhase);
    }

    [Fact]
    public async Task RejectedResponseCommandFeedsBackOnlyToPrioritySeat()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        Assert.True(fixture.Game.OpenResponseWindow(fixture.Opponent));
        RecordingSource active = new();
        int reads = 0;
        RecordingSource priority = new((_, _, _) => Task.FromResult(
            ++reads == 1 ? CommandSourceResult.FromCommand("instant nope")
                : CommandSourceResult.Quit()));

        MatchRunResult result = await Runner(fixture, active, priority)
            .RunAsync(fixture.Game, fixture.First, fixture.Second);

        Assert.Equal(MatchRunOutcome.Interrupted, result.Outcome);
        Assert.Empty(active.Requests);
        Assert.Empty(active.Feedback);
        Assert.Equal(new[] { "Enter a valid Instant instance ID." }, priority.Feedback);
        Assert.Equal(2, priority.Requests.Count);
        Assert.Same(fixture.Opponent, fixture.Game.GetPriorityPlayer());
    }

    private static GameCliRunner Runner(
        CliGame fixture, RecordingSource active, RecordingSource opponent) =>
        fixture.Active == fixture.First
            ? new GameCliRunner(active, opponent)
            : new GameCliRunner(opponent, active);

    private static RecordingSource Fixed(CommandSourceResult result) =>
        new((_, _, _) => Task.FromResult(result));

    private sealed class RecordingSource : IPlayerCommandSource
    {
        public Func<string, string, CancellationToken, Task<CommandSourceResult>>? Next { get; set; }
        public List<(string Observation, string Prompt)> Requests { get; } = new();
        public List<string> Feedback { get; } = new();

        public RecordingSource(
            Func<string, string, CancellationToken, Task<CommandSourceResult>>? next = null)
        {
            Next = next;
        }

        public Task<CommandSourceResult> GetCommandAsync(
            string observation, string prompt, CancellationToken cancellationToken)
        {
            Requests.Add((observation, prompt));
            return Next?.Invoke(observation, prompt, cancellationToken)
                ?? Task.FromResult(CommandSourceResult.EndOfInput());
        }

        public void ReceiveFeedback(string message) => Feedback.Add(message);
    }

    private sealed class BlockingReader : TextReader
    {
        private readonly TaskCompletionSource<string?> _input = new(
            TaskCreationOptions.RunContinuationsAsynchronously);
        public CancellationToken ReceivedToken { get; private set; }

        public override ValueTask<string?> ReadLineAsync(
            CancellationToken cancellationToken)
        {
            ReceivedToken = cancellationToken;
            cancellationToken.Register(() => _input.TrySetCanceled(cancellationToken));
            return new ValueTask<string?>(_input.Task);
        }
    }
}
