using Xunit;

public sealed class GreatOasisTests
{
    [Fact]
    public void GreatOasisKeyCreatesUpkeepEffectAndUnknownKeyDoesNot()
    {
        PlayerState upkeepPlayer = new PlayerState(new Deck());
        CardInstance phenomenon = CreateGreatOasis(2_321_001);

        Assert.True(BuiltInPhenomenonEffectRegistry.TryCreateUpkeepEffect(
            "THE-GREAT-OASIS-EFFECT",
            phenomenon,
            upkeepPlayer,
            out PendingEffect? effect));
        Assert.IsType<GreatOasisUpkeepEffect>(effect);
        Assert.Same(phenomenon, effect!.Source);
        Assert.Same(upkeepPlayer, effect.Controller);

        Assert.False(BuiltInPhenomenonEffectRegistry.TryCreateUpkeepEffect(
            "unknown-upkeep-effect",
            phenomenon,
            upkeepPlayer,
            out PendingEffect? unknownEffect));
        Assert.Null(unknownEffect);
    }

    [Fact]
    public void EnteringUpkeepWithGreatOasisQueuesEffectAndOpensResponseWindow()
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(
            out PlayerState active,
            out PlayerState opponent);
        Assert.True(game.Board.AddPhenomenonToBoard(
            active,
            CreateGreatOasis(2_322_001)));

        Assert.True(game.AdvancePhase());

        Assert.Equal(GameInstance.GamePhases.Upkeep, game.GetCurrentPhase);
        Assert.True(game.HasPendingEffects());
        Assert.True(game.IsResponseWindowOpen());
        Assert.Same(opponent, game.GetPriorityPlayer());
    }

    [Fact]
    public void GreatOasisHealsDinosaursOfBothPlayersInWetlandsAndPlains()
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(
            out PlayerState active,
            out PlayerState opponent);
        CardInstance activeWetlands = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            active,
            BiomeType.Wetlands);
        CardInstance opponentPlains = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            opponent,
            BiomeType.Plains);
        AdaptationAbilityTestFixtures.Damage(activeWetlands, 2);
        AdaptationAbilityTestFixtures.Damage(opponentPlains, 1);
        Assert.True(game.Board.AddPhenomenonToBoard(
            active,
            CreateGreatOasis(2_323_001)));
        Assert.True(game.AdvancePhase());

        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Equal(4, activeWetlands.GetCurrentHealth());
        Assert.Equal(5, opponentPlains.GetCurrentHealth());
    }

    [Fact]
    public void GreatOasisDoesNotHealDinosaursInTundraOrScorchedEarth()
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(
            out PlayerState active,
            out PlayerState opponent);
        CardInstance tundra = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            active,
            BiomeType.Tundra);
        CardInstance scorchedEarth = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            opponent,
            BiomeType.Scorched_Earth);
        AdaptationAbilityTestFixtures.Damage(tundra, 2);
        AdaptationAbilityTestFixtures.Damage(scorchedEarth, 2);
        Assert.True(game.Board.AddPhenomenonToBoard(
            active,
            CreateGreatOasis(2_324_001)));
        Assert.True(game.AdvancePhase());

        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Equal(3, tundra.GetCurrentHealth());
        Assert.Equal(3, scorchedEarth.GetCurrentHealth());
    }

    [Fact]
    public void GreatOasisHealingIsCappedAtMaximumHealth()
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(
            out PlayerState active,
            out _);
        CardInstance fullHealth = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            active,
            BiomeType.Wetlands);
        CardInstance damaged = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            active,
            BiomeType.Plains);
        AdaptationAbilityTestFixtures.Damage(damaged, 1);
        Assert.True(game.Board.AddPhenomenonToBoard(
            active,
            CreateGreatOasis(2_325_001)));
        Assert.True(game.AdvancePhase());

        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Equal(fullHealth.GetMaxHealth(), fullHealth.GetCurrentHealth());
        Assert.Equal(5, fullHealth.GetCurrentHealth());
        Assert.Equal(damaged.GetMaxHealth(), damaged.GetCurrentHealth());
    }

    [Fact]
    public void GreatOasisSkipsDinosaurThatLeavesPlayBeforeResolution()
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(
            out PlayerState active,
            out _);
        CardInstance dinosaur = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            active,
            BiomeType.Wetlands);
        Assert.True(game.Board.AddPhenomenonToBoard(
            active,
            CreateGreatOasis(2_326_001)));
        Assert.True(game.AdvancePhase());
        Assert.True(game.Board.SendCardToTarpits(dinosaur));
        Assert.True(dinosaur.ModifyCurrentHealthWithoutDeathResolution(-3, false));
        Assert.Equal(2, dinosaur.GetCurrentHealth());

        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Equal(2, dinosaur.GetCurrentHealth());
        Assert.Equal(CardZones.Tarpits, dinosaur.GetCurrentZoneName());
        Assert.False(game.Board.IsCardInPlay(dinosaur));
    }

    [Fact]
    public void GreatOasisChecksBiomeAtResolution()
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(
            out PlayerState active,
            out _);
        CardInstance dinosaur = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            active,
            BiomeType.Wetlands);
        AdaptationAbilityTestFixtures.Damage(dinosaur, 2);
        Assert.True(game.Board.AddPhenomenonToBoard(
            active,
            CreateGreatOasis(2_327_001)));
        Assert.True(game.AdvancePhase());

        Assert.True(game.Board.MigrateCardByEffect(dinosaur, BiomeType.Tundra));

        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Equal(BiomeType.Tundra, dinosaur.GetCurrentBiome());
        Assert.Equal(3, dinosaur.GetCurrentHealth());
    }

    [Fact]
    public void GreatOasisResolvesOnceAndClosesResponseWindow()
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(
            out PlayerState active,
            out PlayerState opponent);
        CardInstance first = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            active,
            BiomeType.Wetlands);
        CardInstance second = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            opponent,
            BiomeType.Plains);
        AdaptationAbilityTestFixtures.Damage(first, 3);
        AdaptationAbilityTestFixtures.Damage(second, 3);
        Assert.True(game.Board.AddPhenomenonToBoard(
            active,
            CreateGreatOasis(2_328_001)));
        Assert.True(game.AdvancePhase());

        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        Assert.Equal(3, first.GetCurrentHealth());
        Assert.Equal(3, second.GetCurrentHealth());
        Assert.False(game.HasPendingEffects());
        Assert.False(game.IsResponseWindowOpen());
        Assert.Null(game.GetPriorityPlayer());

        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Draw, game.GetCurrentPhase);
        Assert.Equal(3, first.GetCurrentHealth());
        Assert.Equal(3, second.GetCurrentHealth());
    }

    private static CardInstance CreateGreatOasis(long instanceId)
    {
        EffectCardData data = new EffectCardData(
            "The Great Oasis",
            TestCardIDs.FromInt((int)instanceId),
            1,
            -1,
            CardType.Phenomenon)
        {
            AbilityKeys = new List<string>
            {
                "the-great-oasis-effect"
            }
        };

        return new CardInstance(data, instanceId);
    }
}
