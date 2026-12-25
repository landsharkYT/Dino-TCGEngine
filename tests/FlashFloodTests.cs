using Xunit;

public sealed class FlashFloodTests
{
    [Fact]
    public void FlashFloodMappingCreatesEffectForSelectedBiomeAndRejectsTarget()
    {
        CardAbilityEffectFactory factory = BuiltInInstantEffectRegistry.Create();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance instant = CreateFlashFlood(192001);
        CardInstance target = CreateDinosaur(192002);

        Assert.True(factory.TryCreate(
            instant,
            controller,
            null,
            null,
            BiomeType.Wetlands,
            out InstantEffect? effect));
        FlashFloodInstantEffect flood = Assert.IsType<FlashFloodInstantEffect>(effect);
        Assert.Equal(BiomeType.Wetlands, flood.SelectedBiome);

        Assert.False(factory.TryCreate(
            instant,
            controller,
            target,
            null,
            BiomeType.Wetlands,
            out InstantEffect? targetedEffect));
        Assert.Null(targetedEffect);
    }

    [Fact]
    public void FlashFloodRejectsMissingBiomeBeforePayment()
    {
        Scenario scenario = ReadyScenario();
        AssertRejected(scenario, () => scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant));
    }

    [Theory]
    [InlineData(BiomeType.Wetlands)]
    [InlineData(BiomeType.Tundra)]
    [InlineData(BiomeType.Plains)]
    public void FlashFloodAcceptsWetlandsAndAdjacentBiomes(BiomeType biome)
    {
        Scenario scenario = ReadyScenario();

        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            selectedBiome: biome));
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());
        Assert.Equal(4, scenario.Active.GetCurrentBiomass());
    }

    [Theory]
    [InlineData(BiomeType.Scorched_Earth)]
    [InlineData(BiomeType.None)]
    [InlineData((BiomeType)99)]
    public void FlashFloodRejectsUnsupportedBiomeBeforePayment(BiomeType biome)
    {
        Scenario scenario = ReadyScenario();
        AssertRejected(scenario, () => scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            selectedBiome: biome));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void FlashFloodRejectsUnrelatedTargetOrSelectedCard(
        bool supplyTarget,
        bool supplySelectedCard)
    {
        Scenario scenario = ReadyScenario();
        CardInstance unrelated = CreateDinosaur(192010);

        AssertRejected(scenario, () => scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            target: supplyTarget ? unrelated : null,
            selectedCard: supplySelectedCard ? unrelated : null,
            selectedBiome: BiomeType.Wetlands));
    }

    [Fact]
    public void FlashFloodTapsUntappedGroundedDinosaursOfEitherController()
    {
        Scenario scenario = ReadyScenario();
        CardInstance friendly = AddDinosaur(scenario, scenario.Active, 192020, BiomeType.Wetlands);
        CardInstance opposing = AddDinosaur(scenario, scenario.Opponent, 192021, BiomeType.Wetlands);

        PlayAndResolve(scenario, BiomeType.Wetlands);

        Assert.True(friendly.IsTapped());
        Assert.True(opposing.IsTapped());
    }

    [Fact]
    public void FlashFloodLeavesFlyingDinosaursUntapped()
    {
        Scenario scenario = ReadyScenario();
        CardInstance flyer = AddDinosaur(
            scenario,
            scenario.Active,
            192030,
            BiomeType.Wetlands,
            flying: true);

        PlayAndResolve(scenario, BiomeType.Wetlands);

        Assert.False(flyer.IsTapped());
    }

    [Fact]
    public void FlashFloodLeavesDinosaursInOtherBiomesUnchanged()
    {
        Scenario scenario = ReadyScenario();
        CardInstance otherBiome = AddDinosaur(
            scenario,
            scenario.Active,
            192040,
            BiomeType.Plains);

        PlayAndResolve(scenario, BiomeType.Wetlands);

        Assert.False(otherBiome.IsTapped());
        Assert.Equal(BiomeType.Plains, otherBiome.GetCurrentBiome());
    }

    [Fact]
    public void FlashFloodLeavesAlreadyTappedDinosaursTappedAndStillResolves()
    {
        Scenario scenario = ReadyScenario();
        CardInstance tapped = AddDinosaur(
            scenario,
            scenario.Active,
            192050,
            BiomeType.Wetlands,
            leaveTapped: true);

        Assert.True(tapped.IsTapped());
        PlayAndResolve(scenario, BiomeType.Wetlands);

        Assert.True(tapped.IsTapped());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.False(scenario.Game.IsResponseWindowOpen());
    }

    [Fact]
    public void FlashFloodDoesNotAffectNonDinosaurCardsInPlay()
    {
        Scenario scenario = ReadyScenario();
        CardInstance phenomenon = CreatePhenomenon(192060);
        Assert.True(scenario.Game.Board.AddPhenomenonToBoard(scenario.Active, phenomenon));

        PlayAndResolve(scenario, BiomeType.Wetlands);

        Assert.Same(phenomenon, scenario.Game.Board.CurrentPhenomenon);
        Assert.Equal(CardZones.InPlay, phenomenon.GetCurrentZoneName());
        Assert.False(phenomenon.IsTapped());
    }

    [Fact]
    public void FlashFloodIgnoresDinosaurThatLeftPlayBeforeResolution()
    {
        Scenario scenario = ReadyScenario();
        CardInstance dinosaur = AddDinosaur(
            scenario,
            scenario.Active,
            192070,
            BiomeType.Wetlands);
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            selectedBiome: BiomeType.Wetlands));
        Assert.False(dinosaur.IsTapped());

        Assert.True(scenario.Game.Board.SendCardToTarpits(dinosaur));
        bool tappedAfterLeavingPlay = dinosaur.IsTapped();
        Resolve(scenario);

        Assert.Equal(CardZones.Tarpits, dinosaur.GetCurrentZoneName());
        Assert.Equal(tappedAfterLeavingPlay, dinosaur.IsTapped());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }

    [Fact]
    public void FlashFloodResolvesWhenSelectedBiomeHasNoGroundedDinosaurs()
    {
        Scenario scenario = ReadyScenario();
        CardInstance flyer = AddDinosaur(
            scenario,
            scenario.Active,
            192080,
            BiomeType.Wetlands,
            flying: true);

        PlayAndResolve(scenario, BiomeType.Wetlands);

        Assert.False(flyer.IsTapped());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.False(scenario.Game.IsResponseWindowOpen());
    }

    [Fact]
    public void FlashFloodDoesNotTapDinosaursUntilTheInstantResolves()
    {
        Scenario scenario = ReadyScenario();
        CardInstance grounded = AddDinosaur(
            scenario,
            scenario.Active,
            192090,
            BiomeType.Wetlands);

        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            selectedBiome: BiomeType.Wetlands));
        Assert.False(grounded.IsTapped());
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());

        Resolve(scenario);

        Assert.True(grounded.IsTapped());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }

    private static void AssertRejected(Scenario scenario, Func<bool> play)
    {
        int biomassBefore = scenario.Active.GetCurrentBiomass();

        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.False(play());

        Assert.Equal(CardZones.Hand, scenario.Instant.GetCurrentZoneName());
        Assert.True(scenario.Active.Hand.Contains(scenario.Instant));
        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
        Assert.True(scenario.Game.IsResponseWindowOpen());
        Assert.False(scenario.Game.HasPendingEffects());
    }

    private static void PlayAndResolve(Scenario scenario, BiomeType biome)
    {
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            selectedBiome: biome));
        Resolve(scenario);
    }

    private static void Resolve(Scenario scenario)
    {
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Active));
    }

    private static CardInstance AddDinosaur(
        Scenario scenario,
        PlayerState controller,
        long instanceId,
        BiomeType biome,
        bool flying = false,
        bool leaveTapped = false)
    {
        CardInstance card = CreateDinosaur(instanceId, flying);
        Assert.True(scenario.Game.Board.AddCardToBoard(controller, card, biome));
        if (!leaveTapped)
        {
            Assert.True(card.UntapCard());
        }
        return card;
    }

    private static Scenario ReadyScenario()
    {
        PlayerState first = new PlayerState(CreateDeck(192100));
        PlayerState second = new PlayerState(CreateDeck(192200));
        GameInstance game = new GameInstance(first, second, new CardInstanceIDGenerator());
        Assert.True(GameTestSetup.StartAndKeepOpeningHands(game, first, second));
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());

        PlayerState active = game.GetActivePlayer()!;
        PlayerState opponent = active == first ? second : first;
        CardInstance instant = CreateFlashFlood(192300);
        Assert.True(instant.SendToHand());
        Assert.True(active.Hand.Push(instant));
        Assert.True(active.AddBiomass(5));
        return new Scenario(game, active, opponent, instant);
    }

    private static Deck CreateDeck(int firstInstanceId)
    {
        Deck deck = new Deck();
        for (int index = 0; index < 60; index++)
        {
            Assert.True(deck.Push(CreateDinosaur(firstInstanceId + index)));
        }
        return deck;
    }

    private static CardInstance CreateFlashFlood(long instanceId)
    {
        EffectCardData data = new EffectCardData(
            "Flash Flood",
            TestCardIDs.FromInt((int)instanceId),
            1,
            -1,
            CardType.Instant)
        {
            AbilityKeys = new List<string> { "flash-flood-effect" }
        };
        return new CardInstance(data, instanceId);
    }

    private static CardInstance CreateDinosaur(long instanceId, bool flying = false)
    {
        DinoCardData data = new DinoCardData(
            "Flash Flood Dinosaur",
            TestCardIDs.FromInt((int)instanceId),
            0,
            5,
            2,
            1,
            2,
            -1,
            "flash-flood-dinosaur",
            (int)TribeType.Tyrannosaurs,
            flying ? new List<string> { Traits.Flying } : new List<string>(),
            new List<KeywordType>());
        return new CardInstance(data, instanceId);
    }

    private static CardInstance CreatePhenomenon(long instanceId)
    {
        EffectCardData data = new EffectCardData(
            "Flash Flood Phenomenon",
            TestCardIDs.FromInt((int)instanceId),
            1,
            -1,
            CardType.Phenomenon);
        return new CardInstance(data, instanceId);
    }

    private sealed record Scenario(
        GameInstance Game,
        PlayerState Active,
        PlayerState Opponent,
        CardInstance Instant);
}
