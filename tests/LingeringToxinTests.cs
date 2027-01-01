using Xunit;

public sealed class LingeringToxinTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LingeringToxinOnlySpendsBiomassAndAddsPoisonWhenAChoiceIsMade(bool chooseTarget)
    {
        GameInstance game = StartGame(out PlayerState active, out PlayerState opponent);
        CardInstance target = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, opponent, BiomeType.Plains);
        Assert.True(target.AddCounter(Counters.Poison.Name, 1));
        Assert.True(active.AddBiomass(2));

        BeginUpkeep(game);
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        PendingCardChoice choice = Assert.IsType<PendingCardChoice>(game.GetPendingCardChoice(active));
        Assert.True(choice.AllowsNoSelection);
        Assert.Same(target, Assert.Single(choice.SelectableCards));
        Assert.Equal(2, active.GetCurrentBiomass());
        Assert.True(game.SubmitPendingCardChoice(active, chooseTarget ? target : null));

        Assert.Equal(chooseTarget ? 1 : 2, active.GetCurrentBiomass());
        Assert.Equal(chooseTarget ? 2 : 1, Assert.Single(target.GetCurrentCounters()).Amount);
        Assert.False(game.HasPendingEffects());
    }
    [Fact]
    public void LingeringToxinCanUseBiomassTappedDuringPriorityAndThirdPoisonUsesBoardCleanup()
    {
        GameInstance game = StartGame(out PlayerState active, out PlayerState opponent);
        CardInstance target = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, opponent, BiomeType.Plains);
        Assert.True(target.AddCounter(Counters.Poison.Name, 2));
        CardInstance biomass = AdaptationAbilityTestFixtures.CreateDinosaur(AdaptationAbilityTestFixtures.NextInstanceId());
        Assert.True(active.Deck.Push(biomass));
        Assert.True(active.AddCardToBiomassFromDeck(biomass));

        BeginUpkeep(game);
        Assert.Equal(0, active.GetCurrentBiomass());
        Assert.False(game.TapBiomassCard(active, biomass));
        Assert.True(game.PassPriority(opponent));
        Assert.True(game.TapBiomassCard(active, biomass));
        Assert.Equal(1, active.GetCurrentBiomass());
        Assert.True(game.PassPriority(active));
        Assert.Same(target, Assert.Single(Assert.IsType<PendingCardChoice>(game.GetPendingCardChoice(active)).SelectableCards));
        Assert.True(game.SubmitPendingCardChoice(active, target));

        Assert.Equal(0, active.GetCurrentBiomass());
        Assert.True(target.IsInTarpits());
        Assert.Contains(target, opponent.Tarpits.GetCards());
        Assert.DoesNotContain(target, game.Board.CardsInPlay);
        Assert.Null(game.Board.GetController(target));
    }
    [Fact]
    public void LingeringToxinOffersNoChoiceForUnpoisonedRemoteOrImmuneEnemies()
    {
        GameInstance game = StartGame(out PlayerState active, out PlayerState opponent);
        CardInstance unpoisoned = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, opponent, BiomeType.Plains);
        CardInstance remote = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, opponent, BiomeType.Tundra);
        CardInstance immune = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, opponent, BiomeType.Plains);
        Assert.True(remote.AddCounter(Counters.Poison.Name, 1));
        Assert.True(immune.AddCounter(Counters.Poison.Name, 1));
        Assert.True(immune.AddKeyword(Keywords.Immune.Name, 1));
        Assert.True(active.AddBiomass(1));

        BeginUpkeep(game);
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Null(game.GetPendingCardChoice(active));
        Assert.False(game.HasPendingEffects());
        Assert.Equal(1, active.GetCurrentBiomass());
        Assert.Empty(unpoisoned.GetCurrentCounters());
        Assert.Equal(1, Assert.Single(remote.GetCurrentCounters()).Amount);
        Assert.Equal(1, Assert.Single(immune.GetCurrentCounters()).Amount);
    }
    [Fact]
    public void LingeringToxinSpendsNothingIfTheSelectedTargetLeavesPlay()
    {
        GameInstance game = StartGame(out PlayerState active, out PlayerState opponent);
        CardInstance target = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, opponent, BiomeType.Plains);
        Assert.True(target.AddCounter(Counters.Poison.Name, 1));
        Assert.True(active.AddBiomass(1));

        BeginUpkeep(game);
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);
        Assert.Same(target, Assert.Single(Assert.IsType<PendingCardChoice>(game.GetPendingCardChoice(active)).SelectableCards));
        Assert.True(game.Board.SendCardToTarpits(target));
        Assert.True(game.SubmitPendingCardChoice(active, target));

        Assert.Equal(1, active.GetCurrentBiomass());
        Assert.False(target.HasCounter(Counters.Poison.Name));
        Assert.False(game.HasPendingEffects());
    }
    private static GameInstance StartGame(out PlayerState active, out PlayerState opponent)
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(out active, out opponent);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Plains);
        AdaptationAbilityTestFixtures.Attach(game, active, host, "lingering-toxin-effect");
        return game;
    }
    private static void BeginUpkeep(GameInstance game)
    {
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Upkeep, game.GetCurrentPhase);
        Assert.True(game.HasPendingEffects());
    }
}
