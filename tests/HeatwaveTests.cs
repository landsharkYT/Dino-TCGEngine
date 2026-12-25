using Xunit;

public sealed class HeatwaveTests
{
    [Theory]
    [InlineData(BiomeType.Tundra)]
    [InlineData(BiomeType.Plains)]
    [InlineData(BiomeType.Scorched_Earth)]
    public void HeatwaveReducesMaximumHealthOutsideWetlands(BiomeType biome)
    {
        BoardState board = new BoardState();
        PlayerState owner = new PlayerState(new Deck());
        CardInstance dinosaur = AddDinosaur(board, owner, biome);

        Assert.True(board.AddPhenomenonToBoard(owner, CreateHeatwave()));

        Assert.Equal(4, dinosaur.GetMaxHealth());
        Assert.Equal(4, dinosaur.GetCurrentHealth());
        Assert.True(board.IsCardInPlay(dinosaur));
    }

    [Fact]
    public void HeatwaveDoesNotReduceMaximumHealthInWetlands()
    {
        BoardState board = new BoardState();
        PlayerState owner = new PlayerState(new Deck());
        CardInstance dinosaur = AddDinosaur(board, owner, BiomeType.Wetlands);

        Assert.True(board.AddPhenomenonToBoard(owner, CreateHeatwave()));

        Assert.Equal(5, dinosaur.GetMaxHealth());
        Assert.Equal(5, dinosaur.GetCurrentHealth());
    }

    [Theory]
    [InlineData(BiomeType.Tundra)]
    [InlineData(BiomeType.Wetlands)]
    [InlineData(BiomeType.Plains)]
    [InlineData(BiomeType.Scorched_Earth)]
    public void HeatwaveReducesAquaticDefenseInEveryBiome(BiomeType biome)
    {
        BoardState board = new BoardState();
        PlayerState owner = new PlayerState(new Deck());
        CardInstance dinosaur = biome == BiomeType.Wetlands
            ? AddDinosaur(board, owner, biome, traits: new[] { Traits.Aquatic })
            : AddDinosaur(board, owner, biome);

        if (biome != BiomeType.Wetlands)
        {
            // Gaining Aquatic after legal entry does not undo the earlier entry.
            Assert.True(dinosaur.AddTrait(Traits.Aquatic));
            Assert.True(board.IsBeached(dinosaur));
        }

        Assert.True(board.AddPhenomenonToBoard(owner, CreateHeatwave()));

        Assert.Equal(1, dinosaur.GetCurrentDefense());
        Assert.Equal(biome == BiomeType.Wetlands ? 5 : 4, dinosaur.GetMaxHealth());
        Assert.Equal(dinosaur.GetMaxHealth(), dinosaur.GetCurrentHealth());
    }

    [Fact]
    public void HeatwaveLeavesNonAquaticDefenseUnchanged()
    {
        BoardState board = new BoardState();
        PlayerState owner = new PlayerState(new Deck());
        CardInstance dinosaur = AddDinosaur(board, owner, BiomeType.Plains, defense: 3);

        Assert.True(board.AddPhenomenonToBoard(owner, CreateHeatwave()));

        Assert.Equal(3, dinosaur.GetCurrentDefense());
        Assert.Equal(4, dinosaur.GetMaxHealth());
    }

    [Fact]
    public void DinosaurEnteringUnderHeatwaveReceivesItsBiomeAndTraitModifiers()
    {
        BoardState board = new BoardState();
        PlayerState owner = new PlayerState(new Deck());
        Assert.True(board.AddPhenomenonToBoard(owner, CreateHeatwave()));

        CardInstance land = AddDinosaur(board, owner, BiomeType.Plains);
        CardInstance aquatic = AddDinosaur(
            board,
            owner,
            BiomeType.Wetlands,
            traits: new[] { Traits.Aquatic });

        Assert.Equal((4, 4, 2),
            (land.GetMaxHealth(), land.GetCurrentHealth(), land.GetCurrentDefense()));
        Assert.Equal((5, 5, 1),
            (aquatic.GetMaxHealth(), aquatic.GetCurrentHealth(), aquatic.GetCurrentDefense()));
    }

