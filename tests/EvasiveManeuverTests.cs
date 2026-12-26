using Xunit;

public sealed class EvasiveManeuverTests
{
    [Fact]
    public void EvasiveManeuverFactoryCreatesEffectAndRequiresItsChoices()
    {
        Scenario scenario = ReadyScenario(180000);
        CardInstance target = CreateAndPlaceDinosaur(
            scenario,
            1000,
            scenario.Active);
        CardAbilityEffectFactory factory = BuiltInInstantEffectRegistry.Create();

        Assert.True(factory.TryCreate(
            scenario.Instant,
            scenario.Active,
            target,
            null,
            BiomeType.Wetlands,
            out InstantEffect? effect));

        EvasiveManeuverInstantEffect evasive =
            Assert.IsType<EvasiveManeuverInstantEffect>(effect);
        Assert.Same(scenario.Instant, evasive.InstantCard);
        Assert.Same(scenario.Active, evasive.Controller);
        Assert.Same(target, evasive.Target);
        Assert.Equal(BiomeType.Wetlands, evasive.DestinationBiome);

        Assert.False(factory.TryCreate(
            scenario.Instant,
            scenario.Active,
            null,
            null,
            BiomeType.Wetlands,
            out _));
        Assert.False(factory.TryCreate(
            scenario.Instant,
            scenario.Active,
            target,
            null,
            null,
            out _));
        Assert.False(factory.TryCreate(
            scenario.Instant,
            scenario.Active,
            target,
            CreateDinosaur(scenario, 1001),
            BiomeType.Wetlands,
            out _));
    }

