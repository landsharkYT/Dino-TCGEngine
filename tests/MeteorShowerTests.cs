using Xunit;

public sealed class MeteorShowerTests
{
    [Fact]
    public void MeteorShowerRemovesDinosaurAtSizeEight()
    {
        Scenario scenario = ReadyScenario();
        CardInstance dinosaur = AddDinosaur(scenario, scenario.Active, 186001, 8);

        PlayAndResolve(scenario);

        Assert.Equal(CardZones.Tarpits, dinosaur.GetCurrentZoneName());
        Assert.DoesNotContain(dinosaur, scenario.Game.Board.GetCardsInPlay());
        Assert.Null(scenario.Game.Board.GetController(dinosaur));
        Assert.Contains(dinosaur, scenario.Active.Tarpits.GetCards());
    }

    [Fact]
    public void MeteorShowerRemovesDinosaurAboveSizeEight()
    {
        Scenario scenario = ReadyScenario();
        CardInstance dinosaur = AddDinosaur(scenario, scenario.Active, 186002, 9);

        PlayAndResolve(scenario);

        Assert.Equal(CardZones.Tarpits, dinosaur.GetCurrentZoneName());
        Assert.DoesNotContain(dinosaur, scenario.Game.Board.GetCardsInPlay());
    }

    [Fact]
    public void MeteorShowerPreservesDinosaurAtSizeSeven()
    {
        Scenario scenario = ReadyScenario();
        CardInstance dinosaur = AddDinosaur(scenario, scenario.Active, 186003, 7);

        PlayAndResolve(scenario);

        Assert.Equal(CardZones.InPlay, dinosaur.GetCurrentZoneName());
        Assert.Contains(dinosaur, scenario.Game.Board.GetCardsInPlay());
        Assert.Same(scenario.Active, scenario.Game.Board.GetController(dinosaur));
        Assert.DoesNotContain(dinosaur, scenario.Active.Tarpits.GetCards());
    }

    [Fact]
    public void MeteorShowerRemovesEligibleDinosaursControlledByEitherPlayer()
    {
        Scenario scenario = ReadyScenario();
        CardInstance friendly = AddDinosaur(scenario, scenario.Active, 186004, 8);
        CardInstance opposing = AddDinosaur(scenario, scenario.Opponent, 186005, 10);

        PlayAndResolve(scenario);

        Assert.Equal(CardZones.Tarpits, friendly.GetCurrentZoneName());
        Assert.Equal(CardZones.Tarpits, opposing.GetCurrentZoneName());
        Assert.Contains(friendly, scenario.Active.Tarpits.GetCards());
        Assert.Contains(opposing, scenario.Opponent.Tarpits.GetCards());
        Assert.Null(scenario.Game.Board.GetController(friendly));
        Assert.Null(scenario.Game.Board.GetController(opposing));
        Assert.DoesNotContain(friendly, scenario.Game.Board.GetCardsInPlay());
        Assert.DoesNotContain(opposing, scenario.Game.Board.GetCardsInPlay());
    }

    [Fact]
    public void MeteorShowerIgnoresAdaptationsAndPhenomena()
    {
        Scenario scenario = ReadyScenario();
        CardInstance smallHost = AddDinosaur(
            scenario,
            scenario.Active,
            186006,
            7);
        CardInstance adaptation = CreateAdaptation(186007);
        Assert.True(adaptation.SendToHand());
        Assert.True(scenario.Active.Hand.Push(adaptation));
        Assert.True(scenario.Game.Board.AttachAdaptation(
            scenario.Active,
            smallHost,
            adaptation));

        CardInstance phenomenon = CreatePhenomenon(186008);
        Assert.True(scenario.Game.Board.AddPhenomenonToBoard(
            scenario.Opponent,
            phenomenon));

        PlayAndResolve(scenario);

        Assert.Equal(CardZones.InPlay, smallHost.GetCurrentZoneName());
        Assert.Same(adaptation, smallHost.FindAttachedCard(adaptation.GetInstanceID()));
        Assert.Equal(CardZones.Attached, adaptation.GetCurrentZoneName());
        Assert.Same(scenario.Active, scenario.Game.Board.GetController(adaptation));
        Assert.Same(phenomenon, scenario.Game.Board.CurrentPhenomenon);
        Assert.Equal(CardZones.InPlay, phenomenon.GetCurrentZoneName());
        Assert.Same(scenario.Opponent, scenario.Game.Board.GetController(phenomenon));
    }