    [Fact]
    public void NormalMigrationIntoAndOutOfWetlandsRefreshesHeatwave()
    {
        BoardState board = new BoardState();
        PlayerState owner = new PlayerState(new Deck());
        CardInstance dinosaur = AddDinosaur(board, owner, BiomeType.Tundra);
        Assert.True(board.AddPhenomenonToBoard(owner, CreateHeatwave()));
        Assert.Equal(4, dinosaur.GetMaxHealth());

        Assert.True(board.MigrateCard(dinosaur, BiomeType.Wetlands));
        Assert.Equal(5, dinosaur.GetMaxHealth());
        Assert.Equal(4, dinosaur.GetCurrentHealth());

        Assert.True(dinosaur.ResetForTurn());
        Assert.True(board.MigrateCard(dinosaur, BiomeType.Plains));
        Assert.Equal(4, dinosaur.GetMaxHealth());
        Assert.Equal(4, dinosaur.GetCurrentHealth());
    }

    [Fact]
    public void EffectMigrationRefreshesHeatwaveWithoutHealing()
    {
        BoardState board = new BoardState();
        PlayerState owner = new PlayerState(new Deck());
        CardInstance dinosaur = AddDinosaur(board, owner, BiomeType.Wetlands);
        Assert.True(board.AddPhenomenonToBoard(owner, CreateHeatwave()));

        Assert.True(board.MigrateCardByEffect(dinosaur, BiomeType.Plains));
        Assert.Equal(4, dinosaur.GetMaxHealth());
        Assert.Equal(4, dinosaur.GetCurrentHealth());

        Assert.True(board.MigrateCardByEffect(dinosaur, BiomeType.Wetlands));
        Assert.Equal(5, dinosaur.GetMaxHealth());
        Assert.Equal(4, dinosaur.GetCurrentHealth());
    }

