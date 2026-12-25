using Xunit;

public sealed class AdaptationUpkeepTests
{
    [Fact]
    public void RapidCellDivisionKeyCreatesCaseInsensitiveUpkeepEffect()
    {
        PlayerState controller = new PlayerState(new Deck());
        CardInstance host = AdaptationAbilityTestFixtures.CreateDinosaur(2_100_001);
        CardInstance adaptation = AdaptationAbilityTestFixtures.CreateAdaptation(
            2_100_002,
            "rapid-cell-division-effect");

        Assert.True(BuiltInAdaptationEffectRegistry.TryCreateUpkeepEffect(
            "RAPID-CELL-DIVISION-EFFECT",
            adaptation,
            host,
            controller,
            out PendingEffect? effect));
        Assert.IsType<RapidCellDivisionUpkeepEffect>(effect);
    }

    [Fact]
    public void SymbioticParasiteKeyCreatesUpkeepEffect()
    {
        PlayerState controller = new PlayerState(new Deck());
        CardInstance host = AdaptationAbilityTestFixtures.CreateDinosaur(2_100_003);
        CardInstance adaptation = AdaptationAbilityTestFixtures.CreateAdaptation(
            2_100_004,
            "symbiotic-parasite-effect");

        Assert.True(BuiltInAdaptationEffectRegistry.TryCreateUpkeepEffect(
            "symbiotic-parasite-effect",
            adaptation,
            host,
            controller,
            out PendingEffect? effect));
        Assert.IsType<SymbioticParasiteUpkeepEffect>(effect);
    }

    [Theory]
    [InlineData("unknown-upkeep-effect")]
    [InlineData("alpha-effect")]
    public void UnknownAndPassiveOnlyKeysDoNotCreateUpkeepEffects(string abilityKey)
    {
        PlayerState controller = new PlayerState(new Deck());
        CardInstance host = AdaptationAbilityTestFixtures.CreateDinosaur(2_100_005);
        CardInstance adaptation = AdaptationAbilityTestFixtures.CreateAdaptation(
            2_100_006,
            abilityKey);

        Assert.False(BuiltInAdaptationEffectRegistry.TryCreateUpkeepEffect(
            abilityKey,
            adaptation,
            host,
            controller,
            out PendingEffect? effect));
        Assert.Null(effect);
    }

