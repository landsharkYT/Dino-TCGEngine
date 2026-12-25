using Xunit;

public sealed class CorneredBeastTests
{
    [Fact]
    public void CorneredBeastMappingCreatesCorrectEffect()
    {
        PlayerState controller = new PlayerState(new Deck());
        CardInstance instant = CreateInstant(110000, "cornered-beast-effect");
        CardInstance target = CreateDinosaur(110001);

        Assert.True(BuiltInInstantEffectRegistry.Create().TryCreate(
            instant,
            controller,
            target,
            out InstantEffect? effect));
        Assert.IsType<CorneredBeastInstantEffect>(effect);
        Assert.Same(instant, effect!.InstantCard);
        Assert.Same(controller, effect.Controller);
    }

    [Fact]
    public void CorneredBeastRejectsIllegalTargetsBeforePayment()
    {
        CorneredScenario missingTarget = ReadyScenario();
        AssertRejected(missingTarget, null);

        CorneredScenario nonDinosaur = ReadyScenario();
        AssertRejected(nonDinosaur, CreateInstantTarget(110010));

        CorneredScenario dead = ReadyScenario();
        Assert.True(dead.Target.ModifyCurrentHealthWithoutDeathResolution(-5, false));
        AssertRejected(dead, dead.Target);

        CorneredScenario offBoard = ReadyScenario();
        AssertRejected(offBoard, CreateDinosaur(110011));

        CorneredScenario enemyCamo = ReadyScenario(
            targetOpponent: true,
            targetKeywords: new[] { Keywords.Camo });
        AssertRejected(enemyCamo, enemyCamo.Target);
    }

    [Fact]
    public void CorneredBeastGrantsAtTwoHpButNotThree()
    {
        CorneredScenario atTwo = ReadyScenario();
        SetHealth(atTwo.Target, 2);
        PlayAndResolve(atTwo);

        Assert.True(atTwo.Target.HasKeyword(Keywords.Puncture.Name));
        Assert.True(atTwo.Target.HasKeyword(Keywords.DoubleStrike.Name));

        CorneredScenario atThree = ReadyScenario();
        SetHealth(atThree.Target, 3);
        PlayAndResolve(atThree);

        Assert.False(atThree.Target.HasKeyword(Keywords.Puncture.Name));
        Assert.False(atThree.Target.HasKeyword(Keywords.DoubleStrike.Name));
    }

    [Fact]
    public void CorneredBeastChecksHpThresholdAtResolution()
    {
        CorneredScenario dropsToTwo = ReadyScenario();
        SetHealth(dropsToTwo.Target, 3);
        Assert.True(dropsToTwo.Game.PlayMappedInstant(
            dropsToTwo.Active,
            dropsToTwo.Instant,
            dropsToTwo.Target));
        Assert.True(dropsToTwo.Target.ModifyCurrentHealthWithoutDeathResolution(-1, false));

        ResolveAfterPlay(dropsToTwo);

        Assert.Equal(2, dropsToTwo.Target.GetCurrentHealth());
        Assert.True(dropsToTwo.Target.HasKeyword(Keywords.Puncture.Name));
        Assert.True(dropsToTwo.Target.HasKeyword(Keywords.DoubleStrike.Name));

        CorneredScenario healsToThree = ReadyScenario();
        SetHealth(healsToThree.Target, 2);
        Assert.True(healsToThree.Game.PlayMappedInstant(
            healsToThree.Active,
            healsToThree.Instant,
            healsToThree.Target));
        Assert.True(healsToThree.Target.ModifyCurrentHealth(1, false));

        ResolveAfterPlay(healsToThree);

        Assert.Equal(3, healsToThree.Target.GetCurrentHealth());
        Assert.False(healsToThree.Target.HasKeyword(Keywords.Puncture.Name));
        Assert.False(healsToThree.Target.HasKeyword(Keywords.DoubleStrike.Name));
    }

    [Fact]
    public void CorneredBeastAboveThresholdStillResolvesWithoutGrants()
    {
        CorneredScenario scenario = ReadyScenario();
        SetHealth(scenario.Target, 4);

        PlayAndResolve(scenario);

        Assert.False(scenario.Target.HasKeyword(Keywords.Puncture.Name));
        Assert.False(scenario.Target.HasKeyword(Keywords.DoubleStrike.Name));
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.False(scenario.Game.HasPendingEffects());
    }

    [Fact]
    public void CorneredBeastTemporaryPunctureIgnoresBlockerDefense()
    {
        CorneredScenario scenario = ReadyScenario(
            targetKeywords: new[] { Keywords.Venomous });
        SetHealth(scenario.Target, 2);
        CardInstance blocker = AddDinosaur(
            scenario.Game,
            scenario.Opponent,
            110020,
            BiomeType.Tundra);
        Assert.True(blocker.UntapCard());
        Assert.True(blocker.ModifyCurrentAttack(-3));
        PlayAndResolve(scenario);
        Assert.True(scenario.Target.UntapCard());

        EnterCombatAndDeclareBlock(scenario.Game, scenario.Active, scenario.Target, scenario.Opponent, blocker);
        Assert.True(scenario.Game.ResolveCombat());

        Assert.Equal(2, blocker.GetCurrentHealth());
        Assert.True(blocker.HasCounter(Counters.Poison.Name));
        Assert.True(blocker.RemoveCounter(Counters.Poison.Name, 1));
        Assert.True(blocker.HasCounter(Counters.Poison.Name));
        Assert.True(blocker.RemoveCounter(Counters.Poison.Name, 1));
        Assert.False(blocker.HasCounter(Counters.Poison.Name));
    }

