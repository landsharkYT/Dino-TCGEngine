using Xunit;

public sealed class TerritorialDisputeTests
{
    [Fact]
    public void TerritorialDisputeKeyCreatesMappedEffect()
    {
        Scenario scenario = ReadyScenario(100000);
        CardInstance first = CreateAndPlaceDinosaur(scenario, 1000);
        CardInstance second = CreateAndPlaceDinosaur(scenario, 1001);
        CardInstance instant = CreateInstant(scenario, 1002);

        CardAbilityEffectFactory factory = BuiltInInstantEffectRegistry.Create();

        Assert.True(factory.TryCreate(
            instant,
            scenario.Caster,
            first,
            second,
            out InstantEffect? effect));
        Assert.IsType<TerritorialDisputeInstantEffect>(effect);
        Assert.Same(instant, effect!.InstantCard);
        Assert.Same(scenario.Caster, effect.Controller);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void TerritorialDisputeAcceptsAnyControllerCombination(
        bool firstIsOpponent,
        bool secondIsOpponent)
    {
        Scenario scenario = ReadyScenario(101000);
        PlayerState firstController = firstIsOpponent
            ? scenario.Opponent
            : scenario.Caster;
        PlayerState secondController = secondIsOpponent
            ? scenario.Opponent
            : scenario.Caster;
        CardInstance first = CreateAndPlaceDinosaur(
            scenario,
            1000,
            controller: firstController);
        CardInstance second = CreateAndPlaceDinosaur(
            scenario,
            1001,
            controller: secondController);
        CardInstance instant = CreateInstant(scenario, 1002);

        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Caster,
            instant,
            first,
            second));
        Assert.Equal(CardZones.Stack, instant.GetCurrentZoneName());
        Assert.Equal(8, scenario.Caster.GetCurrentBiomass());
    }

    [Fact]
    public void TerritorialDisputeRejectsSelectingTheSameDinosaurTwice()
    {
        Scenario scenario = ReadyScenario(102000);
        CardInstance dinosaur = CreateAndPlaceDinosaur(scenario, 1000);
        CardInstance instant = CreateInstant(scenario, 1001);

        AssertRejected(scenario, instant, dinosaur, dinosaur);
    }

    [Fact]
    public void TerritorialDisputeRejectsNonDinosaurTarget()
    {
        Scenario scenario = ReadyScenario(103000);
        CardInstance dinosaur = CreateAndPlaceDinosaur(scenario, 1000);
        CardInstance nonDinosaur = CreateNonDinosaur(scenario, 1001);
        CardInstance instant = CreateInstant(scenario, 1002);

        AssertRejected(scenario, instant, dinosaur, nonDinosaur);
    }

    [Fact]
    public void TerritorialDisputeRejectsDinosaurOutsidePlay()
    {
        Scenario scenario = ReadyScenario(104000);
        CardInstance first = CreateAndPlaceDinosaur(scenario, 1000);
        CardInstance second = CreateDinosaur(scenario, 1001);
        CardInstance instant = CreateInstant(scenario, 1002);

        AssertRejected(scenario, instant, first, second);
    }

    [Fact]
    public void TerritorialDisputeRejectsDeadDinosaur()
    {
        Scenario scenario = ReadyScenario(105000);
        CardInstance first = CreateAndPlaceDinosaur(scenario, 1000);
        CardInstance second = CreateAndPlaceDinosaur(scenario, 1001);
        Assert.True(second.ModifyCurrentHealthWithoutDeathResolution(-5, false));
        CardInstance instant = CreateInstant(scenario, 1002);

        Assert.Equal(0, second.GetCurrentHealth());
        AssertRejected(scenario, instant, first, second);
    }

    [Fact]
    public void TerritorialDisputeRejectsDinosaursInDifferentBiomes()
    {
        Scenario scenario = ReadyScenario(106000);
        CardInstance first = CreateAndPlaceDinosaur(
            scenario,
            1000,
            biome: BiomeType.Tundra);
        CardInstance second = CreateAndPlaceDinosaur(
            scenario,
            1001,
            biome: BiomeType.Wetlands);
        CardInstance instant = CreateInstant(scenario, 1002);

        AssertRejected(scenario, instant, first, second);
    }

    [Fact]
    public void TerritorialDisputeRejectsOpposingCamoDinosaur()
    {
        Scenario scenario = ReadyScenario(107000);
        CardInstance first = CreateAndPlaceDinosaur(scenario, 1000);
        CardInstance camo = CreateDinosaur(
            scenario,
            1001,
            keywords: new[] { Keywords.Camo });
        Assert.True(scenario.Game.Board.AddCardToBoard(
            scenario.Opponent,
            camo,
            BiomeType.Tundra));
        CardInstance instant = CreateInstant(scenario, 1002);

        Assert.True(camo.IsCamoActive());
        AssertRejected(scenario, instant, first, camo);
    }

    [Fact]
    public void TerritorialDisputeAllowsCastersOwnCamoDinosaur()
    {
        Scenario scenario = ReadyScenario(108000);
        CardInstance first = CreateAndPlaceDinosaur(
            scenario,
            1000,
            keywords: new[] { Keywords.Camo });
        CardInstance second = CreateAndPlaceDinosaur(scenario, 1001);
        CardInstance instant = CreateInstant(scenario, 1002);

        Assert.True(first.IsCamoActive());
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Caster,
            instant,
            first,
            second));
        Assert.Equal(8, scenario.Caster.GetCurrentBiomass());
    }

    [Fact]
    public void TerritorialDisputeUsesEffectiveAttackAndDefenseAndPaysOnce()
    {
        Scenario scenario = ReadyScenario(109000);
        CardInstance first = CreateAndPlaceDinosaur(
            scenario,
            1000,
            health: 10,
            attack: 3,
            defense: 2);
        CardInstance second = CreateAndPlaceDinosaur(
            scenario,
            1001,
            health: 10,
            attack: 3,
            defense: 2);
        Assert.True(first.ModifyCurrentAttack(2));
        Assert.True(first.ApplyArmorDamage(1));
        CardInstance instant = CreateInstant(scenario, 1002);

        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Caster,
            instant,
            first,
            second));
        Assert.Equal(8, scenario.Caster.GetCurrentBiomass());
        Assert.Equal(CardZones.Stack, instant.GetCurrentZoneName());

        Resolve(scenario);

        // First takes 3 ATK - 1 current DEF; second takes 5 ATK - 2 current DEF.
        Assert.Equal(8, first.GetCurrentHealth());
        Assert.Equal(7, second.GetCurrentHealth());
        Assert.Equal(CardZones.Tarpits, instant.GetCurrentZoneName());
        Assert.Equal(8, scenario.Caster.GetCurrentBiomass());
    }

    [Fact]
    public void TerritorialDisputeDamageCannotFallBelowZero()
    {
        Scenario scenario = ReadyScenario(110000);
        CardInstance first = CreateAndPlaceDinosaur(
            scenario,
            1000,
            attack: 1,
            defense: 7);
        CardInstance second = CreateAndPlaceDinosaur(
            scenario,
            1001,
            attack: 2,
            defense: 8);
        CardInstance instant = CreateInstant(scenario, 1002);

        PlayAndResolve(scenario, instant, first, second);

        Assert.Equal(5, first.GetCurrentHealth());
        Assert.Equal(5, second.GetCurrentHealth());
    }

    [Fact]
    public void TerritorialDisputeAppliesBothLethalDamageAmounts()
    {
        Scenario scenario = ReadyScenario(111000);
        CardInstance first = CreateAndPlaceDinosaur(
            scenario,
            1000,
            controller: scenario.Caster,
            attack: 4,
            defense: 2);
        CardInstance second = CreateAndPlaceDinosaur(
            scenario,
            1001,
            controller: scenario.Opponent,
            attack: 4,
            defense: 2);
        Assert.True(first.ModifyCurrentHealthWithoutDeathResolution(-3, false));
        Assert.True(second.ModifyCurrentHealthWithoutDeathResolution(-3, false));
        CardInstance instant = CreateInstant(scenario, 1002);

        PlayAndResolve(scenario, instant, first, second);

        Assert.Equal(5, first.GetCurrentHealth());
        Assert.Equal(5, second.GetCurrentHealth());
        Assert.Equal(CardZones.Tarpits, first.GetCurrentZoneName());
        Assert.Equal(CardZones.Tarpits, second.GetCurrentZoneName());
        Assert.Null(scenario.Game.Board.GetController(first));
        Assert.Null(scenario.Game.Board.GetController(second));
        Assert.DoesNotContain(first, scenario.Game.Board.GetCardsInPlay());
        Assert.DoesNotContain(second, scenario.Game.Board.GetCardsInPlay());
    }

    [Fact]
    public void TerritorialDisputeResultDoesNotDependOnTargetOrder()
    {
        (int firstHealth, int secondHealth) forward = ResolvePairInOrder(
            112000,
            reverse: false);
        (int firstHealth, int secondHealth) reversed = ResolvePairInOrder(
            113000,
            reverse: true);

        Assert.Equal(forward, reversed);
    }

    [Fact]
    public void TerritorialDisputeDoesNothingIfTargetLeavesPlayWhilePending()
    {
        Scenario scenario = ReadyScenario(114000);
        CardInstance first = CreateAndPlaceDinosaur(scenario, 1000);
        CardInstance second = CreateAndPlaceDinosaur(scenario, 1001);
        CardInstance instant = CreateInstant(scenario, 1002);
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Caster,
            instant,
            first,
            second));

        Assert.True(scenario.Game.Board.SendCardToTarpits(first));
        Resolve(scenario);

        Assert.Equal(CardZones.Tarpits, first.GetCurrentZoneName());
        Assert.Equal(5, second.GetCurrentHealth());
        Assert.Equal(CardZones.Tarpits, instant.GetCurrentZoneName());
    }

    [Fact]
    public void TerritorialDisputeDoesNothingIfPairStopsSharingBiomeWhilePending()
    {
        Scenario scenario = ReadyScenario(115000);
        CardInstance first = CreateAndPlaceDinosaur(
            scenario,
            1000,
            biome: BiomeType.Tundra);
        CardInstance second = CreateAndPlaceDinosaur(
            scenario,
            1001,
            biome: BiomeType.Tundra);
        CardInstance instant = CreateInstant(scenario, 1002);
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Caster,
            instant,
            first,
            second));

        Assert.True(scenario.Game.Board.MigrateCard(first, BiomeType.Wetlands));
        Resolve(scenario);

        Assert.Equal(BiomeType.Wetlands, first.GetCurrentBiome());
        Assert.Equal(BiomeType.Tundra, second.GetCurrentBiome());
        Assert.Equal(5, first.GetCurrentHealth());
        Assert.Equal(5, second.GetCurrentHealth());
        Assert.Equal(CardZones.Tarpits, instant.GetCurrentZoneName());
    }

    [Fact]
    public void TerritorialDisputeLethalDamageCanBeSavedByRegeneration()
    {
        Scenario scenario = ReadyScenario(116000);
        CardInstance regenerating = CreateAndPlaceDinosaur(
            scenario,
            1000,
            controller: scenario.Caster,
            keywords: new[] { Keywords.Regeneration });
        CardInstance strongOpponent = CreateAndPlaceDinosaur(
            scenario,
            1001,
            controller: scenario.Opponent);
        Assert.True(strongOpponent.ModifyCurrentAttack(7));
        CardInstance instant = CreateInstant(scenario, 1002);

        PlayAndResolve(scenario, instant, regenerating, strongOpponent);

        Assert.Equal(CardZones.InPlay, regenerating.GetCurrentZoneName());
        Assert.Equal(5, regenerating.GetCurrentHealth());
        Assert.True(regenerating.HasUsedRegenerationThisTurn());
        Assert.Equal(6, scenario.Caster.GetCurrentBiomass());
        Assert.Equal(4, strongOpponent.GetCurrentHealth());
    }

    [Fact]
    public void TerritorialDisputeLethalCleanupDestroysAttachments()
    {
        Scenario scenario = ReadyScenario(117000);
        CardInstance doomed = CreateAndPlaceDinosaur(
            scenario,
            1000,
            controller: scenario.Caster);
        CardInstance attacker = CreateAndPlaceDinosaur(
            scenario,
            1001,
            controller: scenario.Opponent);
        Assert.True(attacker.ModifyCurrentAttack(7));
        CardInstance adaptation = CreateAdaptation(scenario, 1002);
        Assert.True(scenario.Caster.Hand.Push(adaptation));
        Assert.True(scenario.Game.Board.AttachAdaptation(
            scenario.Caster,
            doomed,
            adaptation));
        CardInstance instant = CreateInstant(scenario, 1003);

        PlayAndResolve(scenario, instant, doomed, attacker);

        Assert.Equal(CardZones.Tarpits, doomed.GetCurrentZoneName());
        Assert.Equal(CardZones.Tarpits, adaptation.GetCurrentZoneName());
        Assert.Null(scenario.Game.Board.GetController(doomed));
        Assert.Null(scenario.Game.Board.GetController(adaptation));
        Assert.DoesNotContain(doomed, scenario.Game.Board.GetCardsInPlay());
        Assert.Equal(4, attacker.GetCurrentHealth());
    }

    [Fact]
    public void TerritorialDisputeDoesNotTriggerDeathThroes()
    {
        Scenario scenario = ReadyScenario(118000);
        CardInstance deathThroes = CreateAndPlaceDinosaur(
            scenario,
            1000,
            keywords: new[] { Keywords.DeathThroes });
        CardInstance strongOpponent = CreateAndPlaceDinosaur(
            scenario,
            1001,
            controller: scenario.Opponent);
        Assert.True(strongOpponent.ModifyCurrentAttack(7));
        CardInstance instant = CreateInstant(scenario, 1002);

        PlayAndResolve(scenario, instant, deathThroes, strongOpponent);

        Assert.Equal(CardZones.Tarpits, deathThroes.GetCurrentZoneName());
        Assert.Equal(4, strongOpponent.GetCurrentHealth());
    }

    [Fact]
    public void TerritorialDisputeDoesNotTriggerCombatOnlyGorge()
    {
        Scenario scenario = ReadyScenario(119000);
        CardInstance gorge = CreateAndPlaceDinosaur(
            scenario,
            1000,
            keywords: new[] { Keywords.Gorge });
        CardInstance nearlyDead = CreateAndPlaceDinosaur(
            scenario,
            1001,
            controller: scenario.Opponent);
        Assert.True(gorge.ModifyCurrentHealthWithoutDeathResolution(-2, false));
        Assert.True(nearlyDead.ModifyCurrentHealthWithoutDeathResolution(-4, false));
        CardInstance instant = CreateInstant(scenario, 1002);

        PlayAndResolve(scenario, instant, gorge, nearlyDead);

        Assert.Equal(CardZones.Tarpits, nearlyDead.GetCurrentZoneName());
        Assert.Equal(2, gorge.GetCurrentHealth());
    }

    private static (int firstHealth, int secondHealth) ResolvePairInOrder(
        int seed,
        bool reverse)
    {
        Scenario scenario = ReadyScenario(seed);
        CardInstance first = CreateAndPlaceDinosaur(
            scenario,
            1000,
            health: 12,
            attack: 6,
            defense: 1);
        CardInstance second = CreateAndPlaceDinosaur(
            scenario,
            1001,
            health: 12,
            attack: 2,
            defense: 5);
        CardInstance instant = CreateInstant(scenario, 1002);

        PlayAndResolve(
            scenario,
            instant,
            reverse ? second : first,
            reverse ? first : second);

        return (first.GetCurrentHealth(), second.GetCurrentHealth());
    }

    private static void PlayAndResolve(
        Scenario scenario,
        CardInstance instant,
        CardInstance first,
        CardInstance second)
    {
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Caster,
            instant,
            first,
            second));
        Assert.Equal(CardZones.Stack, instant.GetCurrentZoneName());
        Resolve(scenario);
        Assert.Equal(CardZones.Tarpits, instant.GetCurrentZoneName());
    }

    private static void Resolve(Scenario scenario)
    {
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Caster));
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.False(scenario.Game.IsResponseWindowOpen());
    }

    private static void AssertRejected(
        Scenario scenario,
        CardInstance instant,
        CardInstance first,
        CardInstance second)
    {
        int biomassBefore = scenario.Caster.GetCurrentBiomass();
        int firstHealthBefore = first.GetCurrentHealth();
        int secondHealthBefore = second.GetCurrentHealth();
        string firstZoneBefore = first.GetCurrentZoneName();
        string secondZoneBefore = second.GetCurrentZoneName();

        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Caster,
            instant,
            first,
            second));

        Assert.Equal(CardZones.Hand, instant.GetCurrentZoneName());
        Assert.True(scenario.Caster.Hand.Contains(instant));
        Assert.Equal(biomassBefore, scenario.Caster.GetCurrentBiomass());
        Assert.Equal(firstHealthBefore, first.GetCurrentHealth());
        Assert.Equal(secondHealthBefore, second.GetCurrentHealth());
        Assert.Equal(firstZoneBefore, first.GetCurrentZoneName());
        Assert.Equal(secondZoneBefore, second.GetCurrentZoneName());
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.True(scenario.Game.IsResponseWindowOpen());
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
        PlayerState caster = game.GetActivePlayer()!;
        PlayerState opponent = caster == first ? second : first;
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Main, game.GetCurrentPhase);
        Assert.True(caster.AddBiomass(10));
        Assert.True(game.OpenResponseWindow(caster));

        return new Scenario(game, caster, opponent, seed);
    }

    private static CardInstance CreateAndPlaceDinosaur(
        Scenario scenario,
        int offset,
        PlayerState? controller = null,
        BiomeType biome = BiomeType.Tundra,
        int health = 5,
        int attack = 3,
        int defense = 2,
        KeywordType[]? keywords = null)
    {
        CardInstance dinosaur = CreateDinosaur(
            scenario,
            offset,
            health,
            attack,
            defense,
            keywords);
        Assert.True(scenario.Game.Board.AddCardToBoard(
            controller ?? scenario.Caster,
            dinosaur,
            biome));
        return dinosaur;
    }

    private static CardInstance CreateDinosaur(
        Scenario scenario,
        int offset,
        int health = 5,
        int attack = 3,
        int defense = 2,
        KeywordType[]? keywords = null)
    {
        long instanceID = scenario.Seed + offset;
        DinoCardData data = new DinoCardData(
            "Territorial Dispute Dinosaur",
            TestCardIDs.FromInt((int)instanceID),
            0,
            health,
            attack,
            defense,
            2,
            -1,
            "territorial-dispute-dinosaur",
            (int)TribeType.Tyrannosaurs,
            new List<string>(),
            keywords?.ToList() ?? new List<KeywordType>());

        return new CardInstance(data, instanceID);
    }

    private static CardInstance CreateInstant(Scenario scenario, int offset)
    {
        long instanceID = scenario.Seed + offset;
        EffectCardData data = new EffectCardData(
            "Territorial Dispute",
            TestCardIDs.FromInt((int)instanceID),
            2,
            -1,
            CardType.Instant)
        {
            AbilityKeys = new[] { "territorial-dispute-effect" }
        };
        CardInstance instant = new CardInstance(data, instanceID);
        Assert.True(instant.SendToHand());
        Assert.True(scenario.Caster.Hand.Push(instant));
        return instant;
    }

    private static CardInstance CreateNonDinosaur(Scenario scenario, int offset)
    {
        long instanceID = scenario.Seed + offset;
        EffectCardData data = new EffectCardData(
            "Not a Dinosaur",
            TestCardIDs.FromInt((int)instanceID),
            0,
            -1,
            CardType.Adaptation);
        return new CardInstance(data, instanceID);
    }

    private static CardInstance CreateAdaptation(Scenario scenario, int offset)
    {
        long instanceID = scenario.Seed + offset;
        EffectCardData data = new EffectCardData(
            "Territorial Dispute Adaptation",
            TestCardIDs.FromInt((int)instanceID),
            0,
            -1,
            CardType.Adaptation);
        CardInstance adaptation = new CardInstance(data, instanceID);
        Assert.True(adaptation.SendToHand());
        return adaptation;
    }

    private static Deck CreateDeck(int firstInstanceID)
    {
        Deck deck = new Deck();
        for (int index = 0; index < 60; index++)
        {
            long instanceID = firstInstanceID + index;
            DinoCardData data = new DinoCardData(
                "Territorial Dispute Deck Dinosaur",
                TestCardIDs.FromInt((int)instanceID),
                0,
                1,
                0,
                0,
                1,
                -1,
                "territorial-dispute-deck-dinosaur",
                (int)TribeType.Tyrannosaurs,
                new List<string>(),
                new List<KeywordType>());
            Assert.True(deck.Push(new CardInstance(data, instanceID)));
        }
        return deck;
    }

    private sealed record Scenario(
        GameInstance Game,
        PlayerState Caster,
        PlayerState Opponent,
        int Seed);
}
