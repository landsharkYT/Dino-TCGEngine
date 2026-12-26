using Xunit;

[Collection("Console output tests")]
public sealed class GameEngineAgentObservationTests
{
    [Fact]
    public async Task OpponentTarpitsCardIdentityIsPublicInObservation()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance publicCard = GameEngineCliHarness.Effect(CardType.Instant);
        Assert.True(publicCard.SendToTarpits());
        Assert.True(fixture.Opponent.Tarpits.Push(publicCard));
        RecordingSource active = new RecordingSource(() => "quit");
        RecordingSource opponent = new RecordingSource();

        await RunAsync(fixture, active, opponent);

        string observation = Assert.Single(active.Requests).Observation;
        Assert.Contains("Opponent's Tarpits:", observation);
        Assert.Contains($"ID {publicCard.GetInstanceID()} | {publicCard.GetCardName()}",
            observation);
        Assert.Empty(opponent.Requests);
    }

    [Fact]
    public async Task DinosaurObservationIncludesCurrentSizeTraitsKeywordsCountersAndAttachment()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance dinosaur = GameEngineCliHarness.InPlay(
            fixture, fixture.Active, BiomeType.Plains);
        Assert.True(dinosaur.ModifyCurrentSize(2));
        Assert.True(dinosaur.AddTrait(Traits.Endotherm));
        Assert.True(dinosaur.AddKeyword(Keywords.Venomous.Name, 2));
        Assert.True(dinosaur.AddCounter(Counters.Poison.Name, 1));
        CardInstance adaptation = GameEngineCliHarness.InHand(
            fixture.Active, GameEngineCliHarness.Effect(CardType.Adaptation));
        Assert.True(fixture.Game.Board.AttachAdaptation(
            fixture.Active, dinosaur, adaptation));
        RecordingSource active = new RecordingSource(() => "quit");

        await RunAsync(fixture, active, new RecordingSource());

        string observation = Assert.Single(active.Requests).Observation;
        Assert.Contains($"ID {dinosaur.GetInstanceID()} | {dinosaur.GetCardName()}",
            observation);
        Assert.Contains($"Size: {dinosaur.GetCurrentSize()}", observation);
        Assert.Contains("Active traits:", observation);
        Assert.Contains($"      {Traits.Endotherm}", observation);
        Assert.Contains("Active keywords:", observation);
        Assert.Contains($"      {Keywords.Venomous.Name}: 2", observation);
        Assert.Contains("Counters:", observation);
        Assert.Contains($"      {Counters.Poison.Name}: 1", observation);
        Assert.Contains("Attached cards:", observation);
        Assert.Contains($"ID {adaptation.GetInstanceID()} | {adaptation.GetCardName()}",
            observation);
    }

    [Fact]
    public async Task BlockerObservationShowsAttackersAssignmentsAndCombatMarkers()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(
            GameInstance.GamePhases.Combat);
        CardInstance attacker = GameEngineCliHarness.InPlay(
            fixture, fixture.Active, BiomeType.Plains,
            keywords: new[] { Keywords.Hunter, Keywords.Puncture });
        CardInstance blocker = GameEngineCliHarness.InPlay(
            fixture, fixture.Opponent, BiomeType.Plains);
        Assert.True(fixture.Game.DeclareAttackers(
            fixture.Active, new List<CardInstance> { attacker },
            hunterTargets: new Dictionary<CardInstance, CardInstance>
            {
                [attacker] = blocker
            }));
        Assert.True(fixture.Game.DeclareBlocker(
            fixture.Opponent, attacker, blocker));
        Assert.True(fixture.Game.CombatState.PunctureAttackers.Add(attacker));
        Assert.True(fixture.Game.CombatState.MarkRemovedFromCombat(attacker));
        Assert.True(fixture.Game.CombatState.MarkRemovedFromCombat(blocker));
        RecordingSource active = new RecordingSource();
        RecordingSource opponent = new RecordingSource(() => "quit");

        await RunAsync(fixture, active, opponent);

        Assert.Empty(active.Requests);
        (string observation, string prompt) = Assert.Single(opponent.Requests);
        Assert.Contains("block <attackerID> <blockerID>", prompt);
        Assert.Contains("Step: DeclareBlockers", observation);
        Assert.Contains($"Attacker ID {attacker.GetInstanceID()} |", observation);
        Assert.Contains("Puncture is active", observation);
        Assert.Contains($"Hunter target: ID {blocker.GetInstanceID()} |", observation);
        Assert.Contains("Assigned blockers:", observation);
        Assert.Contains($"ID {blocker.GetInstanceID()} | {blocker.GetCardName()} | removed from combat",
            observation);
        Assert.Contains("Removed from combat", observation);
    }

    [Fact]
    public async Task ObservationRefreshesAfterSuccessfulBiomassPlacement()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance card = fixture.Active.Hand.GetCards()[0];
        RecordingSource active = new RecordingSource(
            () => $"biomass {card.GetInstanceID()}", () => "quit");

        await RunAsync(fixture, active, new RecordingSource());

        Assert.Equal(2, active.Requests.Count);
        Assert.Contains("Biomass row cards: 0", active.Requests[0].Observation);
        Assert.Contains($"ID {card.GetInstanceID()} | {card.GetCardName()}",
            active.Requests[0].Observation);
        Assert.Contains("Biomass row cards: 1", active.Requests[1].Observation);
        Assert.Contains($"ID {card.GetInstanceID()} | production 1 | untapped | face-down",
            active.Requests[1].Observation);
        Assert.DoesNotContain($"ID {card.GetInstanceID()} | {card.GetCardName()}",
            active.Requests[1].Observation);
        Assert.True(fixture.Active.Biomass.Contains(card));
    }

    [Fact]
    public async Task RejectedPlayAndMigrationFeedbackReachOnlyActingSource()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance aquatic = GameEngineCliHarness.InHand(
            fixture.Active, GameEngineCliHarness.Dinosaur(
                new[] { Traits.Aquatic }));
        CardInstance migrant = GameEngineCliHarness.InPlay(
            fixture, fixture.Active, BiomeType.Wetlands);
        Assert.True(fixture.Active.AddBiomass(10));
        int biomassBefore = fixture.Active.GetCurrentBiomass();
        RecordingSource active = new RecordingSource(
            () => $"play {aquatic.GetInstanceID()} Plains",
            () => $"migrate {migrant.GetInstanceID()} Scorched_Earth",
            () => "quit");
        RecordingSource opponent = new RecordingSource();

        await RunAsync(fixture, active, opponent);

        Assert.Equal(new[] { "Dinosaur play was rejected.", "Migration was rejected." },
            active.Feedback);
        Assert.Empty(opponent.Feedback);
        Assert.Empty(opponent.Requests);
        Assert.True(fixture.Active.Hand.Contains(aquatic));
        Assert.Equal(CardZones.Hand, aquatic.GetCurrentZoneName());
        Assert.Equal(BiomeType.Wetlands, migrant.GetCurrentBiome());
        Assert.Equal(biomassBefore, fixture.Active.GetCurrentBiomass());
    }

    [Fact]
    public async Task RejectedAttackFeedbackReachOnlyActingSource()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(
            GameInstance.GamePhases.Combat);
        CardInstance attacker = GameEngineCliHarness.InPlay(
            fixture, fixture.Active, BiomeType.Plains);
        Assert.True(attacker.TapCard());
        RecordingSource active = new RecordingSource(
            () => $"attack {attacker.GetInstanceID()}", () => "quit");
        RecordingSource opponent = new RecordingSource();

        await RunAsync(fixture, active, opponent);

        Assert.Equal(new[] { "Attacker declaration or an ability target was rejected." },
            active.Feedback);
        Assert.Empty(opponent.Feedback);
        Assert.Empty(opponent.Requests);
        Assert.Empty(fixture.Game.CombatState.Attackers);
        Assert.Equal(GameInstance.CombatStep.DeclareAttackers,
            fixture.Game.CombatState.Step);
        Assert.True(attacker.IsTapped());
    }

    [Fact]
    public async Task RejectedActivatedAbilityFeedbackReachOnlyActingSource()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance dinosaur = GameEngineCliHarness.InPlay(
            fixture, fixture.Active, BiomeType.Plains);
        Assert.True(dinosaur.ApplyArmorDamage(1));
        RecordingSource active = new RecordingSource(
            () => $"use repair {dinosaur.GetInstanceID()} {dinosaur.GetInstanceID()}",
            () => "quit");
        RecordingSource opponent = new RecordingSource();
        int defenseBefore = dinosaur.GetCurrentDefense();

        await RunAsync(fixture, active, opponent);

        Assert.Equal(new[] { "Repair was rejected." }, active.Feedback);
        Assert.Empty(opponent.Feedback);
        Assert.Empty(opponent.Requests);
        Assert.Equal(defenseBefore, dinosaur.GetCurrentDefense());
        Assert.False(dinosaur.IsTapped());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("quit")]
    public async Task InjectedSourceExitStopsRunnerWithoutAskingOtherPlayer(string? command)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance[] handBefore = fixture.Active.Hand.GetCards().ToArray();
        RecordingSource active = new RecordingSource(() => command);
        RecordingSource opponent = new RecordingSource();

        MatchRunResult result = await RunAsync(fixture, active, opponent);

        string expectedDetail = "Input ended during the turn.";
        if (command == "quit")
        {
            expectedDetail = "Player quit during the turn.";
        }
        Assert.Equal(new MatchRunResult(MatchRunOutcome.Interrupted, expectedDetail), result);
        Assert.Single(active.Requests);
        Assert.Empty(opponent.Requests);
        Assert.Empty(active.Feedback);
        Assert.Empty(opponent.Feedback);
        Assert.Equal(handBefore, fixture.Active.Hand.GetCards());
        Assert.Equal(GameInstance.GamePhases.Main, fixture.Game.GetCurrentPhase);
        Assert.Equal(GameInstance.GameStatus.active,
            fixture.Game.GetCurrentGameStatus);
    }

    [Fact]
    public async Task TerminalResultStopsInjectedSourcesAndIsReturnedByGameEngine()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(
            GameInstance.GamePhases.Combat);
        CardInstance attacker = GameEngineCliHarness.InPlay(
            fixture, fixture.Active, BiomeType.Plains);
        Assert.True(fixture.Opponent.SetHealth(attacker.GetCurrentAttack()));
        RecordingSource active = new RecordingSource(
            () => $"attack {attacker.GetInstanceID()}",
            () => "resolve",
            () => throw new Xunit.Sdk.XunitException("Requested a command after game end."));
        RecordingSource opponent = new RecordingSource(
            () => "block-done",
            () => throw new Xunit.Sdk.XunitException("Requested a command after game end."));
        MatchRunResult? result = null;
        string output = await GameEngineCliHarness.CaptureAsync(new StringReader(""), async () =>
        {
            result = await RunAsync(fixture, active, opponent);
        });

        Assert.Equal(GameInstance.GameStatus.won,
            fixture.Game.GetCurrentGameStatus);
        Assert.Same(fixture.Active, fixture.Game.GetWinningPlayer());
        Assert.Equal(2, active.Requests.Count);
        Assert.Single(opponent.Requests);
        Assert.Empty(active.Feedback);
        Assert.Empty(opponent.Feedback);
        MatchRunOutcome expected = MatchRunOutcome.PlayerOneWon;
        if (fixture.Active == fixture.Second)
        {
            expected = MatchRunOutcome.PlayerTwoWon;
        }
        Assert.Equal(new MatchRunResult(expected), result);
        Assert.Empty(output);
    }

    private static Task<MatchRunResult> RunAsync(
        CliGame fixture, RecordingSource active, RecordingSource opponent)
    {
        GameEngine engine = fixture.Active == fixture.First
            ? new GameEngine(active, opponent)
            : new GameEngine(opponent, active);
        return engine.RunInteractiveMatchAsync(fixture.Game, fixture.First, fixture.Second);
    }

    private sealed class RecordingSource : IPlayerCommandSource
    {
        private readonly Queue<Func<string?>> _commands;
        public List<(string Observation, string Prompt)> Requests { get; } = new();
        public List<string> Feedback { get; } = new();

        public RecordingSource(params Func<string?>[] commands)
        {
            _commands = new Queue<Func<string?>>(commands);
        }

        public Task<CommandSourceResult> GetCommandAsync(string observation, string prompt, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Requests.Add((observation, prompt));
            if (_commands.TryDequeue(out Func<string?>? command))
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