    [Fact]
    public void CorneredBeastTemporaryDoubleStrikeProducesTwoHits()
    {
        CorneredScenario scenario = ReadyScenario(
            targetKeywords: new[] { Keywords.Venomous });
        SetHealth(scenario.Target, 2);
        CardInstance blocker = AddDinosaur(
            scenario.Game,
            scenario.Opponent,
            110021,
            BiomeType.Tundra);
        Assert.True(blocker.UntapCard());
        Assert.True(blocker.ModifyCurrentAttack(-3));
        PlayAndResolve(scenario);
        Assert.True(scenario.Target.UntapCard());

        EnterCombatAndDeclareBlock(scenario.Game, scenario.Active, scenario.Target, scenario.Opponent, blocker);
        List<(CardInstance source, CardInstance target, int damage)> firstHit =
            scenario.Game.CombatResolver.ResolveFirstCombatHit(
                scenario.Opponent,
                scenario.Game.CombatState);
        scenario.Game.CombatResolver.ApplyPendingCombatDamage(
            firstHit,
            scenario.Game.CombatState);

        Assert.Equal(3, blocker.GetCurrentHealth());
        Assert.True(blocker.HasCounter(Counters.Poison.Name));

        List<(CardInstance source, CardInstance target, int damage)> secondHit =
            scenario.Game.CombatResolver.ResolveSecondCombatHit(
                scenario.Opponent,
                scenario.Game.CombatState);
        scenario.Game.CombatResolver.ApplyPendingCombatDamage(
            secondHit,
            scenario.Game.CombatState);

        Assert.Equal(2, blocker.GetCurrentHealth());
        Assert.True(blocker.RemoveCounter(Counters.Poison.Name, 1));
        Assert.True(blocker.HasCounter(Counters.Poison.Name));
        Assert.True(blocker.RemoveCounter(Counters.Poison.Name, 1));
        Assert.False(blocker.HasCounter(Counters.Poison.Name));
    }

    [Fact]
    public void CorneredBeastGrantsExpireAtCleanupAndPreservePrintedKeywords()
    {
        CorneredScenario scenario = ReadyScenario(
            targetKeywords: new[] { Keywords.Puncture, Keywords.DoubleStrike });
        SetHealth(scenario.Target, 2);

        PlayAndResolve(scenario);
        Assert.True(scenario.Target.HasKeyword(Keywords.Puncture.Name));
        Assert.True(scenario.Target.HasKeyword(Keywords.DoubleStrike.Name));
        Assert.Equal(2, scenario.Target.GetPrintedKeywords().Count);

        AdvanceToCleanup(scenario.Game, scenario.Active);
        Assert.True(scenario.Target.HasKeyword(Keywords.Puncture.Name));
        Assert.True(scenario.Target.HasKeyword(Keywords.DoubleStrike.Name));
        Assert.Equal(2, scenario.Target.GetCurrentKeywords().Count);
    }

    [Fact]
    public void CorneredBeastTemporaryGrantsExpireAtCleanup()
    {
        CorneredScenario scenario = ReadyScenario();
        SetHealth(scenario.Target, 2);

        PlayAndResolve(scenario);
        Assert.True(scenario.Target.HasKeyword(Keywords.Puncture.Name));
        Assert.True(scenario.Target.HasKeyword(Keywords.DoubleStrike.Name));

        AdvanceToCleanup(scenario.Game, scenario.Active);

        Assert.False(scenario.Target.HasKeyword(Keywords.Puncture.Name));
        Assert.False(scenario.Target.HasKeyword(Keywords.DoubleStrike.Name));
    }

    [Fact]
    public void CorneredBeastDoesNothingIfTargetBecomesIllegalBeforeResolution()
    {
        CorneredScenario scenario = ReadyScenario(targetOpponent: true);
        SetHealth(scenario.Target, 2);
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        Assert.True(scenario.Target.AddKeyword(Keywords.Camo.Name, 1));

        ResolveAfterPlay(scenario);

        Assert.False(scenario.Target.HasKeyword(Keywords.Puncture.Name));
        Assert.False(scenario.Target.HasKeyword(Keywords.DoubleStrike.Name));
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }

