using Xunit;

public sealed class RecedingFloodwatersTests
{
    [Fact]
    public void UpkeepSkipsFloodwatersWithFewerThanThreeQualifyingAquatics()
    {
        GameInstance game = CreateGameWithFloodwaters(out PlayerState active, out PlayerState opponent);
        AddWetlandsAquatic(game, active);
        AddWetlandsAquatic(game, active);
        AddWetlandsAquatic(game, opponent);
        AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, active, BiomeType.Wetlands);

        Assert.True(game.AdvancePhase());

        Assert.Equal(GameInstance.GamePhases.Upkeep, game.GetCurrentPhase);
        Assert.False(game.HasPendingEffects());
        Assert.False(game.IsResponseWindowOpen());
        Assert.Null(game.GetPendingCardChoice(active));
    }
    [Theory]
    [InlineData(null)]
    [InlineData(BiomeType.Tundra)]
    [InlineData(BiomeType.Plains)]
    public void UpkeepPlayerCanPayOneBiomassOrMoveAnAquaticOntoLand(BiomeType? destination)
    {
        GameInstance game = CreateGameWithFloodwaters(out PlayerState active, out PlayerState opponent);
        CardInstance selected = AddWetlandsAquatic(game, active);
        CardInstance other = AddWetlandsAquatic(game, active);
        CardInstance removed = AddWetlandsAquatic(game, active);
        int initialBiomass = destination == null ? 2 : 0;
        if (initialBiomass > 0)
        {
            Assert.True(active.AddBiomass(initialBiomass));
        }

        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Upkeep, game.GetCurrentPhase);
        Assert.Same(opponent, game.GetPriorityPlayer());
        Assert.True(game.Board.SendCardToTarpits(removed));
        CardInstance lateAquatic = AddWetlandsAquatic(game, active);
        AdaptationAbilityTestFixtures.ResolveTopEffect(game);

        PendingCardChoice cardChoice = Assert.IsType<PendingCardChoice>(game.GetPendingCardChoice(active));
        Assert.Equal(new[] { selected, other }, cardChoice.SelectableCards);
        Assert.False(game.SubmitPendingCardChoice(active, lateAquatic));
        Assert.Equal(destination == null, cardChoice.AllowsNoSelection);
        if (destination == null)
        {
            Assert.True(game.SubmitPendingCardChoice(active, null));
            Assert.Equal(1, active.GetCurrentBiomass());
        }
        else
        {
            Assert.False(game.SubmitPendingCardChoice(active, null));
            Assert.True(game.SubmitPendingCardChoice(active, selected));
            PendingBiomeChoice biomeChoice = Assert.IsType<PendingBiomeChoice>(game.GetPendingBiomeChoice(active));
            Assert.Equal(new[] { BiomeType.Tundra, BiomeType.Plains }, biomeChoice.SelectableBiomes);
            Assert.False(game.SubmitPendingBiomeChoice(active, BiomeType.Scorched_Earth));
            Assert.True(game.SubmitPendingBiomeChoice(active, destination));
            Assert.True(game.Board.IsBeached(selected));
            Assert.Equal(0, active.GetCurrentBiomass());
        }

        Assert.Equal(destination ?? BiomeType.Wetlands, selected.GetCurrentBiome());
        Assert.Equal(BiomeType.Wetlands, other.GetCurrentBiome());
        Assert.Equal(BiomeType.Wetlands, lateAquatic.GetCurrentBiome());
        Assert.False(game.HasPendingEffects());
    }
    private static GameInstance CreateGameWithFloodwaters(out PlayerState active, out PlayerState opponent)
    {
        GameInstance game = AdaptationAbilityTestFixtures.StartedGame(out active, out opponent);
        long id = AdaptationAbilityTestFixtures.NextInstanceId();
        EffectCardData data = new("Receding Floodwaters", TestCardIDs.FromInt((int)id), 0, -1, CardType.Phenomenon)
        {
            AbilityKeys = new[] { BuiltInPhenomenonEffectRegistry.RecedingFloodwatersAbilityKey }
        };
        Assert.True(game.Board.AddPhenomenonToBoard(opponent, new CardInstance(data, id)));
        return game;
    }
    private static CardInstance AddWetlandsAquatic(GameInstance game, PlayerState controller)
    {
        return AdaptationAbilityTestFixtures.PutDinosaurInPlay(game, controller, BiomeType.Wetlands, traits: new[] { Traits.Aquatic });
    }
}