    [Fact]
    public void RunnerMigrationRefreshesHeatwave()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(
            out PlayerState active,
            out _);
        CardInstance runner = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            active,
            BiomeType.Wetlands,
            keywords: new[] { Keywords.Runner });
        Assert.True(runner.UntapCard());
        Assert.True(game.Board.AddPhenomenonToBoard(active, CreateHeatwave()));
        Assert.Equal(5, runner.GetMaxHealth());

        Assert.True(game.UseRunner(active, runner, BiomeType.Plains));

        Assert.Equal(BiomeType.Plains, runner.GetCurrentBiome());
        Assert.Equal(4, runner.GetMaxHealth());
        Assert.Equal(4, runner.GetCurrentHealth());
    }

    [Fact]
    public void MovingBetweenLandBiomesDoesNotStackHeatwavePenalty()
    {
        BoardState board = new BoardState();
        PlayerState owner = new PlayerState(new Deck());
        CardInstance dinosaur = AddDinosaur(board, owner, BiomeType.Plains);
        Assert.True(board.AddPhenomenonToBoard(owner, CreateHeatwave()));

        Assert.True(board.MigrateCard(dinosaur, BiomeType.Scorched_Earth));

        Assert.Equal(4, dinosaur.GetMaxHealth());
        Assert.Equal(4, dinosaur.GetCurrentHealth());
    }

    [Fact]
    public void ReplacingHeatwaveRemovesPenaltyWithoutHealingLostHealth()
    {
        BoardState board = new BoardState();
        PlayerState owner = new PlayerState(new Deck());
        CardInstance dinosaur = AddDinosaur(board, owner, BiomeType.Tundra);
        CardInstance heatwave = CreateHeatwave();
        CardInstance replacement = CreatePhenomenon();
        Assert.True(board.AddPhenomenonToBoard(owner, heatwave));
        Assert.Equal(4, dinosaur.GetCurrentHealth());

        Assert.True(board.AddPhenomenonToBoard(owner, replacement));

        Assert.Equal(5, dinosaur.GetMaxHealth());
        Assert.Equal(4, dinosaur.GetCurrentHealth());
        Assert.Equal(CardZones.Tarpits, heatwave.GetCurrentZoneName());
        Assert.Contains(heatwave, owner.Tarpits.GetCards());
        Assert.Same(replacement, board.CurrentPhenomenon);
    }

    [Fact]
    public void ReplacingOtherPhenomenonWithHeatwaveAppliesPenalty()
    {
        BoardState board = new BoardState();
        PlayerState owner = new PlayerState(new Deck());
        CardInstance dinosaur = AddDinosaur(board, owner, BiomeType.Plains);
        CardInstance previous = CreatePhenomenon();
        Assert.True(board.AddPhenomenonToBoard(owner, previous));
        Assert.Equal(5, dinosaur.GetMaxHealth());

        Assert.True(board.AddPhenomenonToBoard(owner, CreateHeatwave()));

        Assert.Equal(4, dinosaur.GetMaxHealth());
        Assert.Equal(4, dinosaur.GetCurrentHealth());
        Assert.Equal(CardZones.Tarpits, previous.GetCurrentZoneName());
    }

    [Fact]
    public void ZeroMaximumHealthUsesNormalLethalCleanup()
    {
        BoardState board = new BoardState();
        PlayerState owner = new PlayerState(new Deck());
        CardInstance dinosaur = AddDinosaur(
            board,
            owner,
            BiomeType.Plains,
            maxHealth: 1);

        Assert.True(board.AddPhenomenonToBoard(owner, CreateHeatwave()));

        AssertDestroyed(board, owner, dinosaur);
        Assert.Equal(1, dinosaur.GetMaxHealth());
    }

    [Fact]
    public void OneMaximumHealthDinosaurEnteringUnderHeatwaveGoesToTarpits()
    {
        BoardState board = new BoardState();
        PlayerState owner = new PlayerState(new Deck());
        Assert.True(board.AddPhenomenonToBoard(owner, CreateHeatwave()));
        CardInstance dinosaur = AdaptationAbilityTestFixtures.CreateDinosaur(
            AdaptationAbilityTestFixtures.NextInstanceId(),
            maxHealth: 1);

        Assert.True(board.AddCardToBoard(owner, dinosaur, BiomeType.Tundra));

        AssertDestroyed(board, owner, dinosaur);
        Assert.Equal(1, dinosaur.GetMaxHealth());
    }

    [Fact]
    public void ZeroMaximumHealthCleansAttachedAdaptationsAndControllers()
    {
        GameInstance game = AdaptationAbilityTestFixtures.MainGame(
            out PlayerState owner,
            out _);
        CardInstance dinosaur = AdaptationAbilityTestFixtures.PutDinosaurInPlay(
            game,
            owner,
            BiomeType.Plains,
            maxHealth: 1);
        CardInstance adaptation = AdaptationAbilityTestFixtures.Attach(
            game,
            owner,
            dinosaur,
            "alpha-effect");

        Assert.True(game.Board.AddPhenomenonToBoard(owner, CreateHeatwave()));

        AssertDestroyed(game.Board, owner, dinosaur);
        Assert.Equal(CardZones.Tarpits, adaptation.GetCurrentZoneName());
        Assert.Contains(adaptation, owner.Tarpits.GetCards());
        Assert.Null(game.Board.GetController(adaptation));
        Assert.DoesNotContain(adaptation, dinosaur.GetAttachedCards());
    }

    [Fact]
    public void RegenerationCannotSaveDinosaurWhoseMaximumHealthReachesZero()
    {
        BoardState board = new BoardState();
        PlayerState owner = new PlayerState(new Deck());
        CardInstance dinosaur = AddDinosaur(
            board,
            owner,
            BiomeType.Tundra,
            maxHealth: 1,
            keywords: new[] { Keywords.Regeneration });
        Assert.True(owner.AddBiomass(2));

        Assert.True(board.AddPhenomenonToBoard(owner, CreateHeatwave()));

        AssertDestroyed(board, owner, dinosaur);
        Assert.Equal(2, owner.GetCurrentBiomass());
    }

    [Fact]
    public void OneCurrentHpWithHigherMaximumSurvivesHeatwaveEntry()
    {
        BoardState board = new BoardState();
        PlayerState owner = new PlayerState(new Deck());
        CardInstance dinosaur = AddDinosaur(
            board,
            owner,
            BiomeType.Plains,
            maxHealth: 3);
        Assert.True(dinosaur.ModifyCurrentHealthWithoutDeathResolution(-2, false));
        Assert.Equal(1, dinosaur.GetCurrentHealth());

        Assert.True(board.AddPhenomenonToBoard(owner, CreateHeatwave()));

        Assert.Equal(2, dinosaur.GetMaxHealth());
        Assert.Equal(1, dinosaur.GetCurrentHealth());
        Assert.True(board.IsCardInPlay(dinosaur));
    }

    [Fact]
    public void DinosaurReducedToOneCurrentHpAfterHeatwaveRemainsInPlay()
    {
        BoardState board = new BoardState();
        PlayerState owner = new PlayerState(new Deck());
        CardInstance dinosaur = AddDinosaur(
            board,
            owner,
            BiomeType.Tundra,
            maxHealth: 3);
        Assert.True(board.AddPhenomenonToBoard(owner, CreateHeatwave()));
        Assert.Equal(2, dinosaur.GetCurrentHealth());

        Assert.True(dinosaur.ModifyCurrentHealthWithoutDeathResolution(-1, false));
        Assert.True(board.ResolveUpkeep(owner));

        Assert.Equal(1, dinosaur.GetCurrentHealth());
        Assert.True(board.IsCardInPlay(dinosaur));
        Assert.DoesNotContain(dinosaur, owner.Tarpits.GetCards());
    }

    private static CardInstance AddDinosaur(
        BoardState board,
        PlayerState owner,
        BiomeType biome,
        int maxHealth = 5,
        int defense = 2,
        IEnumerable<string>? traits = null,
        IEnumerable<KeywordType>? keywords = null)
    {
        CardInstance dinosaur = AdaptationAbilityTestFixtures.CreateDinosaur(
            AdaptationAbilityTestFixtures.NextInstanceId(),
            maxHealth: maxHealth,
            defense: defense,
            traits: traits,
            keywords: keywords);
        Assert.True(board.AddCardToBoard(owner, dinosaur, biome));
        return dinosaur;
    }

    private static CardInstance CreateHeatwave()
    {
        return CreatePhenomenon("heatwave-effect");
    }

    private static CardInstance CreatePhenomenon(string? abilityKey = null)
    {
        long instanceId = AdaptationAbilityTestFixtures.NextInstanceId();
        EffectCardData data = new EffectCardData(
            "Heatwave test Phenomenon",
            TestCardIDs.FromInt((int)instanceId),
            1,
            -1,
            CardType.Phenomenon)
        {
            AbilityKeys = abilityKey == null
                ? new List<string>()
                : new List<string> { abilityKey }
        };
        return new CardInstance(data, instanceId);
    }

    private static void AssertDestroyed(
        BoardState board,
        PlayerState owner,
        CardInstance dinosaur)
    {
        Assert.Equal(CardZones.Tarpits, dinosaur.GetCurrentZoneName());
        Assert.Contains(dinosaur, owner.Tarpits.GetCards());
        Assert.DoesNotContain(dinosaur, board.GetCardsInPlay());
        Assert.Null(board.GetController(dinosaur));
    }
}