    private static void AssertRejected(CorneredScenario scenario, CardInstance? target)
    {
        int biomassBefore = scenario.Active.GetCurrentBiomass();

        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            target));
        Assert.True(scenario.Active.Hand.Contains(scenario.Instant));
        Assert.Equal(CardZones.Hand, scenario.Instant.GetCurrentZoneName());
        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
        Assert.True(scenario.Game.IsResponseWindowOpen());
        Assert.False(scenario.Target.HasKeyword(Keywords.Puncture.Name));
        Assert.False(scenario.Target.HasKeyword(Keywords.DoubleStrike.Name));
    }

    private static void PlayAndResolve(CorneredScenario scenario)
    {
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        ResolveAfterPlay(scenario);
    }

    private static void ResolveAfterPlay(CorneredScenario scenario)
    {
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Active));
    }

    private static CorneredScenario ReadyScenario(
        bool targetOpponent = false,
        KeywordType[]? targetKeywords = null)
    {
        GameInstance game = CreateStartedGame(
            out PlayerState active,
            out PlayerState opponent);
        AdvanceToMain(game);
        PlayerState targetController = targetOpponent ? opponent : active;
        CardInstance target = AddDinosaur(
            game,
            targetController,
            110030,
            BiomeType.Tundra,
            targetKeywords);
        CardInstance instant = CreateInstant(110031, "cornered-beast-effect");
        Assert.True(instant.SendToHand());
        Assert.True(active.Hand.Push(instant));
        Assert.True(active.AddBiomass(2));
        Assert.True(game.OpenResponseWindow(active));

        return new CorneredScenario(game, active, opponent, target, instant);
    }

    private static CardInstance AddDinosaur(
        GameInstance game,
        PlayerState controller,
        long instanceID,
        BiomeType biome,
        KeywordType[]? keywords = null)
    {
        CardInstance card = CreateDinosaur(instanceID, keywords);
        Assert.True(game.Board.AddCardToBoard(controller, card, biome));
        return card;
    }

    private static void EnterCombatAndDeclareBlock(
        GameInstance game,
        PlayerState attackerPlayer,
        CardInstance attacker,
        PlayerState defender,
        CardInstance blocker)
    {
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Combat, game.GetCurrentPhase);
        Assert.True(game.DeclareAttackers(
            attackerPlayer,
            new List<CardInstance> { attacker }));
        Assert.True(game.DeclareBlocker(defender, attacker, blocker));
        Assert.True(game.FinishBlockerDeclaration());
    }

    private static void AdvanceToCleanup(GameInstance game, PlayerState active)
    {
        Assert.True(game.AdvancePhase());
        Assert.True(game.DeclareAttackers(active, new List<CardInstance>()));
        Assert.True(game.FinishBlockerDeclaration());
        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Cleanup, game.GetCurrentPhase);
        Assert.True(game.AdvancePhase());
    }

    private static void SetHealth(CardInstance card, int health)
    {
        int difference = health - card.GetCurrentHealth();
        Assert.True(card.ModifyCurrentHealthWithoutDeathResolution(difference, false));
        Assert.Equal(health, card.GetCurrentHealth());
    }

    private static GameInstance CreateStartedGame(
        out PlayerState active,
        out PlayerState opponent)
    {
        PlayerState first = new PlayerState(CreateDeck(111000));
        PlayerState second = new PlayerState(CreateDeck(112000));
        GameInstance game = new GameInstance(
            first,
            second,
            new CardInstanceIDGenerator());

        Assert.True(GameTestSetup.StartAndKeepOpeningHands(game, first, second));
        active = game.GetActivePlayer()!;
        opponent = active == first ? second : first;
        return game;
    }

    private static void AdvanceToMain(GameInstance game)
    {
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Main, game.GetCurrentPhase);
    }

    private static CardInstance CreateInstant(long instanceID, string abilityKey)
    {
        return new CardInstance(
            new EffectCardData(
                "Cornered Beast",
                TestCardIDs.FromInt((int)instanceID),
                2,
                -1,
                CardType.Instant)
            {
                AbilityKeys = new List<string> { abilityKey }
            },
            instanceID);
    }

    private static CardInstance CreateDinosaur(
        long instanceID,
        KeywordType[]? keywords = null)
    {
        DinoCardData data = new DinoCardData(
            "Cornered Beast Target",
            TestCardIDs.FromInt((int)instanceID),
            1,
            5,
            3,
            2,
            2,
            -1,
            "cornered-beast-target",
            (int)TribeType.Tyrannosaurs,
            new List<string>(),
            keywords?.ToList() ?? new List<KeywordType>());
        return new CardInstance(data, instanceID);
    }

    private static CardInstance CreateInstantTarget(long instanceID)
    {
        return new CardInstance(
            new EffectCardData(
                "Not A Dinosaur",
                TestCardIDs.FromInt((int)instanceID),
                1,
                -1,
                CardType.Instant),
            instanceID);
    }

    private static Deck CreateDeck(int firstInstanceID)
    {
        Deck deck = new Deck();
        for (int index = 0; index < 60; index++)
        {
            Assert.True(deck.Push(CreateDinosaur(firstInstanceID + index)));
        }
        return deck;
    }

    private sealed record CorneredScenario(
        GameInstance Game,
        PlayerState Active,
        PlayerState Opponent,
        CardInstance Target,
        CardInstance Instant);
}
