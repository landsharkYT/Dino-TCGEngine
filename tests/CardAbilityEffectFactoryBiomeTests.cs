using Xunit;

public sealed class CardAbilityEffectFactoryBiomeTests
{
    [Fact]
    public void ThreeArgumentRegistrationWorksWithoutExtraChoices()
    {
        CardAbilityEffectFactory factory = new CardAbilityEffectFactory();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance card = CreateInstant(191001, "three-argument-effect");
        CardInstance target = CreateDinosaur(191010);
        CardInstance? receivedTarget = null;
        int calls = 0;

        factory.Register("three-argument-effect", (instant, player, registeredTarget) =>
        {
            calls++;
            receivedTarget = registeredTarget;
            return new BiomeCaptureEffect(instant, player, null);
        });

        Assert.True(factory.TryCreate(card, controller, target, out InstantEffect? effect));
        Assert.IsType<BiomeCaptureEffect>(effect);
        Assert.Equal(1, calls);
        Assert.Same(target, receivedTarget);
    }

    [Fact]
    public void ThreeArgumentRegistrationRejectsUnexpectedSelectedBiome()
    {
        CardAbilityEffectFactory factory = new CardAbilityEffectFactory();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance card = CreateInstant(191002, "three-argument-effect");
        factory.Register("three-argument-effect", (instant, player, target) =>
            new BiomeCaptureEffect(instant, player, null));

        Assert.False(factory.TryCreate(
            card,
            controller,
            null,
            null,
            BiomeType.Plains,
            out InstantEffect? effect));
        Assert.Null(effect);
    }

    [Fact]
    public void FourArgumentRegistrationReceivesSelectedCardAndRejectsBiome()
    {
        CardAbilityEffectFactory factory = new CardAbilityEffectFactory();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance card = CreateInstant(191003, "four-argument-effect");
        CardInstance selected = CreateDinosaur(191004);
        CardInstance? received = null;

        factory.Register("four-argument-effect", (instant, player, target, selectedCard) =>
        {
            received = selectedCard;
            return new BiomeCaptureEffect(instant, player, null);
        });

        Assert.True(factory.TryCreate(card, controller, null, selected, out InstantEffect? effect));
        Assert.IsType<BiomeCaptureEffect>(effect);
        Assert.Same(selected, received);

        Assert.False(factory.TryCreate(
            card,
            controller,
            null,
            selected,
            BiomeType.Plains,
            out InstantEffect? biomeEffect));
        Assert.Null(biomeEffect);
    }

    [Fact]
    public void FiveArgumentRegistrationReceivesSelectedBiome()
    {
        CardAbilityEffectFactory factory = new CardAbilityEffectFactory();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance card = CreateInstant(191005, "five-argument-effect");
        BiomeType? received = null;

        factory.Register("five-argument-effect", (instant, player, target, selectedCard, selectedBiome) =>
        {
            received = selectedBiome;
            return new BiomeCaptureEffect(instant, player, selectedBiome);
        });

        Assert.True(factory.TryCreate(
            card,
            controller,
            null,
            null,
            BiomeType.Wetlands,
            out InstantEffect? effect));

        BiomeCaptureEffect capture = Assert.IsType<BiomeCaptureEffect>(effect);
        Assert.Equal(BiomeType.Wetlands, received);
        Assert.Equal(BiomeType.Wetlands, capture.SelectedBiome);
    }

    [Fact]
    public void PlayMappedInstantForwardsSelectedBiomeToFactory()
    {
        GameScenario scenario = ReadyScenario();
        BiomeType? received = null;
        scenario.Game.CardAbilityEffects.Register(
            "test-biome-forwarding-effect",
            (instant, controller, target, selectedCard, selectedBiome) =>
            {
                received = selectedBiome;
                return new BiomeCaptureEffect(instant, controller, selectedBiome);
            });
        CardInstance instant = CreateInstant(191006, "test-biome-forwarding-effect");
        PutInHand(scenario.Active, instant);

        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            instant,
            selectedBiome: BiomeType.Plains));

        Assert.Equal(BiomeType.Plains, received);
        Assert.Equal(CardZones.Stack, instant.GetCurrentZoneName());
    }

    [Fact]
    public void ExistingPlayMappedInstantCallWithoutBiomeStillWorks()
    {
        GameScenario scenario = ReadyScenario();
        CardInstance instant = CreateInstant(191007, "scent-on-the-wind-effect");
        PutInHand(scenario.Active, instant);

        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(scenario.Active, instant));
        Assert.Equal(CardZones.Stack, instant.GetCurrentZoneName());
    }

    [Fact]
    public void FactoryStillRejectsNonInstantCardsAndUnknownAbilityKeys()
    {
        CardAbilityEffectFactory factory = BuiltInInstantEffectRegistry.Create();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance dinosaur = CreateDinosaur(191008);
        CardInstance unknown = CreateInstant(191009, "unknown-biome-effect");

        Assert.False(factory.TryCreate(
            dinosaur,
            controller,
            null,
            null,
            BiomeType.Plains,
            out InstantEffect? dinosaurEffect));
        Assert.Null(dinosaurEffect);

        Assert.False(factory.TryCreate(
            unknown,
            controller,
            null,
            null,
            BiomeType.Plains,
            out InstantEffect? unknownEffect));
        Assert.Null(unknownEffect);
    }

    private static GameScenario ReadyScenario()
    {
        PlayerState first = new PlayerState(CreateDeck(191100));
        PlayerState second = new PlayerState(CreateDeck(191200));
        GameInstance game = new GameInstance(first, second, new CardInstanceIDGenerator());
        Assert.True(GameTestSetup.StartAndKeepOpeningHands(game, first, second));
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());

        PlayerState active = game.GetActivePlayer()!;
        PlayerState opponent = active == first ? second : first;
        Assert.True(active.AddBiomass(5));
        return new GameScenario(game, active, opponent);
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

    private static CardInstance CreateDinosaur(long instanceId)
    {
        DinoCardData data = new DinoCardData(
            "Biome Factory Dinosaur",
            TestCardIDs.FromInt((int)instanceId),
            0,
            5,
            2,
            1,
            2,
            -1,
            "biome-factory-dinosaur",
            (int)TribeType.Tyrannosaurs,
            new List<string>(),
            new List<KeywordType>());
        return new CardInstance(data, instanceId);
    }

    private static CardInstance CreateInstant(long instanceId, string abilityKey)
    {
        EffectCardData data = new EffectCardData(
            "Biome Factory Instant",
            TestCardIDs.FromInt((int)instanceId),
            1,
            -1,
            CardType.Instant)
        {
            AbilityKeys = new List<string> { abilityKey }
        };
        return new CardInstance(data, instanceId);
    }

    private static void PutInHand(PlayerState player, CardInstance card)
    {
        Assert.True(card.SendToHand());
        Assert.True(player.Hand.Push(card));
    }

    private sealed record GameScenario(
        GameInstance Game,
        PlayerState Active,
        PlayerState Opponent);

    private sealed class BiomeCaptureEffect : InstantEffect
    {
        public BiomeType? SelectedBiome { get; }

        public BiomeCaptureEffect(
            CardInstance instantCard,
            PlayerState controller,
            BiomeType? selectedBiome)
            : base(instantCard, controller)
        {
            SelectedBiome = selectedBiome;
        }

        protected override bool ResolveInstant(GameInstance game) => true;
    }
}