    [Fact]
    public void OnlyAttachedAdaptationsOnActivePlayersInPlayDinosaursQueue()
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(
            out PlayerState active,
            out PlayerState opponent);
        CardInstance activeHost = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            active);
        CardInstance opponentHost = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            opponent,
            BiomeType.Wetlands);
        AdaptationAbilityTestFixtures.Damage(activeHost, 2);
        AdaptationAbilityTestFixtures.Damage(opponentHost, 2);
        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            activeHost,
            "rapid-cell-division-effect");
        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            activeHost,
            "alpha-effect");
        AdaptationAbilityTestFixtures.Attach(
            game,
            opponent,
            opponentHost,
            "rapid-cell-division-effect");
        CardInstance unattached = AdaptationAbilityTestFixtures.CreateAdaptation(
            AdaptationAbilityTestFixtures.NextInstanceId(),
            "rapid-cell-division-effect");
        Assert.True(unattached.SendToHand());
        Assert.True(active.Hand.Push(unattached));

        Assert.True(game.AdvancePhase());
        Assert.True(game.HasPendingEffects());
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Equal(5, activeHost.GetCurrentHealth());
        Assert.Equal(3, opponentHost.GetCurrentHealth());
        Assert.False(game.HasPendingEffects());
    }

    [Fact]
    public void RepeatedKeysOnOneAdaptationQueueOnlyOneTrigger()
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(
            out PlayerState active,
            out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active);
        AdaptationAbilityTestFixtures.Damage(host, 2);
        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "rapid-cell-division-effect",
            "RAPID-CELL-DIVISION-EFFECT");

        Assert.True(game.AdvancePhase());
        Assert.True(game.HasPendingEffects());
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Equal(5, host.GetCurrentHealth());
        Assert.False(game.HasPendingEffects());
    }

    [Fact]
    public void PendingUpkeepTriggerBlocksAdvancementAndDoesNotQueueAgain()
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(
            out PlayerState active,
            out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active);
        AdaptationAbilityTestFixtures.Damage(host, 2);
        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "rapid-cell-division-effect");

        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Upkeep, game.GetCurrentPhase);
        Assert.True(game.HasPendingEffects());
        Assert.False(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Upkeep, game.GetCurrentPhase);

        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Equal(5, host.GetCurrentHealth());
        Assert.False(game.HasPendingEffects());
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Draw, game.GetCurrentPhase);
        Assert.False(game.HasPendingEffects());
    }

    [Fact]
    public void MultipleRapidCellDivisionAdaptationsQueueOneHealEach()
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(
            out PlayerState active,
            out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active);
        AdaptationAbilityTestFixtures.Damage(host, 4);
        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "rapid-cell-division-effect");
        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "rapid-cell-division-effect");

        Assert.True(game.AdvancePhase());
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);
        Assert.Equal(3, host.GetCurrentHealth());
        Assert.True(game.HasPendingEffects());
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Equal(5, host.GetCurrentHealth());
        Assert.False(game.HasPendingEffects());
    }

    [Fact]
    public void RapidCellDivisionHealsTwoHp()
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(
            out PlayerState active,
            out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active);
        AdaptationAbilityTestFixtures.Damage(host, 3);
        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "rapid-cell-division-effect");

        Assert.True(game.AdvancePhase());
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Equal(4, host.GetCurrentHealth());
    }

    [Theory]
    [InlineData(0, 5)]
    [InlineData(1, 5)]
    public void RapidCellDivisionCapsHealingAtMaximumHealth(
        int damageBeforeUpkeep,
        int expectedHealth)
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(
            out PlayerState active,
            out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active);
        AdaptationAbilityTestFixtures.Damage(host, damageBeforeUpkeep);
        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "rapid-cell-division-effect");

        Assert.True(game.AdvancePhase());
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Equal(expectedHealth, host.GetCurrentHealth());
        Assert.Equal(host.GetMaxHealth(), host.GetCurrentHealth());
    }

    [Fact]
    public void RapidCellDivisionDoesNothingIfHostLeavesBeforeResolution()
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(
            out PlayerState active,
            out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active);
        AdaptationAbilityTestFixtures.Damage(host, 2);
        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "rapid-cell-division-effect");
        Assert.True(game.AdvancePhase());
        Assert.True(game.Board.SendCardToTarpits(host));

        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Equal(CardZones.Tarpits, host.GetCurrentZoneName());
        Assert.False(game.Board.IsCardInPlay(host));
        Assert.False(game.HasPendingEffects());
    }

    [Fact]
    public void RapidCellDivisionResolvesAfterItsAdaptationLeavesPlay()
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(
            out PlayerState active,
            out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active);
        AdaptationAbilityTestFixtures.Damage(host, 2);
        CardInstance adaptation = AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "rapid-cell-division-effect");
        Assert.True(game.AdvancePhase());
        Assert.True(game.Board.DestroyAttachedAdaptations(host));

        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Equal(CardZones.Tarpits, adaptation.GetCurrentZoneName());
        Assert.Equal(5, host.GetCurrentHealth());
        Assert.False(game.HasPendingEffects());
    }

    [Fact]
    public void SymbioticParasiteDealsOneHpIgnoringDefenseAndDrawsForItsController()
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(
            out PlayerState active,
            out PlayerState opponent);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active);
        Assert.True(host.ApplyArmorDamage(1));
        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "symbiotic-parasite-effect");
        int activeDeckBefore = active.Deck.Size();
        int activeHandBefore = active.Hand.Size();
        int opponentDeckBefore = opponent.Deck.Size();
        Assert.True(game.AdvancePhase());

        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Equal(4, host.GetCurrentHealth());
        Assert.Equal(1, host.GetCurrentDefense());
        Assert.Equal(activeDeckBefore - 1, active.Deck.Size());
        Assert.Equal(activeHandBefore + 1, active.Hand.Size());
        Assert.Equal(opponentDeckBefore, opponent.Deck.Size());
    }

    [Fact]
    public void SymbioticParasiteLethalDamageUsesTarpitsCleanupThenDraws()
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(
            out PlayerState active,
            out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active);
        AdaptationAbilityTestFixtures.Damage(host, 4);
        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "symbiotic-parasite-effect");
        int deckBefore = active.Deck.Size();
        int handBefore = active.Hand.Size();
        Assert.True(game.AdvancePhase());

        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Equal(CardZones.Tarpits, host.GetCurrentZoneName());
        Assert.False(game.Board.IsCardInPlay(host));
        Assert.Null(game.Board.GetController(host));
        Assert.Equal(deckBefore - 1, active.Deck.Size());
        Assert.Equal(handBefore + 1, active.Hand.Size());
    }

    [Fact]
    public void SymbioticParasiteDrawsAfterRegenerationSavesItsHost()
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(
            out PlayerState active,
            out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            active,
            keywords: new[] { Keywords.Regeneration });
        Assert.True(active.AddBiomass(2));
        AdaptationAbilityTestFixtures.Damage(host, 4);
        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "symbiotic-parasite-effect");
        int deckBefore = active.Deck.Size();
        int handBefore = active.Hand.Size();
        Assert.True(game.AdvancePhase());

        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.True(game.Board.IsCardInPlay(host));
        Assert.Equal(host.GetMaxHealth(), host.GetCurrentHealth());
        Assert.True(host.HasUsedRegenerationThisTurn());
        Assert.Equal(0, active.GetCurrentBiomass());
        Assert.Equal(deckBefore - 1, active.Deck.Size());
        Assert.Equal(handBefore + 1, active.Hand.Size());
    }

    [Fact]
    public void SymbioticParasiteEmptyDeckMakesItsControllerLose()
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(
            out PlayerState active,
            out PlayerState opponent);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active);
        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "symbiotic-parasite-effect");
        while (active.Deck.Size() > 0)
        {
            active.Deck.Pop();
        }
        Assert.True(game.AdvancePhase());

        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Equal(GameInstance.GameStatus.won, game.GetCurrentGameStatus);
        Assert.Same(opponent, game.GetWinningPlayer());
    }

    [Fact]
    public void SymbioticParasiteStillDrawsIfHostLeavesBeforeResolution()
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(
            out PlayerState active,
            out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active);
        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "symbiotic-parasite-effect");
        int deckBefore = active.Deck.Size();
        int handBefore = active.Hand.Size();
        Assert.True(game.AdvancePhase());
        Assert.True(game.Board.SendCardToTarpits(host));

        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Equal(CardZones.Tarpits, host.GetCurrentZoneName());
        Assert.Equal(deckBefore - 1, active.Deck.Size());
        Assert.Equal(handBefore + 1, active.Hand.Size());
        Assert.False(game.HasPendingEffects());
    }

    [Fact]
    public void SymbioticParasiteResolvesAfterItsAdaptationLeavesPlay()
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(
            out PlayerState active,
            out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active);
        CardInstance adaptation = AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "symbiotic-parasite-effect");
        int deckBefore = active.Deck.Size();
        int handBefore = active.Hand.Size();
        Assert.True(game.AdvancePhase());
        Assert.True(game.Board.DestroyAttachedAdaptations(host));

        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Equal(CardZones.Tarpits, adaptation.GetCurrentZoneName());
        Assert.Equal(4, host.GetCurrentHealth());
        Assert.Equal(deckBefore - 1, active.Deck.Size());
        Assert.Equal(handBefore + 1, active.Hand.Size());
    }

    [Fact]
    public void SymbioticParasiteDamageDoesNotTriggerGorgeOrDeathThroes()
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(
            out PlayerState active,
            out PlayerState opponent);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            active,
            keywords: new[] { Keywords.Gorge, Keywords.DeathThroes });
        CardInstance enemy = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            opponent,
            BiomeType.Wetlands);
        AdaptationAbilityTestFixtures.Damage(host, 4);
        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "symbiotic-parasite-effect");
        Assert.True(game.AdvancePhase());

        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Equal(CardZones.Tarpits, host.GetCurrentZoneName());
        Assert.Equal(5, enemy.GetCurrentHealth());
    }

    [Fact]
    public void SymbioticParasiteDamageDoesNotTriggerGorgeWhenHostSurvives()
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(
            out PlayerState active,
            out _);
        CardInstance host = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            active,
            keywords: new[] { Keywords.Gorge });
        AdaptationAbilityTestFixtures.Damage(host, 2);
        AdaptationAbilityTestFixtures.Attach(
            game,
            active,
            host,
            "symbiotic-parasite-effect");
        Assert.True(game.AdvancePhase());

        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Equal(2, host.GetCurrentHealth());
    }
}
