using Xunit;

public sealed class FeedingFrenzyTests
{
    [Fact]
    public void FeedingFrenzyMappingCreatesCorrectEffect()
    {
        PlayerState controller = new PlayerState(new Deck());
        CardInstance instant = CreateInstant(113000);
        CardInstance target = CreateDinosaur(113001, new[] { Traits.Carnivore });

        Assert.True(BuiltInInstantEffectRegistry.Create().TryCreate(
            instant,
            controller,
            target,
            out InstantEffect? effect));
        Assert.IsType<FeedingFrenzyInstantEffect>(effect);
        Assert.Same(instant, effect!.InstantCard);
        Assert.Same(controller, effect.Controller);
    }

    [Fact]
    public void FeedingFrenzyAcceptsCarnivoreAndRejectsOtherDietsBeforePayment()
    {
        FeedingScenario carnivore = ReadyScenario(targetTraits: new[] { Traits.Carnivore });
        Assert.True(carnivore.Game.PlayMappedInstant(
            carnivore.Active,
            carnivore.Instant,
            carnivore.Target));
        ResolveAfterPlay(carnivore);
        Assert.True(carnivore.Target.HasKeyword(Keywords.Gorge.Name));

        FeedingScenario herbivore = ReadyScenario(targetTraits: new[] { Traits.Herbivore });
        AssertRejected(herbivore, herbivore.Target);

        FeedingScenario omnivore = ReadyScenario(targetTraits: new[] { Traits.Omnivore });
        AssertRejected(omnivore, omnivore.Target);
    }

    [Fact]
    public void FeedingFrenzyRejectsIllegalTargetsBeforePayment()
    {
        FeedingScenario missingTarget = ReadyScenario();
        AssertRejected(missingTarget, null);

        FeedingScenario nonDinosaur = ReadyScenario();
        AssertRejected(nonDinosaur, CreateInstant(113010));

        FeedingScenario dead = ReadyScenario();
        Assert.True(dead.Target.ModifyCurrentHealthWithoutDeathResolution(-5, false));
        AssertRejected(dead, dead.Target);

        FeedingScenario offBoard = ReadyScenario();
        AssertRejected(offBoard, CreateDinosaur(113011, new[] { Traits.Carnivore }));

        FeedingScenario enemyCamo = ReadyScenario(
            targetOpponent: true,
            targetKeywords: new[] { Keywords.Camo });
        AssertRejected(enemyCamo, enemyCamo.Target);
    }

    [Fact]
    public void FeedingFrenzyGrantsGorgeOnlyWhenInstantResolves()
    {
        FeedingScenario scenario = ReadyScenario();

        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        Assert.False(scenario.Target.HasKeyword(Keywords.Gorge.Name));

        ResolveAfterPlay(scenario);

        Assert.True(scenario.Target.HasKeyword(Keywords.Gorge.Name));
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }

    [Fact]
    public void FeedingFrenzyGorgeHealsWhenAttackerKillsEnemy()
    {
        FeedingScenario scenario = ReadyScenario(
            targetTraits: new[] { Traits.Carnivore });
        SetHealth(scenario.Target, 3);
        Assert.True(scenario.Target.ModifyCurrentAttack(7));
        CardInstance blocker = AddDinosaur(
            scenario.Game,
            scenario.Opponent,
            113020,
            BiomeType.Tundra,
            attack: 0);
        Assert.True(blocker.UntapCard());
        PlayAndResolve(scenario);
        Assert.True(scenario.Target.UntapCard());

        EnterCombatAndDeclareBlock(scenario.Game, scenario.Active, scenario.Target, scenario.Opponent, blocker);
        Assert.True(scenario.Game.ResolveCombat());

        Assert.Equal(CardZones.Tarpits, blocker.GetCurrentZoneName());
        Assert.Equal(5, scenario.Target.GetCurrentHealth());
    }

    [Fact]
    public void FeedingFrenzyGorgeHealsWhenBlockerKillsAttacker()
    {
        FeedingScenario scenario = ReadyScenario(
            targetOpponent: true,
            targetTraits: new[] { Traits.Carnivore });
        SetHealth(scenario.Target, 3);
        Assert.True(scenario.Target.ModifyCurrentAttack(7));
        CardInstance attacker = AddDinosaur(
            scenario.Game,
            scenario.Active,
            113021,
            BiomeType.Tundra,
            attack: 0);
        Assert.True(attacker.ModifyCurrentHealth(-4, false));
        PlayAndResolve(scenario);
        Assert.True(attacker.UntapCard());
        Assert.True(scenario.Target.UntapCard());

        EnterCombatAndDeclareBlock(scenario.Game, scenario.Active, attacker, scenario.Opponent, scenario.Target);
        Assert.True(scenario.Game.ResolveCombat());

        Assert.Equal(CardZones.Tarpits, attacker.GetCurrentZoneName());
        Assert.Equal(5, scenario.Target.GetCurrentHealth());
    }