    [Fact]
    public void MeteorShowerWithNoEligibleDinosaursStillResolves()
    {
        Scenario scenario = ReadyScenario();

        PlayAndResolve(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.Contains(scenario.Instant, scenario.Active.Tarpits.GetCards());
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.False(scenario.Game.IsResponseWindowOpen());
    }

    [Fact]
    public void MeteorShowerUsesCurrentSizeAtResolution()
    {
        Scenario scenario = ReadyScenario();
        CardInstance growsToEight = AddDinosaur(
            scenario,
            scenario.Active,
            186009,
            7);
        CardInstance shrinksToSeven = AddDinosaur(
            scenario,
            scenario.Opponent,
            186010,
            8);
        int currentTurn = scenario.Game.GetTurnCount;
        Assert.True(growsToEight.AddTemporaryStatModifier(
            TemporaryStat.Size,
            1,
            currentTurn,
            TemporaryStatModifierDuration.EndOfTurn,
            currentTurn + 1));
        Assert.True(shrinksToSeven.AddTemporaryStatModifier(
            TemporaryStat.Size,
            -1,
            currentTurn,
            TemporaryStatModifierDuration.EndOfTurn,
            currentTurn + 1));
        Assert.Equal(8, growsToEight.GetCurrentSize());
        Assert.Equal(7, shrinksToSeven.GetCurrentSize());

        PlayAndResolve(scenario);

        Assert.Equal(CardZones.Tarpits, growsToEight.GetCurrentZoneName());
        Assert.Equal(CardZones.InPlay, shrinksToSeven.GetCurrentZoneName());
        Assert.Contains(shrinksToSeven, scenario.Game.Board.GetCardsInPlay());
    }

    [Fact]
    public void MeteorShowerBoardCleanupDestroysAttachedAdaptations()
    {
        Scenario scenario = ReadyScenario();
        CardInstance host = AddDinosaur(scenario, scenario.Active, 186011, 8);
        CardInstance adaptation = CreateAdaptation(186012);
        Assert.True(adaptation.SendToHand());
        Assert.True(scenario.Active.Hand.Push(adaptation));
        Assert.True(scenario.Game.Board.AttachAdaptation(
            scenario.Active,
            host,
            adaptation));

        PlayAndResolve(scenario);

        Assert.Equal(CardZones.Tarpits, host.GetCurrentZoneName());
        Assert.DoesNotContain(host, scenario.Game.Board.GetCardsInPlay());
        Assert.Null(scenario.Game.Board.GetController(host));
        Assert.Equal(CardZones.Tarpits, adaptation.GetCurrentZoneName());
        Assert.Contains(adaptation, scenario.Active.Tarpits.GetCards());
        Assert.Null(scenario.Game.Board.GetController(adaptation));
        Assert.Empty(host.GetAttachedCards());
    }

    [Fact]
    public void MeteorShowerRegistryCreatesUntargetedEffect()
    {
        CardAbilityEffectFactory factory = BuiltInInstantEffectRegistry.Create();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance instant = CreateMeteorShower(186013);

        Assert.True(factory.TryCreate(
            instant,
            controller,
            null,
            out InstantEffect? effect));
        Assert.IsType<MeteorShowerInstantEffect>(effect);
        Assert.Same(instant, effect!.InstantCard);
        Assert.Same(controller, effect.Controller);
    }

    [Fact]
    public void MeteorShowerRejectsTargetBeforePaymentOrCardMovement()
    {
        Scenario scenario = ReadyScenario(biomass: 5);
        CardInstance target = AddDinosaur(scenario, scenario.Active, 186014, 8);
        int biomassBefore = scenario.Active.GetCurrentBiomass();
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));

        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            target));

        Assert.True(scenario.Active.Hand.Contains(scenario.Instant));
        Assert.Equal(CardZones.Hand, scenario.Instant.GetCurrentZoneName());
        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.InPlay, target.GetCurrentZoneName());
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.True(scenario.Game.IsResponseWindowOpen());
    }

    [Fact]
    public void MeteorShowerPaysOnceResolvesOnceAndMovesToTarpits()
    {
        Scenario scenario = ReadyScenario(biomass: 5);
        CardInstance eligible = AddDinosaur(scenario, scenario.Active, 186015, 8);
        Assert.Equal(5, scenario.Active.GetCurrentBiomass());

        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant));
        Assert.Equal(3, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());

        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Active));

        Assert.Equal(3, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.Equal(
            1,
            scenario.Active.Tarpits.GetCards().Count(card => card == scenario.Instant));
        Assert.Equal(CardZones.Tarpits, eligible.GetCurrentZoneName());
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.False(scenario.Game.IsResponseWindowOpen());
        Assert.False(scenario.Game.PassPriority(scenario.Active));
    }

    private static Scenario ReadyScenario(int biomass = 5)
    {
        PlayerState first = new PlayerState(CreateDeck(187000));
        PlayerState second = new PlayerState(CreateDeck(188000));
        GameInstance game = new GameInstance(
            first,
            second,
            new CardInstanceIDGenerator());
        Assert.True(GameTestSetup.StartAndKeepOpeningHands(game, first, second));
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());

        PlayerState active = game.GetActivePlayer()!;
        PlayerState opponent = active == first ? second : first;
        CardInstance instant = CreateMeteorShower(186100);
        Assert.True(instant.SendToHand());
        Assert.True(active.Hand.Push(instant));
        Assert.True(active.AddBiomass(biomass));

        return new Scenario(game, active, opponent, instant);
    }

    private static void PlayAndResolve(Scenario scenario)
    {
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant));
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Active));
    }

    private static CardInstance AddDinosaur(
        Scenario scenario,
        PlayerState controller,
        long instanceID,
        int size)
    {
        CardInstance dinosaur = CreateDinosaur(instanceID, size);
        Assert.True(scenario.Game.Board.AddCardToBoard(
            controller,
            dinosaur,
            BiomeType.Tundra));
        return dinosaur;
    }

    private static CardInstance CreateDinosaur(long instanceID, int size)
    {
        DinoCardData data = new DinoCardData(
            "Meteor Shower Test Dinosaur",
            TestCardIDs.FromInt((int)instanceID),
            1,
            5,
            3,
            2,
            size,
            -1,
            "meteor-shower-test-dinosaur",
            (int)TribeType.Tyrannosaurs,
            new List<string>(),
            new List<KeywordType>());
        return new CardInstance(data, instanceID);
    }

    private static CardInstance CreateMeteorShower(long instanceID)
    {
        EffectCardData data = new EffectCardData(
            "Meteor Shower",
            TestCardIDs.FromInt((int)instanceID),
            2,
            -1,
            CardType.Instant)
        {
            AbilityKeys = new List<string> { "meteor-shower-effect" }
        };
        return new CardInstance(data, instanceID);
    }

    private static CardInstance CreateAdaptation(long instanceID)
    {
        return new CardInstance(
            new EffectCardData(
                "Meteor Shower Test Adaptation",
                TestCardIDs.FromInt((int)instanceID),
                1,
                -1,
                CardType.Adaptation),
            instanceID);
    }

    private static CardInstance CreatePhenomenon(long instanceID)
    {
        return new CardInstance(
            new EffectCardData(
                "Meteor Shower Test Phenomenon",
                TestCardIDs.FromInt((int)instanceID),
                1,
                -1,
                CardType.Phenomenon),
            instanceID);
    }

    private static Deck CreateDeck(int firstInstanceID)
    {
        Deck deck = new Deck();
        for (int index = 0; index < 60; index++)
        {
            Assert.True(deck.Push(CreateDinosaur(firstInstanceID + index, 2)));
        }
        return deck;
    }

    private sealed record Scenario(
        GameInstance Game,
        PlayerState Active,
        PlayerState Opponent,
        CardInstance Instant);
}
