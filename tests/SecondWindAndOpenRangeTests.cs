using Xunit;

public sealed class SecondWindAndOpenRangeTests
{
    [Fact]
    public void SecondWindUntapsAnAttackerDuringCleanupAndLeavesTheBlockerTapped()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddAttacker(game, active, BiomeType.Plains);
        CardInstance blocker = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, defender, BiomeType.Plains, attack: 1);
        AdaptationAbilityTestFixtures.Attach(game, active, attacker, "second-wind-effect");
        AdaptationAbilityTestFixtures.Attach(game, defender, blocker, "second-wind-effect");
        Assert.False(blocker.IsTapped());

        ResolveCombat(game, active, defender, new List<CardInstance> { attacker }, blocker);
        Assert.True(attacker.DidAttackThisTurn());
        Assert.False(blocker.DidAttackThisTurn());
        Assert.True(attacker.IsTapped());
        Assert.True(blocker.IsTapped());

        AdvanceToCleanup(game);
        Assert.Single(game.GetPendingEffectViews());
        Assert.True(attacker.IsTapped());
        Assert.False(game.AdvancePhase());
        BeachedTestFixtures.ResolveTopEffect(game);

        Assert.False(attacker.IsTapped());
        Assert.True(blocker.IsTapped());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.AdvancePhase());

        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(blocker.TapCard());
        Assert.True(GameTestSetup.AdvanceToCombat(game));
        ResolveCombat(game, defender, active, new List<CardInstance>());
        AdvanceToCleanup(game);
        Assert.False(game.HasPendingEffects());
        Assert.True(blocker.IsTapped());
    }
    [Theory]
    [InlineData(2, false)]
    [InlineData(3, true)]
    public void OpenRangeUsesDistinctDeclarationBiomesAndResetsForTheNextPlayer(int biomeCount, bool draws)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        AddOpenRange(game, defender);
        List<CardInstance> attackers = AddAttackers(game, active, biomeCount);
        Assert.True(active.DrawCards(9 - active.Hand.Size()));
        CardInstance topCard = active.Deck.Peek();

        Assert.True(game.DeclareAttackers(active, attackers));
        if (draws)
        {
            // The Tundra attacker left its declared biome before damage.
            Assert.True(game.CardEffects.MigrateCard(attackers[2], BiomeType.Wetlands));
        }
        FinishCombat(game, defender);
        AdvanceToCleanup(game);

        Assert.Equal(draws, game.HasPendingEffects());
        Assert.Equal(9, active.Hand.Size());
        if (draws)
        {
            Assert.False(game.AdvancePhase());
            BeachedTestFixtures.ResolveTopEffect(game);
            Assert.Contains(topCard, active.Hand.GetCards());
            Assert.Equal(10, active.Hand.Size());
            GameTestSetup.CloseEmptyResponseWindow(game);
            Assert.False(game.AdvancePhase());
            Assert.True(game.DiscardCard(active, topCard));
        }
        else
        {
            Assert.Same(topCard, active.Deck.Peek());
        }

        Assert.True(game.AdvancePhase());
        Assert.Same(defender, game.GetActivePlayer());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(GameTestSetup.AdvanceToCombat(game));
        int startingHand = defender.Hand.Size();
        ResolveCombat(game, defender, active, AddAttackers(game, defender, 2));
        AdvanceToCleanup(game);

        Assert.False(game.HasPendingEffects());
        Assert.Equal(startingHand, defender.Hand.Size());
    }
    [Fact]
    public void OpenRangeDrawFromEmptyDeckMakesTheOpponentWin()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        AddOpenRange(game, active);
        Assert.True(active.TryMillTopCardsToTarpits(active.Deck.Size(), out _));
        ResolveCombat(game, active, defender, AddAttackers(game, active, 3));
        AdvanceToCleanup(game);

        Assert.Equal(GameInstance.GameStatus.active, game.GetCurrentGameStatus);
        Assert.True(game.HasPendingEffects());
        BeachedTestFixtures.ResolveTopEffect(game);

        Assert.Same(defender, game.GetWinningPlayer());
        Assert.False(game.IsResponseWindowOpen());
    }
    private static void AdvanceToCleanup(GameInstance game)
    {
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.End, game.GetCurrentPhase);
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Cleanup, game.GetCurrentPhase);
    }
    private static void ResolveCombat(GameInstance game, PlayerState active, PlayerState defender, List<CardInstance> attackers, CardInstance? blocker = null)
    {
        Assert.True(game.DeclareAttackers(active, attackers));
        FinishCombat(game, defender, attackerToBlock: blocker == null ? null : attackers[0], blocker);
    }
    private static void FinishCombat(GameInstance game, PlayerState defender, CardInstance? attackerToBlock = null, CardInstance? blocker = null)
    {
        GameTestSetup.CloseEmptyResponseWindow(game);
        if (attackerToBlock != null && blocker != null)
        {
            Assert.True(game.ProposeBlock(defender, attackerToBlock, blocker));
        }
        Assert.True(game.CommitProposedBlocks(defender));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
    }
    private static List<CardInstance> AddAttackers(GameInstance game, PlayerState active, int biomeCount)
    {
        BiomeType[] biomes = { BiomeType.Plains, BiomeType.Wetlands, BiomeType.Tundra };
        List<CardInstance> attackers = biomes.Take(biomeCount).Select(biome => AddAttacker(game, active, biome)).ToList();
        attackers.Add(AddAttacker(game, active, BiomeType.Plains));
        return attackers;
    }
    private static CardInstance AddAttacker(GameInstance game, PlayerState active, BiomeType biome)
    {
        return AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, biome, attack: 1, keywords: new[] { Keywords.Haste });
    }
    private static void AddOpenRange(GameInstance game, PlayerState controller)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        EffectCardData data = new EffectCardData("Open Range", TestCardIDs.FromInt((int)id), 0, -1, CardType.Phenomenon)
        {
            AbilityKeys = new[] { "open-range-effect" }
        };
        Assert.True(game.Board.AddPhenomenonToBoard(controller, new CardInstance(data, id)));
    }
}
