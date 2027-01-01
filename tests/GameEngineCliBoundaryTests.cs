using Xunit;

[Collection("Console output tests")]
public sealed class GameEngineCliBoundaryTests
{
    [Fact]
    public void RespondCommandOpensMainPriorityAndIsRejectedInCombat()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();

        string output = GameEngineCliHarness.RunMatch(fixture, "respond", "pass", "pass", "advance", "pass", "pass", "respond", "quit");

        Assert.Contains("Main. Type advance, respond,", output);
        Assert.Contains("response priority:", output);
        Assert.Contains("A response window cannot be opened now.", output);
        Assert.Equal(GameInstance.GamePhases.Combat, fixture.Game.GetCurrentPhase);
        Assert.False(fixture.Game.IsResponseWindowOpen());
    }
    [Fact]
    public void PlayBiomassCommandReplaysEligibleOlderCardAndRejectsUnknownId()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance replay = PrepareOldDoubleBiomass(fixture, Keywords.DoubleBiomass);

        string output = GameEngineCliHarness.RunMatch(fixture, "play-biomass 999999999 Plains", $"play-biomass {replay.GetInstanceID()} Plains", "quit");

        Assert.Contains("That ID is not in your Biomass row.", output);
        Assert.False(fixture.Active.Biomass.Contains(replay));
        Assert.True(fixture.Game.Board.IsCardInPlay(replay));
        Assert.Equal(BiomeType.Plains, replay.GetCurrentBiome());
        Assert.True(fixture.Game.IsResponseWindowOpen());
        Assert.False(fixture.Game.HasPendingEffects());
        Assert.Same(fixture.Opponent, fixture.Game.GetPriorityPlayer());
    }
    [Fact]
    public void PlayBiomassSwallowWholeSelectsTargetAfterEntry()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance replay = PrepareOldDoubleBiomass(fixture, Keywords.DoubleBiomass, Keywords.SwallowWhole);
        CardInstance victim = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);
        Assert.True(fixture.Active.AddBiomass(2));

        string output = GameEngineCliHarness.RunMatch(fixture, $"play-biomass {replay.GetInstanceID()} Plains {victim.GetInstanceID()}", $"play-biomass {replay.GetInstanceID()} Plains", $"choose {victim.GetInstanceID()}", "pass", "pass", "quit");

        Assert.Contains("Swallow Whole and Intimidate targets are chosen after play. Omit targetID.", output);
        Assert.True(fixture.Game.Board.IsCardInPlay(replay));
        Assert.Equal(CardZones.Tarpits, victim.GetCurrentZoneName());
        Assert.Equal(2, fixture.Active.GetCurrentBiomass());
    }
    [Fact]
    public void FreshlyPlacedDoubleBiomassCannotReplayAndKeepsItsZoneAndResource()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance card = GameEngineCliHarness.InHand(fixture.Active, GameEngineCliHarness.Dinosaur(keywords: new[] { Keywords.DoubleBiomass }));
        Assert.True(fixture.Active.AddCardToBiomass(card));
        Assert.True(fixture.Active.AddBiomass(2));

        string output = GameEngineCliHarness.RunMatch(fixture, $"play-biomass {card.GetInstanceID()} Plains", "quit");

        Assert.Contains("Card play was rejected.", output);
        Assert.True(fixture.Active.Biomass.Contains(card));
        Assert.Equal(CardZones.Biomass, card.GetCurrentZoneName());
        Assert.Equal(2, fixture.Active.GetCurrentBiomass());
    }
    [Fact]
    public void UnearthedCommandRequiresOwnedTarpitsCardWithKeyword()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance source = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains, keywords: new[] { Keywords.Unearthed });
        CardInstance ordinary = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        Assert.True(fixture.Game.Board.SendCardToTarpits(source));
        Assert.True(fixture.Game.Board.SendCardToTarpits(ordinary));
        Assert.True(fixture.Active.AddBiomass(4));

        string output = GameEngineCliHarness.RunMatch(fixture, "unearthed 999999999 Plains", $"unearthed {ordinary.GetInstanceID()} Plains", $"unearthed {source.GetInstanceID()} Plains", "quit");

        Assert.Contains("That ID is not in your Tarpits.", output);
        Assert.Contains("Unearthed play was rejected.", output);
        Assert.True(fixture.Active.Tarpits.Contains(ordinary));
        Assert.True(fixture.Game.Board.IsCardInPlay(source));
        Assert.False(fixture.Active.Tarpits.Contains(source));
        Assert.Equal(2, fixture.Active.GetCurrentBiomass());
    }
    [Fact]
    public void UnearthedSwallowWholeSelectsTargetAfterEntry()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance source = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains, keywords: new[] { Keywords.Unearthed, Keywords.SwallowWhole });
        CardInstance victim = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);
        Assert.True(fixture.Game.Board.SendCardToTarpits(source));
        Assert.True(fixture.Active.AddBiomass(2));

        string output = GameEngineCliHarness.RunMatch(fixture, $"unearthed {source.GetInstanceID()} Plains {victim.GetInstanceID()}", $"unearthed {source.GetInstanceID()} Plains", $"choose {victim.GetInstanceID()}", "pass", "pass", "quit");

        Assert.Contains("Swallow Whole and Intimidate targets are chosen after play. Omit targetID.", output);
        Assert.True(fixture.Game.Board.IsCardInPlay(source));
        Assert.Equal(CardZones.Tarpits, victim.GetCurrentZoneName());
        Assert.Equal(0, fixture.Active.GetCurrentBiomass());
    }
    [Fact]
    public void WrongAttackerOrWrongControllerBlockIsRejectedWithoutClosingDeclaration()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);
        CardInstance attacker = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        CardInstance friendly = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains);
        CardInstance blocker = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);

        string output = GameEngineCliHarness.RunMatch(fixture, $"attack {attacker.GetInstanceID()}", "pass", "pass", $"block {friendly.GetInstanceID()} {blocker.GetInstanceID()}", $"block {attacker.GetInstanceID()} {friendly.GetInstanceID()}", "quit");

        Assert.Contains("That block or optional ability choice was rejected.", output);
        Assert.Contains("That blocker ID is not one of your dinosaurs in play.", output);
        Assert.Empty(fixture.Game.CombatState.Blockers[attacker]);
        Assert.Equal(GameInstance.CombatStep.DeclareBlockers, fixture.Game.CombatState.Step);
    }
    [Fact]
    public void DefenderCanClearRejectedLoneBlockerAndFinishUnblocked()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);
        CardInstance attacker = GameEngineCliHarness.InPlay(fixture, fixture.Active, BiomeType.Plains, keywords: new[] { Keywords.Fearsome });
        CardInstance blocker = GameEngineCliHarness.InPlay(fixture, fixture.Opponent, BiomeType.Plains);

        string output = GameEngineCliHarness.RunMatch(fixture, $"attack {attacker.GetInstanceID()}", "pass", "pass", $"block {attacker.GetInstanceID()} {blocker.GetInstanceID()}", "block-done", "quit");

        Assert.Contains($"    Proposed blocker: ID {blocker.GetInstanceID()} | {blocker.GetCardName()}{Environment.NewLine}    Blockers: none assigned", output);
        Assert.Contains("Type block-clear to choose again.", output);
        Assert.Equal(GameInstance.CombatStep.DeclareBlockers, fixture.Game.CombatState.Step);
        Assert.Same(blocker, Assert.Single(fixture.Game.CombatState.ProposedBlocks).Blocker);
        Assert.Empty(fixture.Game.CombatState.Blockers[attacker]);
        Assert.False(blocker.IsTapped());

        string retryOutput = GameEngineCliHarness.RunMatch(fixture, "BLOCK-CLEAR", "block-done", "quit");

        Assert.DoesNotContain("Block choices could not be cleared.", retryOutput);
        Assert.Empty(fixture.Game.CombatState.ProposedBlocks);
        Assert.Empty(fixture.Game.CombatState.Blockers[attacker]);
        Assert.False(blocker.IsTapped());
        Assert.Equal(GameInstance.CombatStep.Damage, fixture.Game.CombatState.Step);
        Assert.Same(fixture.Active, fixture.Game.GetPriorityPlayer());
    }
    [Fact]
    public void CleanupRequiresDiscardThenAdvancesAfterHandHasNineCards()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        EnterCleanup(fixture);
        CardInstance first = GameEngineCliHarness.InHand(fixture.Active, GameEngineCliHarness.Dinosaur());
        CardInstance second = GameEngineCliHarness.InHand(fixture.Active, GameEngineCliHarness.Dinosaur());
        Assert.Equal(10, fixture.Active.Hand.Size());

        string output = GameEngineCliHarness.RunMatch(fixture, "advance", "discard 999999999", $"discard {second.GetInstanceID()}", "advance", "quit");

        Assert.Contains("Use discard <instanceID> until you have nine cards", output);
        Assert.Contains("Discard down to nine cards before advancing.", output);
        Assert.Contains("That instance ID is not in your hand.", output);
        Assert.Equal(CardZones.Tarpits, second.GetCurrentZoneName());
        Assert.Contains(second, fixture.Active.Tarpits.GetCards());
        Assert.True(fixture.Active.Hand.Contains(first));
        Assert.Equal(9, fixture.Active.Hand.Size());
        Assert.Equal(GameInstance.GamePhases.Untap, fixture.Game.GetCurrentPhase);
        Assert.Same(fixture.Opponent, fixture.Game.GetActivePlayer());
    }
    [Fact]
    public void DiscardCommandRejectsOutsideCleanupOrWhenHandIsNotOverNine()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CardInstance card = fixture.Active.Hand.GetCards()[0];

        string mainOutput = GameEngineCliHarness.RunMatch(fixture, $"discard {card.GetInstanceID()}", "quit");
        Assert.Contains("You can discard only during Cleanup", mainOutput);
        Assert.True(fixture.Active.Hand.Contains(card));

        EnterCleanup(fixture);
        string cleanupOutput = GameEngineCliHarness.RunMatch(fixture, $"discard {card.GetInstanceID()}", "quit");
        Assert.Contains("You can discard only during Cleanup", cleanupOutput);
        Assert.True(fixture.Active.Hand.Contains(card));
    }
    [Fact]
    public void MultiplePendingEffectsKeepResponseWindowOpenAndResolveInStackOrder()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        List<string> resolutionOrder = new List<string>();
        RecordingEffect lower = new RecordingEffect(fixture.Active, "lower", resolutionOrder);
        RecordingEffect upper = new RecordingEffect(fixture.Opponent, "upper", resolutionOrder);
        Assert.True(fixture.Game.AddPendingEffect(lower, fixture.Active));
        Assert.True(fixture.Game.AddPendingEffect(upper, fixture.Opponent));

        string output = GameEngineCliHarness.RunMatch(fixture, "pass", "pass", "pass", "pass", "pass", "pass", "quit");

        Assert.Contains("response priority:", output);
        Assert.Equal(new[] { "upper", "lower" }, resolutionOrder);
        Assert.False(fixture.Game.HasPendingEffects());
        Assert.False(fixture.Game.IsResponseWindowOpen());
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CompletedGamePrintsWinnerOrDraw(bool draw)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        Assert.True(fixture.Opponent.SetHealth(0));
        if (draw)
        {
            Assert.True(fixture.Active.SetHealth(0));
        }

        string output = GameEngineCliHarness.RunMatch(fixture, "advance");

        Assert.Equal(draw ? GameInstance.GameStatus.draw : GameInstance.GameStatus.won, fixture.Game.GetCurrentGameStatus);
        Assert.Contains(draw ? "The game ended in a draw." : (fixture.Active == fixture.First ? "Player 1 wins." : "Player 2 wins."), output);
    }
    [Fact]
    public void SurroundingWhitespaceOnSimpleCommandsIsHandledConsistently()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();

        string output = GameEngineCliHarness.RunMatch(fixture, " advance ", "quit");

        Assert.Contains("Unknown command.", output);
        Assert.Equal(GameInstance.GamePhases.Main, fixture.Game.GetCurrentPhase);
    }
    private static CardInstance PrepareOldDoubleBiomass(CliGame fixture, params KeywordType[] keywords)
    {
        CardInstance card = GameEngineCliHarness.InHand(fixture.Active, GameEngineCliHarness.Dinosaur(keywords: keywords));
        Assert.True(fixture.Active.AddCardToBiomass(card));
        EndTurn(fixture.Game, fixture.Active);
        AdvanceToMain(fixture.Game);
        EndTurn(fixture.Game, fixture.Opponent);
        AdvanceToMain(fixture.Game);
        Assert.Same(fixture.Active, fixture.Game.GetActivePlayer());
        Assert.True(fixture.Active.CanPlayFromBiomass(card));
        return card;
    }
    private static void EnterCleanup(CliGame fixture)
    {
        Assert.True(GameTestSetup.AdvanceToCombat(fixture.Game));
        Assert.True(fixture.Game.DeclareAttackers(fixture.Active, new List<CardInstance>()));
        GameTestSetup.CloseEmptyResponseWindow(fixture.Game);
        Assert.True(fixture.Game.FinishBlockerDeclaration());
        GameTestSetup.CloseEmptyResponseWindow(fixture.Game);
        Assert.True(fixture.Game.ResolveCombat());
        Assert.True(fixture.Game.AdvancePhase());
        Assert.True(fixture.Game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Cleanup, fixture.Game.GetCurrentPhase);
    }
    private static void AdvanceToMain(GameInstance game)
    {
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Main, game.GetCurrentPhase);
    }
    private static void EndTurn(GameInstance game, PlayerState active)
    {
        Assert.Same(active, game.GetActivePlayer());
        Assert.True(GameTestSetup.AdvanceToCombat(game));
        Assert.True(game.DeclareAttackers(active, new List<CardInstance>()));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.FinishBlockerDeclaration());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
    }

    private sealed class RecordingEffect : PendingEffect
    {
        private readonly string _name;
        private readonly List<string> _order;

        public RecordingEffect(PlayerState controller, string name, List<string> order)
            : base(null, controller)
        {
            _name = name;
            _order = order;
        }
        public override bool Resolve(GameInstance game)
        {
            _order.Add(_name);
            return true;
        }
    }
}
