using Xunit;

public sealed class MatriarchAndLockingJawsTests
{
    [Fact]
    public void MatriarchCanOnlyAttachToAFriendlyHerbivore()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance nonHerbivore = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Plains);
        CardInstance enemy = AddHerbivore(game, opponent);
        CardInstance herbivore = AddHerbivore(game, active);
        CardInstance adaptation = AdaptationAbilityTestFixtures.CreateAdaptation(AdaptationAbilityTestFixtures.NextInstanceId(), "follow-the-matriarch-effect");
        Assert.True(adaptation.SendToHand());
        Assert.True(active.Hand.Push(adaptation));

        Assert.False(game.Board.AttachAdaptation(active, nonHerbivore, adaptation));
        Assert.False(game.Board.AttachAdaptation(active, enemy, adaptation));
        Assert.True(active.Hand.Contains(adaptation));
        Assert.True(game.Board.AttachAdaptation(active, herbivore, adaptation));
    }
    [Fact]
    public void EffectDrivenMigrationDoesNotTriggerMatriarch()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out _);
        CardInstance host = AddMatriarch(game, active);
        CardInstance follower = AddHerbivore(game, active);

        Assert.True(game.CardEffects.MigrateCard(host, BiomeType.Wetlands));

        Assert.Equal(BiomeType.Wetlands, host.GetCurrentBiome());
        Assert.Equal(BiomeType.Plains, follower.GetCurrentBiome());
        Assert.False(game.HasPendingEffects());
    }
    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 0)]
    [InlineData(true, 1)]
    public void MatriarchFollowerMayDeclineOrMigrateWithOnlyTheSurcharge(bool follow, int surcharge)
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance host = AddMatriarch(game, active);
        CardInstance follower = AddHerbivore(game, active);
        AddHerbivore(game, opponent);
        AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Plains);
        if (surcharge > 0)
        {
            Assert.True(follower.AddNormalMigrationPenaltyUntilTurn(game.GetTurnCount));
        }
        Assert.True(active.AddBiomass(1 + surcharge));

        BeginFollowerChoice(game, active, host, follower);
        Assert.True(game.SubmitPendingCardChoice(active, follow ? follower : null));

        Assert.Equal(follow ? BiomeType.Wetlands : BiomeType.Plains, follower.GetCurrentBiome());
        Assert.Equal(follow ? 0 : surcharge, active.GetCurrentBiomass());
        GameTestSetup.CloseEmptyResponseWindow(game);
        if (follow)
        {
            Assert.True(active.AddBiomass(2));
            Assert.False(game.MigrateCard(active, follower, BiomeType.Plains));
            Assert.Equal(2, active.GetCurrentBiomass());
        }
    }
    [Fact]
    public void MatriarchCannotMoveAFollowerThatAlreadyMigrated()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out _);
        CardInstance host = AddMatriarch(game, active);
        CardInstance follower = AddHerbivore(game, active, BiomeType.Scorched_Earth);
        Assert.True(active.AddBiomass(2));
        Assert.True(game.MigrateCard(active, follower, BiomeType.Plains));
        GameTestSetup.CloseEmptyResponseWindow(game);

        BeginFollowerChoice(game, active, host, follower);
        Assert.True(game.SubmitPendingCardChoice(active, follower));

        Assert.Equal(BiomeType.Plains, follower.GetCurrentBiome());
        Assert.False(game.HasPendingEffects());
    }
    [Fact]
    public void MatriarchRefundsTheSurchargeWhenTheDestinationBecomesIllegal()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance host = AddMatriarch(game, active);
        CardInstance follower = AddHerbivore(game, active);
        Assert.True(follower.AddNormalMigrationPenaltyUntilTurn(game.GetTurnCount));
        Assert.True(active.AddBiomass(2));
        BeginFollowerChoice(game, active, host, follower);

        long id = AdaptationAbilityTestFixtures.NextInstanceId();
        DinoCardData data = new DinoCardData("Castoroides", TestCardIDs.FromInt((int)id), 0, 5, 2, 2, 2, -1, "castoroides", (int)TribeType.Mammals, new List<string>(), new List<KeywordType>())
        {
            AbilityKeys = new[] { "castoroides-effect" }
        };
        Assert.True(game.Board.AddCardToBoard(opponent, new CardInstance(data, id), BiomeType.Wetlands, game.GetTurnCount));
        Assert.True(game.SubmitPendingCardChoice(active, follower));

        Assert.Equal(BiomeType.Plains, follower.GetCurrentBiome());
        Assert.Equal(1, active.GetCurrentBiomass());
        Assert.False(game.HasPendingEffects());
    }
    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 2)]
    public void LockingJawsChargesForEachHitThroughTheDefendersNextTurn(bool doubleStrike, int surcharge)
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out PlayerState defender);
        KeywordType[] keywords = doubleStrike ? new[] { Keywords.Haste, Keywords.DoubleStrike } : new[] { Keywords.Haste };
        CardInstance attacker = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Plains, attack: 4, keywords: keywords);
        CardInstance blocker = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, defender, BiomeType.Plains, maxHealth: 6, attack: 0, defense: 0);
        AdaptationAbilityTestFixtures.Attach(game, active, attacker, "locking-jaws-effect");
        Assert.True(GameTestSetup.AdvanceToCombat(game));
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ProposeBlock(defender, attacker, blocker));
        Assert.True(game.CommitProposedBlocks(defender));
        GameTestSetup.CloseEmptyResponseWindow(game);

        Assert.True(game.ResolveCombat());

        Assert.Equal(2, blocker.GetCurrentHealth());
        Assert.Equal(surcharge, blocker.GetNormalMigrationPenalty(game.GetTurnCount));
        while (game.GetCurrentPhase != GameInstance.GamePhases.Untap)
        {
            Assert.True(game.AdvancePhase());
        }
        Assert.Same(defender, game.GetActivePlayer());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Main, game.GetCurrentPhase);
        Assert.Equal(surcharge, blocker.GetNormalMigrationPenalty(game.GetTurnCount));
        Assert.True(defender.AddBiomass(surcharge));
        Assert.False(game.MigrateCard(defender, blocker, BiomeType.Wetlands));
        Assert.Equal(surcharge, defender.GetCurrentBiomass());
        Assert.True(defender.AddBiomass(1));
        Assert.True(game.MigrateCard(defender, blocker, BiomeType.Wetlands));
        Assert.Equal(0, defender.GetCurrentBiomass());
        GameTestSetup.CloseEmptyResponseWindow(game);

        GameTestSetup.AdvanceEmptyTurns(game, game.GetTurnCount + 1);
        Assert.Equal(0, blocker.GetNormalMigrationPenalty(game.GetTurnCount));
    }
    [Fact]
    public void LockingJawsFromADyingBlockerLastsThroughTheAttackingPlayersNextTurn()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance attacker = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Plains);
        CardInstance blocker = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, opponent, BiomeType.Plains);
        CardInstance jaws = AdaptationAbilityTestFixtures.Attach(game, opponent, blocker, "locking-jaws-effect");
        int turn = game.GetTurnCount;
        List<(CardInstance source, CardInstance target, int damage)> hits = new() { (attacker, blocker, blocker.GetCurrentHealth()), (blocker, attacker, 1) };

        game.CombatResolver.ApplyPendingCombatDamage(hits, game.CombatState, turn, active);

        Assert.True(jaws.IsInTarpits());
        Assert.Equal(1, attacker.GetNormalMigrationPenalty(turn + 2));
        Assert.Equal(0, attacker.GetNormalMigrationPenalty(turn + 3));
        Assert.True(game.Board.SendCardToTarpits(attacker));
        Assert.Same(attacker, active.Tarpits.SearchAndRemove(card => card == attacker));
        Assert.True(game.Board.AddCardToBoard(active, attacker, BiomeType.Plains, turn));
        Assert.Equal(0, attacker.GetNormalMigrationPenalty(turn));
    }
    private static void BeginFollowerChoice(GameInstance game, PlayerState player, CardInstance host, CardInstance follower)
    {
        Assert.True(game.MigrateCard(player, host, BiomeType.Wetlands));
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);
        PendingCardChoice choice = Assert.IsType<PendingCardChoice>(game.GetPendingCardChoice(player));
        Assert.True(choice.AllowsNoSelection);
        Assert.Same(follower, Assert.Single(choice.SelectableCards));
    }
    private static CardInstance AddMatriarch(GameInstance game, PlayerState player)
    {
        CardInstance host = AddHerbivore(game, player);
        AdaptationAbilityTestFixtures.Attach(game, player, host, "follow-the-matriarch-effect");
        return host;
    }
    private static CardInstance AddHerbivore(GameInstance game, PlayerState player, BiomeType biome = BiomeType.Plains)
    {
        return AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, player, biome, traits: new[] { Traits.Herbivore });
    }
}