    [Fact]
    public void FeedingFrenzyGorgeDoesNotHealForNonlethalOrUnblockedDamage()
    {
        FeedingScenario nonlethal = ReadyScenario(
            targetTraits: new[] { Traits.Carnivore });
        SetHealth(nonlethal.Target, 3);
        CardInstance blocker = AddDinosaur(
            nonlethal.Game,
            nonlethal.Opponent,
            113022,
            BiomeType.Tundra,
            attack: 0);
        Assert.True(blocker.UntapCard());
        PlayAndResolve(nonlethal);
        Assert.True(nonlethal.Target.UntapCard());

        EnterCombatAndDeclareBlock(nonlethal.Game, nonlethal.Active, nonlethal.Target, nonlethal.Opponent, blocker);
        Assert.True(nonlethal.Game.ResolveCombat());
        Assert.Equal(3, nonlethal.Target.GetCurrentHealth());
        Assert.Equal(4, blocker.GetCurrentHealth());

        FeedingScenario unblocked = ReadyScenario(
            targetTraits: new[] { Traits.Carnivore });
        SetHealth(unblocked.Target, 3);
        PlayAndResolve(unblocked);
        Assert.True(unblocked.Target.UntapCard());
        Assert.True(unblocked.Game.AdvancePhase());
        Assert.True(unblocked.Game.DeclareAttackers(
            unblocked.Active,
            new List<CardInstance> { unblocked.Target }));
        Assert.True(unblocked.Game.FinishBlockerDeclaration());
        Assert.True(unblocked.Game.ResolveCombat());

        Assert.Equal(3, unblocked.Target.GetCurrentHealth());
        Assert.Equal(37, unblocked.Opponent.GetHealth());
    }

    [Fact]
    public void FeedingFrenzyTemporaryGorgeExpiresAtCleanup()
    {
        FeedingScenario scenario = ReadyScenario(
            targetTraits: new[] { Traits.Carnivore });

        PlayAndResolve(scenario);
        Assert.True(scenario.Target.HasKeyword(Keywords.Gorge.Name));
        Assert.Empty(scenario.Target.GetPrintedKeywords());

        AdvanceToCleanup(scenario.Game, scenario.Active);

        Assert.False(scenario.Target.HasKeyword(Keywords.Gorge.Name));
    }

    [Fact]
    public void FeedingFrenzyPreservesPrintedGorgeAfterCleanup()
    {
        FeedingScenario scenario = ReadyScenario(
            targetTraits: new[] { Traits.Carnivore },
            targetKeywords: new[] { Keywords.Gorge });

        PlayAndResolve(scenario);
        Assert.True(scenario.Target.HasKeyword(Keywords.Gorge.Name));
        Assert.Single(scenario.Target.GetPrintedKeywords());

        AdvanceToCleanup(scenario.Game, scenario.Active);

        Assert.True(scenario.Target.HasKeyword(Keywords.Gorge.Name));
        Assert.Single(scenario.Target.GetCurrentKeywords());
    }

    [Fact]
    public void FeedingFrenzyDoesNothingIfTargetStopsBeingCarnivoreBeforeResolution()
    {
        FeedingScenario scenario = ReadyScenario(
            targetTraits: new[] { Traits.Carnivore });
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        Assert.True(scenario.Target.RemoveTrait(Traits.Carnivore));

        ResolveAfterPlay(scenario);

        Assert.False(scenario.Target.HasKeyword(Keywords.Gorge.Name));
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.False(scenario.Game.HasPendingEffects());
    }

    private static void AssertRejected(FeedingScenario scenario, CardInstance? target)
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
        Assert.False(scenario.Target.HasKeyword(Keywords.Gorge.Name));
    }

    private static void PlayAndResolve(FeedingScenario scenario)
    {
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        ResolveAfterPlay(scenario);
    }

    private static void ResolveAfterPlay(FeedingScenario scenario)
    {
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Active));
    }

    private static FeedingScenario ReadyScenario(
        bool targetOpponent = false,
        string[]? targetTraits = null,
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
            113030,
            BiomeType.Tundra,
            targetTraits ?? new[] { Traits.Carnivore },
            targetKeywords);
        CardInstance instant = CreateInstant(113031);
        Assert.True(instant.SendToHand());
        Assert.True(active.Hand.Push(instant));
        Assert.True(active.AddBiomass(2));
        Assert.True(game.OpenResponseWindow(active));

        return new FeedingScenario(game, active, opponent, target, instant);
    }

    private static CardInstance AddDinosaur(
        GameInstance game,
        PlayerState controller,
        long instanceID,
        BiomeType biome,
        string[]? traits = null,
        KeywordType[]? keywords = null,
        int attack = 3)
    {
        CardInstance card = CreateDinosaur(instanceID, traits, keywords, attack);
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
        PlayerState first = new PlayerState(CreateDeck(114000));
        PlayerState second = new PlayerState(CreateDeck(115000));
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

    private static CardInstance CreateInstant(long instanceID)
    {
        return new CardInstance(
            new EffectCardData(
                "Feeding Frenzy",
                TestCardIDs.FromInt((int)instanceID),
                2,
                -1,
                CardType.Instant)
            {
                AbilityKeys = new List<string> { "feeding-frenzy-effect" }
            },
            instanceID);
    }

    private static CardInstance CreateInstant(long instanceID, CardType cardType)
    {
        return new CardInstance(
            new EffectCardData(
                "Non-Dinosaur",
                TestCardIDs.FromInt((int)instanceID),
                1,
                -1,
                cardType),
            instanceID);
    }

    private static CardInstance CreateDinosaur(
        long instanceID,
        string[]? traits = null,
        KeywordType[]? keywords = null,
        int attack = 3)
    {
        DinoCardData data = new DinoCardData(
            "Feeding Frenzy Target",
            TestCardIDs.FromInt((int)instanceID),
            1,
            5,
            attack,
            2,
            2,
            -1,
            "feeding-frenzy-target",
            (int)TribeType.Tyrannosaurs,
            traits?.ToList() ?? new List<string>(),
            keywords?.ToList() ?? new List<KeywordType>());
        return new CardInstance(data, instanceID);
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

    private sealed record FeedingScenario(
        GameInstance Game,
        PlayerState Active,
        PlayerState Opponent,
        CardInstance Target,
        CardInstance Instant);
}
