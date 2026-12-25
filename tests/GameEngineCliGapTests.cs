using Xunit;

[Collection("Console output tests")]
public sealed class GameEngineCliGapTests
{
    [Theory]
    [InlineData("biomass", "Usage: biomass <instanceID>")]
    [InlineData("tap", "Usage: tap <instanceID>")]
    [InlineData("play 1", "Usage: play <instanceID> <biome> [targetID]")]
    [InlineData("play-biomass 1", "Usage: play-biomass <instanceID> <biome> [targetID]")]
    [InlineData("unearthed 1", "Usage: unearthed <instanceID> <biome> [targetID]")]
    [InlineData("migrate 1", "Usage: migrate <instanceID> <biome>")]
    [InlineData("adapt 1", "Usage: adapt <adaptationID> <hostID>")]
    [InlineData("phenomenon", "Usage: phenomenon <instanceID>")]
    [InlineData("attack", "Usage: attack")]
    public void MissingCommandArgumentsShowUsageWithoutChangingGame(
        string command, string expectedUsage)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance[] originalHand = fixture.Active.Hand.GetCards().ToArray();

        string output = GameEngineCliHarness.RunMatch(fixture, command, "quit");

        Assert.Contains(expectedUsage, output);
        Assert.Equal(originalHand, fixture.Active.Hand.GetCards());
        Assert.Equal(GameInstance.GamePhases.Main, fixture.Game.GetCurrentPhase);
        Assert.Empty(fixture.Game.Board.GetCardsInPlay());
    }

    [Fact]
    public void MainPromptListsTapMigrateAndAttackCommands()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();

        string output = GameEngineCliHarness.RunMatch(fixture, "quit");
        string prompt = Assert.Single(output.Split('\n'),
            line => line.Contains("Type advance,", StringComparison.Ordinal));

        Assert.Contains("tap <instanceID>", prompt);
        Assert.Contains("migrate <instanceID> <biome>", prompt);
        Assert.Contains("attack <attackerID> [attackerID ...]", prompt);
        Assert.Contains("use repair <sourceID> <targetID>", prompt);
        Assert.Contains("use runner <sourceID> <biome>", prompt);
        Assert.Contains("use scavenge <sourceID> <tarpitsCardID>", prompt);
    }

    [Fact]
    public void UntappedFaceDownBiomassRowEntryDisplaysItsActualProduction()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance card = GameEngineCliHarness.InHand(fixture.Active,
            GameEngineCliHarness.Dinosaur());
        Assert.True(fixture.Active.AddCardToBiomass(card));

        string output = GameEngineCliHarness.RunMatch(fixture, "quit");

        Assert.Contains($"ID {card.GetInstanceID()} | production 1 | untapped | face-down", output);
    }

    [Fact]
    public void InvalidResponseCommandDoesNotChangePriorityOrResolveTheEffect()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CountingEffect effect = new CountingEffect(fixture.Active);
        Assert.True(fixture.Game.AddPendingEffect(effect, fixture.Active));
        PlayerState priorityBefore = fixture.Game.GetPriorityPlayer()!;
        ScriptedCliInput input = new ScriptedCliInput(
            () => "invalid-response",
            () =>
            {
                Assert.Same(priorityBefore, fixture.Game.GetPriorityPlayer());
                Assert.True(fixture.Game.HasPendingEffects());
                Assert.Equal(0, effect.Count);
                return "quit";
            });

        string output = GameEngineCliHarness.Capture(input, () =>
            GameEngineCliHarness.RunMatchWithInput(fixture));

        Assert.Contains("Unknown response command.", output);
        Assert.Equal(0, effect.Count);
    }

    [Fact]
    public void CleanupCanDiscardRepeatedlyUntilExactlyNineCardsRemain()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        EnterCleanup(fixture);
        CardInstance[] extras = Enumerable.Range(0, 4)
            .Select(_ => GameEngineCliHarness.InHand(
                fixture.Active, GameEngineCliHarness.Dinosaur()))
            .ToArray();
        Assert.Equal(11, fixture.Active.Hand.Size());

        string output = GameEngineCliHarness.RunMatch(fixture,
            $"discard {extras[0].GetInstanceID()}",
            "advance",
            $"discard {extras[1].GetInstanceID()}",
            "advance", "quit");

        Assert.Contains("Discard down to nine cards before advancing.", output);
        Assert.Equal(9, fixture.Active.Hand.Size());
        Assert.Contains(extras[0], fixture.Active.Tarpits.GetCards());
        Assert.Contains(extras[1], fixture.Active.Tarpits.GetCards());
        Assert.True(fixture.Active.Hand.Contains(extras[2]));
        Assert.True(fixture.Active.Hand.Contains(extras[3]));
        Assert.Same(fixture.Opponent, fixture.Game.GetActivePlayer());
    }

    [Fact]
    public void UnblockedAttackThatEndsGamePrintsWinner()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);
        CardInstance attacker = GameEngineCliHarness.InPlay(
            fixture, fixture.Active, BiomeType.Plains);
        Assert.True(fixture.Opponent.SetHealth(attacker.GetCurrentAttack()));

        string output = GameEngineCliHarness.RunMatch(fixture,
            $"attack {attacker.GetInstanceID()}", "block-done", "resolve");

        Assert.Equal(GameInstance.GameStatus.won, fixture.Game.GetCurrentGameStatus);
        Assert.Same(fixture.Active, fixture.Game.GetWinningPlayer());
        Assert.Contains(fixture.Active == fixture.First ? "Player 1 wins." : "Player 2 wins.", output);
    }

    [Fact]
    public void NonDinosaurAndUnownedIdsCannotMigrateOrAttack()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance phenomenon = GameEngineCliHarness.InHand(
            fixture.Active, GameEngineCliHarness.Effect(CardType.Phenomenon));
        Assert.True(fixture.Game.PlayCard(
            fixture.Active, phenomenon, BiomeType.None));
        CardInstance opponentCard = GameEngineCliHarness.InPlay(
            fixture, fixture.Opponent, BiomeType.Plains);

        string migrationOutput = GameEngineCliHarness.RunMatch(fixture,
            $"migrate {phenomenon.GetInstanceID()} Wetlands",
            $"migrate {opponentCard.GetInstanceID()} Wetlands", "quit");

        Assert.Contains("That ID is not one of your dinosaurs in play.", migrationOutput);
        Assert.Equal(BiomeType.Plains, opponentCard.GetCurrentBiome());
        Assert.Same(phenomenon, fixture.Game.Board.CurrentPhenomenon);

        Assert.True(fixture.Game.AdvancePhase());
        string attackOutput = GameEngineCliHarness.RunMatch(fixture,
            $"attack {phenomenon.GetInstanceID()}",
            $"attack {opponentCard.GetInstanceID()}", "quit");

        Assert.Contains("Every attacker ID must be one of your dinosaurs in play.", attackOutput);
        Assert.Empty(fixture.Game.CombatState.Attackers);
        Assert.Equal(GameInstance.CombatStep.DeclareAttackers, fixture.Game.CombatState.Step);
    }

    [Fact]
    public void BlockCommandRejectsInPlayAttackerThatWasNotDeclared()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);
        CardInstance declared = GameEngineCliHarness.InPlay(
            fixture, fixture.Active, BiomeType.Plains);
        CardInstance undeclared = GameEngineCliHarness.InPlay(
            fixture, fixture.Active, BiomeType.Plains);
        CardInstance blocker = GameEngineCliHarness.InPlay(
            fixture, fixture.Opponent, BiomeType.Plains);

        string output = GameEngineCliHarness.RunMatch(fixture,
            $"attack {declared.GetInstanceID()}",
            $"block {undeclared.GetInstanceID()} {blocker.GetInstanceID()}", "quit");

        Assert.Contains("That block was rejected.", output);
        Assert.Empty(fixture.Game.CombatState.Blockers[declared]);
        Assert.Equal(GameInstance.CombatStep.DeclareBlockers, fixture.Game.CombatState.Step);
        Assert.False(blocker.IsTapped());
    }

    [Fact]
    public void EndOfInputLeavesBlockerAndPriorityPromptsWithoutAdvancing()
    {
        CliGame blockers = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);
        Assert.True(blockers.Game.DeclareAttackers(
            blockers.Active, new List<CardInstance>()));
        GameEngineCliHarness.RunMatch(blockers);
        Assert.Equal(GameInstance.CombatStep.DeclareBlockers, blockers.Game.CombatState.Step);

        CliGame priority = GameEngineCliHarness.CreateGame();
        Assert.True(priority.Game.OpenResponseWindow(priority.Active));
        GameEngineCliHarness.RunMatch(priority);
        Assert.True(priority.Game.IsResponseWindowOpen());
        Assert.Same(priority.Active, priority.Game.GetPriorityPlayer());
    }

    private static void EnterCleanup(CliGame fixture)
    {
        Assert.True(fixture.Game.AdvancePhase());
        Assert.True(fixture.Game.DeclareAttackers(
            fixture.Active, new List<CardInstance>()));
        Assert.True(fixture.Game.FinishBlockerDeclaration());
        Assert.True(fixture.Game.ResolveCombat());
        Assert.True(fixture.Game.AdvancePhase());
        Assert.True(fixture.Game.AdvancePhase());
    }

    private sealed class CountingEffect : PendingEffect
    {
        public CountingEffect(PlayerState controller) : base(null, controller)
        {
        }

        public int Count { get; private set; }

        public override bool Resolve(GameInstance game)
        {
            Count++;
            return true;
        }
    }
}