    [Fact]
    public void EvasiveManeuverRejectsMissingChoicesBeforePayment()
    {
        Scenario scenario = ReadyScenario(181000);
        CardInstance target = CreateAndPlaceDinosaur(
            scenario,
            1000,
            scenario.Active);
        CardInstance unexpectedCard = CreateDinosaur(scenario, 1001);
        Assert.True(unexpectedCard.SendToHand());
        Assert.True(scenario.Active.Hand.Push(unexpectedCard));
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));

        AssertRejectedPlay(scenario, () => scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            selectedBiome: BiomeType.Wetlands));
        AssertRejectedPlay(scenario, () => scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            target));
        AssertRejectedPlay(scenario, () => scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            target,
            unexpectedCard,
            BiomeType.Wetlands));

        Assert.True(scenario.Active.Hand.Contains(unexpectedCard));
    }

    [Fact]
    public void EvasiveManeuverRejectsNonDinosaurOffBoardAndDeadTargets()
    {
        Scenario nonDinosaur = ReadyScenario(182000);
        CardInstance adaptation = CreateNonDinosaur(nonDinosaur, 1000);
        PrepareTargetedResponse(nonDinosaur, adaptation);
        AssertRejectedPlay(nonDinosaur, () => PlayEvasive(
            nonDinosaur,
            adaptation,
            BiomeType.Wetlands));

        Scenario offBoard = ReadyScenario(183000);
        CardInstance outsideDinosaur = CreateDinosaur(offBoard, 1000);
        PrepareTargetedResponse(offBoard, outsideDinosaur);
        AssertRejectedPlay(offBoard, () => PlayEvasive(
            offBoard,
            outsideDinosaur,
            BiomeType.Wetlands));

        Scenario dead = ReadyScenario(184000);
        CardInstance deadDinosaur = CreateAndPlaceDinosaur(
            dead,
            1000,
            dead.Active);
        Assert.True(deadDinosaur.ModifyCurrentHealthWithoutDeathResolution(
            -deadDinosaur.GetCurrentHealth(),
            false));
        PrepareTargetedResponse(dead, deadDinosaur);
        AssertRejectedPlay(dead, () => PlayEvasive(
            dead,
            deadDinosaur,
            BiomeType.Wetlands));
    }

    [Fact]
    public void EvasiveManeuverRequiresMatchingTargetedPendingEffect()
    {
        Scenario noPending = ReadyScenario(185000);
        CardInstance target = CreateAndPlaceDinosaur(
            noPending,
            1000,
            noPending.Active);
        Assert.True(noPending.Game.OpenResponseWindow(noPending.Active));
        AssertRejectedPlay(noPending, () => PlayEvasive(
            noPending,
            target,
            BiomeType.Wetlands));

        Scenario untargeted = ReadyScenario(186000);
        CardInstance untargetedTarget = CreateAndPlaceDinosaur(
            untargeted,
            1000,
            untargeted.Active);
        Assert.True(untargeted.Game.AddPendingEffect(
            new TestUntargetedPendingEffect(untargeted.Active),
            untargeted.Active));
        Assert.True(untargeted.Game.PassPriority(untargeted.Opponent));
        AssertRejectedPlay(untargeted, () => PlayEvasive(
            untargeted,
            untargetedTarget,
            BiomeType.Wetlands));

        Scenario differentTarget = ReadyScenario(187000);
        CardInstance chosenTarget = CreateAndPlaceDinosaur(
            differentTarget,
            1000,
            differentTarget.Active);
        CardInstance pendingTarget = CreateAndPlaceDinosaur(
            differentTarget,
            1001,
            differentTarget.Active);
        PrepareTargetedResponse(differentTarget, pendingTarget);
        AssertRejectedPlay(differentTarget, () => PlayEvasive(
            differentTarget,
            chosenTarget,
            BiomeType.Wetlands));
    }

    [Fact]
    public void EvasiveManeuverRejectsInvalidDestinationsBeforePayment()
    {
        Scenario currentBiome = ReadyScenario(188000);
        CardInstance firstTarget = CreateAndPlaceDinosaur(
            currentBiome,
            1000,
            currentBiome.Active);
        PrepareTargetedResponse(currentBiome, firstTarget);
        AssertRejectedPlay(currentBiome, () => PlayEvasive(
            currentBiome,
            firstTarget,
            BiomeType.Tundra));

        Scenario nonAdjacent = ReadyScenario(189000);
        CardInstance secondTarget = CreateAndPlaceDinosaur(
            nonAdjacent,
            1000,
            nonAdjacent.Active);
        PrepareTargetedResponse(nonAdjacent, secondTarget);
        AssertRejectedPlay(nonAdjacent, () => PlayEvasive(
            nonAdjacent,
            secondTarget,
            BiomeType.Scorched_Earth));

        Scenario none = ReadyScenario(190000);
        CardInstance thirdTarget = CreateAndPlaceDinosaur(
            none,
            1000,
            none.Active);
        PrepareTargetedResponse(none, thirdTarget);
        AssertRejectedPlay(none, () => PlayEvasive(
            none,
            thirdTarget,
            BiomeType.None));
    }
    [Fact]
    public void EvasiveManeuverSpendsOnceMovesTargetAndResolvesBeforeUnderlyingInstant()
    {
        Scenario scenario = ReadyScenario(191000);
        CardInstance target = CreateDinosaur(scenario, 1000, abilityKeys: new[] { "metriacanthosaurus-effect" });
        Assert.True(scenario.Game.Board.AddCardToBoard(scenario.Active, target, BiomeType.Tundra));
        Assert.True(target.ApplyArmorDamage(1));
        CardInstance reinforce = CreateReinforceInstant(scenario, 1001);
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(scenario.Active, reinforce, target));
        Assert.Equal(CardZones.Stack, reinforce.GetCurrentZoneName());

        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PlayMappedInstant(scenario.Active, scenario.Instant, target, selectedBiome: BiomeType.Wetlands));

        Assert.Equal(6, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());
        Assert.Equal(BiomeType.Tundra, target.GetCurrentBiome());
        Assert.Equal(3, target.GetCurrentAttack());

        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Active));

        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.Equal(CardZones.Stack, reinforce.GetCurrentZoneName());
        Assert.Equal(BiomeType.Wetlands, target.GetCurrentBiome());
        Assert.Equal(5, target.GetCurrentAttack());
        Assert.Equal(1, target.GetCurrentDefense());
        Assert.True(scenario.Game.HasPendingEffects());
        Assert.True(scenario.Game.IsResponseWindowOpen());

        Assert.True(scenario.Game.PassPriority(scenario.Active));
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));

        Assert.Equal(CardZones.Tarpits, reinforce.GetCurrentZoneName());
        Assert.Equal(2, target.GetCurrentDefense());
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.False(scenario.Game.IsResponseWindowOpen());
        Assert.Equal(6, scenario.Active.GetCurrentBiomass());
    }
    [Fact]
    public void EvasiveManeuverLeavesStackCleanlyIfTargetLeavesPlayWhilePending()
    {
        Scenario scenario = ReadyScenario(192000);
        CardInstance target = CreateAndPlaceDinosaur(
            scenario,
            1000,
            scenario.Active);
        PrepareTargetedResponse(scenario, target);
        Assert.True(PlayEvasive(scenario, target, BiomeType.Wetlands));
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());
        Assert.True(scenario.Game.Board.SendCardToTarpits(target));

        ResolveTopEffect(scenario);

        Assert.Equal(CardZones.Tarpits, target.GetCurrentZoneName());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.True(scenario.Game.HasPendingEffects());
        ResolveUnderlyingEffect(scenario);
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.False(scenario.Game.IsResponseWindowOpen());
    }

    [Fact]
    public void EvasiveManeuverCanMoveTargetAfterNormalMigrationThisTurn()
    {
        Scenario scenario = ReadyScenario(193000);
        CardInstance target = CreateAndPlaceDinosaur(
            scenario,
            1000,
            scenario.Active);
        PrepareTargetedResponse(scenario, target);
        Assert.True(target.Migrate(BiomeType.Wetlands));
        Assert.True(PlayEvasive(scenario, target, BiomeType.Plains));

        ResolveTopEffect(scenario);

        Assert.Equal(BiomeType.Plains, target.GetCurrentBiome());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.True(scenario.Game.HasPendingEffects());
        ResolveUnderlyingEffect(scenario);
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.False(scenario.Game.IsResponseWindowOpen());
    }

    [Fact]
    public void EvasiveManeuverRejectsPlayWithoutPriority()
    {
        Scenario scenario = ReadyScenario(194000);
        CardInstance target = CreateAndPlaceDinosaur(
            scenario,
            1000,
            scenario.Active);
        Assert.True(scenario.Game.AddPendingEffect(
            new TestTargetedPendingEffect(scenario.Active, target),
            scenario.Active));
        int biomassBefore = scenario.Active.GetCurrentBiomass();

        Assert.False(PlayEvasive(scenario, target, BiomeType.Wetlands));

        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.Hand, scenario.Instant.GetCurrentZoneName());
        Assert.True(scenario.Active.Hand.Contains(scenario.Instant));
        Assert.True(scenario.Game.HasPendingEffects());
        Assert.True(scenario.Game.IsResponseWindowOpen());

        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(PlayEvasive(scenario, target, BiomeType.Wetlands));
    }

    [Fact]
    public void EvasiveManeuverRejectsOpposingCamoWithoutKeenEyes()
    {
        Scenario scenario = ReadyScenario(195000);
        CardInstance camoTarget = CreateAndPlaceDinosaur(
            scenario,
            1000,
            scenario.Opponent,
            Keywords.Camo);
        PrepareTargetedResponse(scenario, camoTarget);

        Assert.True(camoTarget.IsCamoActive());
        AssertRejectedPlay(scenario, () => PlayEvasive(
            scenario,
            camoTarget,
            BiomeType.Wetlands));

        Assert.True(camoTarget.IsCamoActive());
        Assert.Equal(BiomeType.Tundra, camoTarget.GetCurrentBiome());
    }

    private static Scenario ReadyScenario(int seed)
    {
        PlayerState first = new PlayerState(CreateDeck(seed));
        PlayerState second = new PlayerState(CreateDeck(seed + 100));
        GameInstance game = new GameInstance(
            first,
            second,
            new CardInstanceIDGenerator());
        Assert.True(GameTestSetup.StartAndKeepOpeningHands(game, first, second));
        PlayerState active = game.GetActivePlayer()!;
        PlayerState opponent = active == first ? second : first;
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Main, game.GetCurrentPhase);
        Assert.True(active.AddBiomass(10));
        Scenario scenario = new Scenario(game, active, opponent, seed);
        return scenario with { Instant = CreateEvasiveInstant(scenario, 900) };
    }

    private static CardInstance CreateEvasiveInstant(Scenario scenario, int offset)
    {
        long instanceID = scenario.Seed + offset;
        EffectCardData data = new EffectCardData(
            "Evasive Maneuver",
            TestCardIDs.FromInt((int)instanceID),
            2,
            -1,
            CardType.Instant)
        {
            AbilityKeys = new List<string> { "evasive-maneuver-effect" }
        };
        CardInstance instant = new CardInstance(data, instanceID);
        Assert.True(instant.SendToHand());
        Assert.True(scenario.Active.Hand.Push(instant));
        return instant;
    }

    private static CardInstance CreateReinforceInstant(Scenario scenario, int offset)
    {
        long instanceID = scenario.Seed + offset;
        EffectCardData data = new EffectCardData(
            "Reinforce",
            TestCardIDs.FromInt((int)instanceID),
            2,
            -1,
            CardType.Instant)
        {
            AbilityKeys = new List<string> { "reinforce-effect" }
        };
        CardInstance instant = new CardInstance(data, instanceID);
        Assert.True(instant.SendToHand());
        Assert.True(scenario.Active.Hand.Push(instant));
        return instant;
    }

    private static CardInstance CreateAndPlaceDinosaur(
        Scenario scenario,
        int offset,
        PlayerState controller,
        params KeywordType[] keywords)
    {
        CardInstance dinosaur = CreateDinosaur(scenario, offset, keywords);
        Assert.True(scenario.Game.Board.AddCardToBoard(
            controller,
            dinosaur,
            BiomeType.Tundra));
        return dinosaur;
    }
    private static CardInstance CreateDinosaur(Scenario scenario, int offset, KeywordType[]? keywords = null, string[]? abilityKeys = null)
    {
        long instanceID = scenario.Seed + offset;
        DinoCardData data = new DinoCardData("Evasive Maneuver Dinosaur", TestCardIDs.FromInt((int)instanceID), 0, 5, 3, 2, 2, -1, "evasive-maneuver-dinosaur", (int)TribeType.Tyrannosaurs, new List<string>(), keywords?.ToList() ?? new List<KeywordType>())
        {
            AbilityKeys = abilityKeys ?? Array.Empty<string>()
        };
        return new CardInstance(data, instanceID);
    }
    private static CardInstance CreateNonDinosaur(Scenario scenario, int offset)
    {
        long instanceID = scenario.Seed + offset;
        EffectCardData data = new EffectCardData(
            "Evasive Maneuver Non-Dinosaur",
            TestCardIDs.FromInt((int)instanceID),
            0,
            -1,
            CardType.Adaptation);
        return new CardInstance(data, instanceID);
    }

    private static Deck CreateDeck(int firstInstanceID)
    {
        Deck deck = new Deck();
        for (int index = 0; index < 60; index++)
        {
            long instanceID = firstInstanceID + index;
            DinoCardData data = new DinoCardData(
                "Evasive Maneuver Deck Dinosaur",
                TestCardIDs.FromInt((int)instanceID),
                0,
                1,
                0,
                0,
                1,
                -1,
                "evasive-maneuver-deck-dinosaur",
                (int)TribeType.Tyrannosaurs,
                new List<string>(),
                new List<KeywordType>());
            Assert.True(deck.Push(new CardInstance(data, instanceID)));
        }
        return deck;
    }

    private static bool PlayEvasive(
        Scenario scenario,
        CardInstance target,
        BiomeType destination) => scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            target,
            selectedBiome: destination);

    private static void PrepareTargetedResponse(
        Scenario scenario,
        CardInstance target)
    {
        Assert.True(scenario.Game.AddPendingEffect(
            new TestTargetedPendingEffect(scenario.Active, target),
            scenario.Active));
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.IsResponseWindowOpen());
        Assert.True(scenario.Game.HasPendingEffects());
    }

    private static void AssertRejectedPlay(Scenario scenario, Func<bool> play)
    {
        int biomassBefore = scenario.Active.GetCurrentBiomass();
        string zoneBefore = scenario.Instant.GetCurrentZoneName();
        bool pendingBefore = scenario.Game.HasPendingEffects();

        Assert.False(play());

        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
        Assert.Equal(zoneBefore, scenario.Instant.GetCurrentZoneName());
        Assert.True(scenario.Active.Hand.Contains(scenario.Instant));
        Assert.Equal(pendingBefore, scenario.Game.HasPendingEffects());
        Assert.True(scenario.Game.IsResponseWindowOpen());
    }

    private static void ResolveTopEffect(Scenario scenario)
    {
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Active));
    }

    private static void ResolveUnderlyingEffect(Scenario scenario)
    {
        Assert.True(scenario.Game.PassPriority(scenario.Active));
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
    }

    private sealed class TestTargetedPendingEffect : PendingEffect, ITargetedPendingEffect
    {
        public CardInstance Target { get; }

        public TestTargetedPendingEffect(PlayerState controller, CardInstance target)
            : base(null, controller)
        {
            Target = target;
        }

        public override bool Resolve(GameInstance game) => true;
    }

    private sealed class TestUntargetedPendingEffect : PendingEffect
    {
        public TestUntargetedPendingEffect(PlayerState controller)
            : base(null, controller)
        {
        }

        public override bool Resolve(GameInstance game) => true;
    }

    private sealed record Scenario(
        GameInstance Game,
        PlayerState Active,
        PlayerState Opponent,
        int Seed)
    {
        public CardInstance Instant { get; init; } = null!;
    }
}
