using Xunit;

public sealed class ToxicSporesTests
{
    [Fact]
    public void CreatesMappedEffect()
    {
        Scenario scenario = ReadyScenario(160000);
        CardAbilityEffectFactory factory = BuiltInInstantEffectRegistry.Create();

        Assert.True(factory.TryCreate(
            scenario.Instant,
            scenario.Active,
            null,
            out InstantEffect? effect));

        Assert.IsType<ToxicSporesInstantEffect>(effect);
        Assert.Same(scenario.Instant, effect!.InstantCard);
        Assert.Same(scenario.Active, effect.Controller);
    }

    [Fact]
    public void RejectsUnexpectedTargetOrChoices()
    {
        Scenario scenario = ReadyScenario(161000);
        CardInstance target = CreateDinosaur(scenario, 1000);
        CardInstance selectedCard = CreateDinosaur(scenario, 1001);
        CardInstance migrationDinosaur = CreateDinosaur(scenario, 1002);
        Assert.True(scenario.Game.Board.AddCardToBoard(
            scenario.Active,
            migrationDinosaur,
            BiomeType.Tundra));
        Assert.True(selectedCard.SendToHand());
        Assert.True(scenario.Active.Hand.Push(selectedCard));
        IReadOnlyList<DinosaurMigrationChoice> migrationChoices =
            new[]
            {
                new DinosaurMigrationChoice(
                    migrationDinosaur,
                    BiomeType.Wetlands)
            };
        string targetZoneBefore = target.GetCurrentZoneName();
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));

        AssertRejectedPlay(scenario, () => scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            target: target));
        AssertRejectedPlay(scenario, () => scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            selectedCard: selectedCard));
        AssertRejectedPlay(scenario, () => scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            selectedBiome: BiomeType.Wetlands));
        AssertRejectedPlay(scenario, () => scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            migrationChoices: migrationChoices));
        Assert.Equal(targetZoneBefore, target.GetCurrentZoneName());
        Assert.True(scenario.Active.Hand.Contains(selectedCard));
        Assert.Equal(BiomeType.Tundra, migrationDinosaur.GetCurrentBiome());
    }

    [Fact]
    public void RejectsPlayAfterCombat()
    {
        Scenario endPhase = ReadyScenario(162000);
        AdvanceEmptyCombatToEnd(endPhase);
        AssertRejectedAtCurrentPhase(endPhase);

        Scenario cleanupPhase = ReadyScenario(163000);
        AdvanceEmptyCombatToEnd(cleanupPhase);
        Assert.True(cleanupPhase.Game.AdvancePhase());
        Assert.Equal(
            GameInstance.GamePhases.Cleanup,
            cleanupPhase.Game.GetCurrentPhase);
        AssertRejectedAtCurrentPhase(cleanupPhase);
    }

    [Fact]
    public void UsesNormalInstantPaymentAndStack()
    {
        Scenario scenario = ReadyScenario(164000);
        Assert.Equal(10, scenario.Active.GetCurrentBiomass());
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));

        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant));

        Assert.Equal(8, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());
        Assert.True(scenario.Game.HasPendingEffects());
        ResolveInstant(scenario);

        Assert.Equal(8, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.False(scenario.Game.IsResponseWindowOpen());
    }

    [Fact]
    public void DoesNotApplyPoisonImmediately()
    {
        Scenario scenario = ReadyScenario(165000);
        CardInstance attacker = CreateAndPlaceDinosaur(
            scenario,
            1000,
            scenario.Active,
            Keywords.Haste);

        PlayAndResolveToxicSpores(scenario, scenario.Instant);

        Assert.False(attacker.HasCounter(Counters.Poison.Name));
        Assert.Equal(GameInstance.GamePhases.Main, scenario.Game.GetCurrentPhase);
    }

    [Fact]
    public void PoisonsEachAttackerAtCombatEnd()
    {
        Scenario scenario = ReadyScenario(166000);
        CardInstance firstAttacker = CreateAndPlaceDinosaur(
            scenario,
            1000,
            scenario.Active,
            Keywords.Haste);
        CardInstance secondAttacker = CreateAndPlaceDinosaur(
            scenario,
            1001,
            scenario.Active,
            Keywords.Haste);
        CardInstance blocker = CreateAndPlaceDinosaur(
            scenario,
            1002,
            scenario.Opponent,
            Keywords.Haste);
        CardInstance bystander = CreateAndPlaceDinosaur(
            scenario,
            1003,
            scenario.Opponent,
            Keywords.Haste);
        PlayAndResolveToxicSpores(scenario, scenario.Instant);

        BeginCombat(scenario);
        Assert.True(scenario.Game.DeclareAttackers(
            scenario.Active,
            new List<CardInstance> { firstAttacker, secondAttacker }));
        Assert.True(scenario.Game.DeclareBlocker(
            scenario.Opponent,
            secondAttacker,
            blocker));
        Assert.True(scenario.Game.FinishBlockerDeclaration());
        Assert.True(scenario.Game.ResolveCombat());
        Assert.True(scenario.Game.AdvancePhase());

        Assert.Equal(GameInstance.GamePhases.End, scenario.Game.GetCurrentPhase);
        AssertPoisonCount(firstAttacker, 1);
        AssertPoisonCount(secondAttacker, 1);
        AssertPoisonCount(blocker, 0);
        AssertPoisonCount(bystander, 0);
    }

    [Fact]
    public void PoisonsAttackerThatMigratedButRemainsInPlay()
    {
        Scenario scenario = ReadyScenario(167000);
        CardInstance attacker = CreateAndPlaceDinosaur(
            scenario,
            1000,
            scenario.Active,
            Keywords.Haste);
        PlayAndResolveToxicSpores(scenario, scenario.Instant);
        Assert.True(attacker.Migrate(BiomeType.Wetlands));

        ResolveCombatToEnd(scenario, attacker);

        Assert.Equal(CardZones.InPlay, attacker.GetCurrentZoneName());
        Assert.Equal(BiomeType.Wetlands, attacker.GetCurrentBiome());
        AssertPoisonCount(attacker, 1);
    }

    [Fact]
    public void SkipsAttackerThatLeftPlay()
    {
        Scenario scenario = ReadyScenario(168000);
        CardInstance attacker = CreateAndPlaceDinosaur(
            scenario,
            1000,
            scenario.Active,
            Keywords.Haste);
        PlayAndResolveToxicSpores(scenario, scenario.Instant);

        BeginCombat(scenario);
        Assert.True(scenario.Game.DeclareAttackers(
            scenario.Active,
            new List<CardInstance> { attacker }));
        Assert.True(scenario.Game.FinishBlockerDeclaration());
        Assert.True(scenario.Game.Board.SendCardToTarpits(attacker));
        Assert.True(scenario.Game.ResolveCombat());
        Assert.True(scenario.Game.AdvancePhase());

        Assert.Equal(CardZones.Tarpits, attacker.GetCurrentZoneName());
        Assert.Null(scenario.Game.Board.GetController(attacker));
        AssertPoisonCount(attacker, 0);
    }

    [Fact]
    public void PoisonImmuneAttackerDoesNotBlockPhaseAdvance()
    {
        Scenario scenario = ReadyScenario(169000);
        CardInstance attacker = CreateAndPlaceDinosaur(
            scenario,
            1000,
            scenario.Active,
            Keywords.Haste,
            Keywords.Immune);
        PlayAndResolveToxicSpores(scenario, scenario.Instant);

        ResolveCombatToEnd(scenario, attacker);

        Assert.Equal(GameInstance.GamePhases.End, scenario.Game.GetCurrentPhase);
        AssertPoisonCount(attacker, 0);
    }

    [Fact]
    public void NoAttackersConsumesEffect()
    {
        Scenario scenario = ReadyScenario(170000);
        CardInstance nextPlayersAttacker = CreateAndPlaceDinosaur(
            scenario,
            1000,
            scenario.Opponent,
            Keywords.Haste);
        PlayAndResolveToxicSpores(scenario, scenario.Instant);
        ResolveCombatToEnd(scenario);
        AssertPoisonCount(nextPlayersAttacker, 0);

        Assert.True(scenario.Game.AdvancePhase());
        Assert.True(scenario.Game.AdvancePhase());
        Assert.Same(scenario.Opponent, scenario.Game.GetActivePlayer());
        Assert.True(scenario.Game.AdvancePhase());
        Assert.True(scenario.Game.AdvancePhase());
        Assert.True(scenario.Game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Main, scenario.Game.GetCurrentPhase);
        Assert.True(scenario.Game.AdvancePhase());

        Assert.True(scenario.Game.DeclareAttackers(
            scenario.Opponent,
            new List<CardInstance> { nextPlayersAttacker }));
        Assert.True(scenario.Game.FinishBlockerDeclaration());
        Assert.True(scenario.Game.ResolveCombat());
        Assert.True(scenario.Game.AdvancePhase());

        Assert.Equal(GameInstance.GamePhases.End, scenario.Game.GetCurrentPhase);
        AssertPoisonCount(nextPlayersAttacker, 0);
    }

    [Fact]
    public void AddsToExistingPoison()
    {
        Scenario scenario = ReadyScenario(171000);
        CardInstance attacker = CreateAndPlaceDinosaur(
            scenario,
            1000,
            scenario.Active,
            Keywords.Haste);
        Assert.True(attacker.AddCounter(Counters.Poison.Name, 1));
        PlayAndResolveToxicSpores(scenario, scenario.Instant);

        ResolveCombatToEnd(scenario, attacker);

        AssertPoisonCount(attacker, 2);
    }

    [Fact]
    public void ThirdPoisonSendsAttackerToTarpits()
    {
        Scenario scenario = ReadyScenario(172000);
        CardInstance attacker = CreateAndPlaceDinosaur(
            scenario,
            1000,
            scenario.Active,
            Keywords.Haste);
        Assert.True(attacker.AddCounter(Counters.Poison.Name, 2));
        PlayAndResolveToxicSpores(scenario, scenario.Instant);

        ResolveCombatToEnd(scenario, attacker);

        Assert.Equal(CardZones.Tarpits, attacker.GetCurrentZoneName());
        Assert.Null(scenario.Game.Board.GetController(attacker));
        Assert.DoesNotContain(attacker, scenario.Game.Board.GetCardsInPlay());
        AssertPoisonCount(attacker, 0);
    }

    [Fact]
    public void PoisonDeathCleansUpAttachmentsAndControllerMapping()
    {
        Scenario scenario = ReadyScenario(173000);
        CardInstance attacker = CreateAndPlaceDinosaur(
            scenario,
            1000,
            scenario.Active,
            Keywords.Haste);
        Assert.True(attacker.AddCounter(Counters.Poison.Name, 2));
        CardInstance adaptation = CreateAdaptation(scenario, 1001);
        Assert.True(adaptation.SendToHand());
        Assert.True(scenario.Active.Hand.Push(adaptation));
        Assert.True(scenario.Game.Board.AttachAdaptation(
            scenario.Active,
            attacker,
            adaptation));
        PlayAndResolveToxicSpores(scenario, scenario.Instant);

        ResolveCombatToEnd(scenario, attacker);

        Assert.Equal(CardZones.Tarpits, attacker.GetCurrentZoneName());
        Assert.Equal(CardZones.Tarpits, adaptation.GetCurrentZoneName());
        Assert.Null(scenario.Game.Board.GetController(attacker));
        Assert.Null(scenario.Game.Board.GetController(adaptation));
        Assert.DoesNotContain(attacker, scenario.Game.Board.GetCardsInPlay());
        Assert.DoesNotContain(adaptation, scenario.Game.Board.GetCardsInPlay());
    }

    [Fact]
    public void MultipleToxicSporesStack()
    {
        Scenario scenario = ReadyScenario(174000);
        CardInstance attacker = CreateAndPlaceDinosaur(
            scenario,
            1000,
            scenario.Active,
            Keywords.Haste);
        CardInstance secondInstant = CreateToxicInstant(scenario, 1001);
        PlayAndResolveToxicSpores(scenario, scenario.Instant);
        PlayAndResolveToxicSpores(scenario, secondInstant);

        AssertPoisonCount(attacker, 0);
        Assert.Equal(6, scenario.Active.GetCurrentBiomass());
        ResolveCombatToEnd(scenario, attacker);

        AssertPoisonCount(attacker, 2);
    }

    [Fact]
    public void DoesNotApplyTwiceAtCombatEnd()
    {
        Scenario scenario = ReadyScenario(175000);
        CardInstance attacker = CreateAndPlaceDinosaur(
            scenario,
            1000,
            scenario.Active,
            Keywords.Haste);
        PlayAndResolveToxicSpores(scenario, scenario.Instant);

        BeginCombat(scenario);
        Assert.True(scenario.Game.DeclareAttackers(
            scenario.Active,
            new List<CardInstance> { attacker }));
        Assert.True(scenario.Game.FinishBlockerDeclaration());
        Assert.True(scenario.Game.ResolveCombat());
        Assert.True(scenario.Game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.End, scenario.Game.GetCurrentPhase);
        Assert.True(attacker.HasCounter(Counters.Poison.Name));

        Assert.True(scenario.Game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Cleanup, scenario.Game.GetCurrentPhase);
        Assert.True(attacker.HasCounter(Counters.Poison.Name));
        Assert.True(attacker.RemoveCounter(Counters.Poison.Name, 1));
        Assert.False(attacker.HasCounter(Counters.Poison.Name));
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
        return scenario with { Instant = CreateToxicInstant(scenario, 900) };
    }

    private static CardInstance CreateToxicInstant(Scenario scenario, int offset)
    {
        long instanceID = scenario.Seed + offset;
        EffectCardData data = new EffectCardData(
            "Toxic Spores",
            TestCardIDs.FromInt((int)instanceID),
            2,
            -1,
            CardType.Instant)
        {
            AbilityKeys = new List<string> { "toxic-spores-effect" }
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

    private static CardInstance CreateDinosaur(
        Scenario scenario,
        int offset,
        params KeywordType[] keywords)
    {
        long instanceID = scenario.Seed + offset;
        DinoCardData data = new DinoCardData(
            "Toxic Spores Dinosaur",
            TestCardIDs.FromInt((int)instanceID),
            0,
            5,
            3,
            2,
            2,
            -1,
            "toxic-spores-dinosaur",
            (int)TribeType.Tyrannosaurs,
            new List<string>(),
            keywords.ToList());
        return new CardInstance(data, instanceID);
    }

    private static CardInstance CreateAdaptation(Scenario scenario, int offset)
    {
        long instanceID = scenario.Seed + offset;
        EffectCardData data = new EffectCardData(
            "Toxic Spores Adaptation",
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
                "Toxic Spores Deck Dinosaur",
                TestCardIDs.FromInt((int)instanceID),
                0,
                1,
                0,
                0,
                1,
                -1,
                "toxic-spores-deck-dinosaur",
                (int)TribeType.Tyrannosaurs,
                new List<string>(),
                new List<KeywordType>());
            Assert.True(deck.Push(new CardInstance(data, instanceID)));
        }
        return deck;
    }

    private static void PlayAndResolveToxicSpores(
        Scenario scenario,
        CardInstance instant)
    {
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            instant));
        Assert.Equal(CardZones.Stack, instant.GetCurrentZoneName());
        Assert.True(scenario.Game.HasPendingEffects());
        ResolveInstant(scenario);
        Assert.Equal(CardZones.Tarpits, instant.GetCurrentZoneName());
    }

    private static void ResolveInstant(Scenario scenario)
    {
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Active));
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.False(scenario.Game.IsResponseWindowOpen());
    }

    private static void BeginCombat(Scenario scenario)
    {
        Assert.Equal(GameInstance.GamePhases.Main, scenario.Game.GetCurrentPhase);
        Assert.True(scenario.Game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Combat, scenario.Game.GetCurrentPhase);
    }

    private static void ResolveCombatToEnd(
        Scenario scenario,
        params CardInstance[] attackers)
    {
        BeginCombat(scenario);
        Assert.True(scenario.Game.DeclareAttackers(
            scenario.Active,
            attackers.ToList()));
        Assert.True(scenario.Game.FinishBlockerDeclaration());
        Assert.True(scenario.Game.ResolveCombat());
        Assert.True(scenario.Game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.End, scenario.Game.GetCurrentPhase);
    }

    private static void AdvanceEmptyCombatToEnd(Scenario scenario)
    {
        BeginCombat(scenario);
        Assert.True(scenario.Game.DeclareAttackers(
            scenario.Active,
            new List<CardInstance>()));
        Assert.True(scenario.Game.FinishBlockerDeclaration());
        Assert.True(scenario.Game.ResolveCombat());
        Assert.True(scenario.Game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.End, scenario.Game.GetCurrentPhase);
    }

    private static void AssertRejectedAtCurrentPhase(Scenario scenario)
    {
        int biomassBefore = scenario.Active.GetCurrentBiomass();
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));

        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant));

        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.Hand, scenario.Instant.GetCurrentZoneName());
        Assert.True(scenario.Active.Hand.Contains(scenario.Instant));
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.True(scenario.Game.IsResponseWindowOpen());
    }

    private static void AssertRejectedPlay(Scenario scenario, Func<bool> play)
    {
        int biomassBefore = scenario.Active.GetCurrentBiomass();

        Assert.False(play());

        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.Hand, scenario.Instant.GetCurrentZoneName());
        Assert.True(scenario.Active.Hand.Contains(scenario.Instant));
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.True(scenario.Game.IsResponseWindowOpen());
    }

    private static void AssertPoisonCount(CardInstance dinosaur, int expected)
    {
        for (int index = 0; index < expected; index++)
        {
            Assert.True(dinosaur.HasCounter(Counters.Poison.Name));
            Assert.True(dinosaur.RemoveCounter(Counters.Poison.Name, 1));
        }
        Assert.False(dinosaur.HasCounter(Counters.Poison.Name));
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
