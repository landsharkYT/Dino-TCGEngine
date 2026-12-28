using Xunit;

[Collection("Console output tests")]
public sealed class GameEngineCommandSourceTests
{
    [Fact]
    public async Task OpeningDecisionsAndBottomCardFeedbackGoToTheCorrectSeat()
    {
        CliGame fixture = GameEngineCliHarness.CreateMulliganGame();
        CardInstance secondCard = fixture.Second.Hand.GetCards()[0];
        CardInstance? bottomCard = null;
        RecordingCommandSource first = new RecordingCommandSource(() => "unsure", () => "redraw", () => "not-an-id", () =>
        {
            bottomCard = fixture.First.Hand.GetCards()[0];
            return bottomCard.GetInstanceID().ToString();
        });
        RecordingCommandSource second = new RecordingCommandSource(() => "keep");

        await new GameEngine(first, second).RunInteractiveMatchAsync(fixture.Game, fixture.First, fixture.Second);

        Assert.Equal(GameInstance.GameStatus.active, fixture.Game.GetCurrentGameStatus);
        Assert.Equal(new[] { "Enter keep or redraw.", "Enter a valid instance ID." }, first.Feedback);
        Assert.Empty(second.Feedback);
        Assert.Contains("Player 1: type keep or redraw.", first.Requests[0].Prompt);
        Assert.Contains("Player 1: enter the instance ID", first.Requests[3].Prompt);
        Assert.NotNull(bottomCard);
        Assert.Contains($"ID {bottomCard.GetInstanceID()} |", first.Requests[3].Observation);
        Assert.DoesNotContain($"ID {secondCard.GetInstanceID()} |", first.Requests[3].Observation);
        Assert.Same(bottomCard, fixture.First.Deck.GetCards()[0]);
        Assert.Contains("Player 2: type keep or redraw.", second.Requests[0].Prompt);
        Assert.Contains($"ID {secondCard.GetInstanceID()} |", second.Requests[0].Observation);
    }
    [Fact]
    public async Task PriorityMainAndBlockerCommandsReturnFeedbackToTheirDecisionMakers()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);
        Assert.True(fixture.Game.OpenResponseWindow(fixture.Opponent));
        CardInstance activeCard = fixture.Active.Hand.GetCards()[0];
        CardInstance opponentCard = fixture.Opponent.Hand.GetCards()[0];
        RecordingCommandSource active = new RecordingCommandSource(() => "pass", () => "resolve", () => "attack none", () => "pass", () => "pass", () => "resolve", () => "quit");
        RecordingCommandSource opponent = new RecordingCommandSource(() => "instant invalid", () => "pass", () => "pass", () => "block invalid", () => "block-done", () => "pass");

        await CreateEngine(fixture, active, opponent).RunInteractiveMatchAsync(fixture.Game, fixture.First, fixture.Second);

        Assert.Equal(new[] { "Combat is not ready to resolve." }, active.Feedback);
        Assert.Equal(2, opponent.Feedback.Count);
        Assert.Equal("Enter a valid Instant instance ID.", opponent.Feedback[0]);
        Assert.StartsWith("Usage: block", opponent.Feedback[1]);
        Assert.Contains("response priority:", opponent.Requests[0].Prompt);
        Assert.Contains("Type advance,", active.Requests[1].Prompt);
        Assert.Contains("response priority:", opponent.Requests[2].Prompt);
        Assert.Contains("block-done", opponent.Requests[3].Prompt);
        Assert.Contains($"ID {activeCard.GetInstanceID()} |", active.Requests[1].Observation);
        Assert.DoesNotContain($"ID {opponentCard.GetInstanceID()} |", active.Requests[1].Observation);
        Assert.Contains($"ID {opponentCard.GetInstanceID()} |", opponent.Requests[3].Observation);
        Assert.DoesNotContain($"ID {activeCard.GetInstanceID()} |", opponent.Requests[3].Observation);
        Assert.Equal(GameInstance.CombatStep.None, fixture.Game.CombatState.Step);
    }
    [Fact]
    public async Task PendingChoicePromptAndFeedbackGoOnlyToTheChoiceController()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance selectable = GameEngineCliHarness.Dinosaur(new[] { Traits.Carnivore });
        CardInstance visible = GameEngineCliHarness.Dinosaur();
        Assert.True(fixture.Opponent.Deck.Push(selectable));
        Assert.True(fixture.Opponent.Deck.Push(visible));
        long id = BeachedTestFixtures.NextInstanceId();
        CardInstance instant = new CardInstance(new EffectCardData("Scent on the Wind", TestCardIDs.FromInt((int)id), 0, -1, CardType.Instant)
        {
            AbilityKeys = new[] { "scent-on-the-wind-effect" }
        }, id);
        GameEngineCliHarness.InHand(fixture.Opponent, instant);
        Assert.True(fixture.Game.OpenResponseWindow(fixture.Opponent));
        Assert.True(fixture.Game.PlayMappedInstant(fixture.Opponent, instant));
        Assert.True(fixture.Game.PassPriority(fixture.Active));
        Assert.True(fixture.Game.PassPriority(fixture.Opponent));
        PendingCardChoice choice = Assert.IsType<PendingCardChoice>(fixture.Game.GetPendingCardChoice(fixture.Opponent));
        RecordingCommandSource active = new RecordingCommandSource();
        RecordingCommandSource opponent = new RecordingCommandSource(() => $"choose {visible.GetInstanceID()}", () => "quit");

        MatchRunResult result = await CreateEngine(fixture, active, opponent).RunInteractiveMatchAsync(fixture.Game, fixture.First, fixture.Second);

        Assert.Equal(new MatchRunResult(MatchRunOutcome.Interrupted, "Player quit during a pending card choice."), result);
        Assert.Empty(active.Requests);
        Assert.Empty(active.Feedback);
        Assert.Equal(new[] { "That card is not selectable for this choice." }, opponent.Feedback);
        string prompt = opponent.Requests[0].Prompt;
        Assert.Contains(choice.Prompt, prompt);
        Assert.Contains($"ID {selectable.GetInstanceID()} | {selectable.GetCardName()} | selectable", prompt);
        Assert.Contains($"ID {visible.GetInstanceID()} | {visible.GetCardName()} | visible only", prompt);
        Assert.Same(choice, fixture.Game.GetPendingCardChoice(fixture.Opponent));
    }
    private static GameEngine CreateEngine(CliGame fixture, IPlayerCommandSource active, IPlayerCommandSource opponent)
    {
        if (fixture.Active == fixture.First)
        {
            return new GameEngine(active, opponent);
        }
        return new GameEngine(opponent, active);
    }

    private sealed class RecordingCommandSource : IPlayerCommandSource
    {
        private readonly Queue<Func<string>> _commands;
        public List<(string Observation, string Prompt)> Requests { get; } = new();
        public List<string> Feedback { get; } = new();

        public RecordingCommandSource(params Func<string>[] commands)
        {
            _commands = new Queue<Func<string>>(commands);
        }
        public Task<CommandSourceResult> GetCommandAsync(string observation, string prompt, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Requests.Add((observation, prompt));
            if (_commands.TryDequeue(out Func<string>? command))
            {
                return Task.FromResult(GameEngineCliHarness.ToCommandSourceResult(command()));
            }
            return Task.FromResult(CommandSourceResult.EndOfInput());
        }
        public void ReceiveFeedback(string message)
        {
            Feedback.Add(message);
        }
    }
}
