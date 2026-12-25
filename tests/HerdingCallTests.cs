using Xunit;

public sealed class HerdingCallTests
{
    [Fact]
    public void HerdingCallKeyCreatesHerdingCallEffect()
    {
        CardAbilityEffectFactory factory = BuiltInInstantEffectRegistry.Create();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance card = CreateHerdingCallCard(99000);
        CardInstance target = CreateDinosaur(99001);

        Assert.True(factory.TryCreate(
            card,
            controller,
            target,
            out InstantEffect? effect));
        Assert.IsType<HerdingCallInstantEffect>(effect);
        Assert.Same(card, effect!.InstantCard);
        Assert.Same(controller, effect.Controller);
    }

    [Fact]
    public void HerdingCallRequiresATarget()
    {
        CardAbilityEffectFactory factory = BuiltInInstantEffectRegistry.Create();

        Assert.False(factory.TryCreate(
            CreateHerdingCallCard(99002),
            new PlayerState(new Deck()),
            null,
            out InstantEffect? effect));
        Assert.Null(effect);
    }

    [Fact]
    public void HerdingCallRejectsNonDinosaurTarget()
    {
        HerdingScenario scenario = ReadyScenario();

        AssertRejected(scenario, CreatePlainInstant(99003));
    }

    [Fact]
    public void HerdingCallRejectsDinosaurNotInPlay()
    {
        HerdingScenario scenario = ReadyScenario();

        AssertRejected(scenario, CreateDinosaur(99004));
    }

    [Fact]
    public void HerdingCallRejectsDeadDinosaur()
    {
        HerdingScenario scenario = ReadyScenario();
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-5, false));

        AssertRejected(scenario, scenario.Target);
    }

    [Fact]
    public void HerdingCallRejectsNonHerbivore()
    {
        HerdingScenario scenario = ReadyScenario(targetHerbivore: false);

        AssertRejected(scenario, scenario.Target);
    }

    [Fact]
    public void HerdingCallRejectsEnemyCamoTargetBeforePayment()
    {
        HerdingScenario scenario = ReadyScenario(
            targetOpponent: true,
            targetKeywords: new[] { Keywords.Camo });

        AssertRejected(scenario, scenario.Target);
    }

    [Fact]
    public void HerdingCallAllowsFriendlyCamoTarget()
    {
        HerdingScenario scenario = ReadyScenario(
            targetKeywords: new[] { Keywords.Camo });

        PlayAndResolve(scenario);

        Assert.Equal(4, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void HerdingCallGivesTwoDefenseWithoutSameSpeciesCompanion()
    {
        HerdingScenario scenario = ReadyScenario();

        PlayAndResolve(scenario);

        Assert.Equal(4, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void HerdingCallGivesFourDefenseWithSameSpeciesCompanion()
    {
        HerdingScenario scenario = ReadyScenario();
        AddCompanion(scenario, 99005, scenario.Active, BiomeType.Tundra);

        PlayAndResolve(scenario);

        Assert.Equal(6, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void HerdingCallDoesNotCountTheTargetAsItsOwnCompanion()
    {
        HerdingScenario scenario = ReadyScenario();

        PlayAndResolve(scenario);

        Assert.Equal(4, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void HerdingCallDoesNotCountOpponentControlledSameSpeciesDinosaur()
    {
        HerdingScenario scenario = ReadyScenario();
        AddCompanion(scenario, 99006, scenario.Opponent, BiomeType.Tundra);

        PlayAndResolve(scenario);

        Assert.Equal(4, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void HerdingCallCountsSameSpeciesCompanionInAnotherBiome()
    {
        HerdingScenario scenario = ReadyScenario();
        AddCompanion(scenario, 99007, scenario.Active, BiomeType.Wetlands);

        PlayAndResolve(scenario);

        Assert.Equal(6, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void HerdingCallCanTargetOpponentHerbivore()
    {
        HerdingScenario scenario = ReadyScenario(targetOpponent: true);

        PlayAndResolve(scenario);

        Assert.Equal(4, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void HerdingCallUsesFourDefenseInsteadOfAddingTwoAndFour()
    {
        HerdingScenario scenario = ReadyScenario();
        AddCompanion(scenario, 99008, scenario.Active, BiomeType.Tundra);

        PlayAndResolve(scenario);

        Assert.Equal(6, scenario.Target.GetCurrentDefense());
        Assert.NotEqual(8, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void HerdingCallUsesTwoDefenseWhenTargetHasNoSpeciesKey()
    {
        HerdingScenario scenario = ReadyScenario(targetSpeciesKey: null);
        AddCompanion(
            scenario,
            99009,
            scenario.Active,
            BiomeType.Tundra,
            speciesKey: null);

        PlayAndResolve(scenario);

        Assert.Equal(4, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void HerdingCallChecksSameSpeciesConditionAtResolution()
    {
        HerdingScenario scenario = ReadyScenario();
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        AddCompanion(scenario, 99010, scenario.Active, BiomeType.Tundra);

        ResolveAfterPlay(scenario);

        Assert.Equal(6, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void HerdingCallUsesTwoDefenseIfCompanionLeavesBeforeResolution()
    {
        HerdingScenario scenario = ReadyScenario();
        CardInstance companion = AddCompanion(
            scenario,
            99011,
            scenario.Active,
            BiomeType.Tundra);
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        Assert.True(scenario.Game.Board.RemoveCardFromBoard(companion));

        ResolveAfterPlay(scenario);

        Assert.Equal(4, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void HerdingCallUsesFourDefenseIfCompanionAppearsBeforeResolution()
    {
        HerdingScenario scenario = ReadyScenario();
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        AddCompanion(scenario, 99012, scenario.Active, BiomeType.Tundra);

        ResolveAfterPlay(scenario);

        Assert.Equal(6, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void HerdingCallDoesNothingIfTargetBecomesIllegalBeforeResolution()
    {
        HerdingScenario scenario = ReadyScenario(targetOpponent: true);
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        Assert.True(scenario.Target.AddKeyword(Keywords.Camo.Name, 1));

        ResolveAfterPlay(scenario);

        Assert.Equal(2, scenario.Target.GetCurrentDefense());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }

    [Fact]
    public void HerdingCallAddsDefenseOnlyWhenInstantResolves()
    {
        HerdingScenario scenario = ReadyScenario();

        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        Assert.Equal(2, scenario.Target.GetCurrentDefense());

        ResolveAfterPlay(scenario);
        Assert.Equal(4, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void HerdingCallDefenseBonusExpiresAtCleanup()
    {
        HerdingScenario scenario = ReadyScenario();
        PlayAndResolve(scenario);
        Assert.Equal(4, scenario.Target.GetCurrentDefense());

        AdvanceToCleanup(scenario.Game);
        Assert.True(scenario.Game.AdvancePhase());

        Assert.Equal(2, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void HerdingCallDoesNotHealOrRepairArmor()
    {
        HerdingScenario scenario = ReadyScenario();
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-1, false));
        Assert.True(scenario.Target.ApplyArmorDamage(1));

        PlayAndResolve(scenario);

        Assert.Equal(4, scenario.Target.GetCurrentHealth());
        Assert.Equal(3, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void HerdingCallDefenseBonusAccountsForExistingArmorDamage()
    {
        HerdingScenario scenario = ReadyScenario();
        Assert.True(scenario.Target.ApplyArmorDamage(1));

        PlayAndResolve(scenario);

        Assert.Equal(3, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void HerdingCallRejectsIllegalTargetWithoutSpendingBiomassOrMovingInstant()
    {
        HerdingScenario scenario = ReadyScenario(targetHerbivore: false);
        int biomassBefore = scenario.Active.GetCurrentBiomass();

        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
        Assert.True(scenario.Active.Hand.Contains(scenario.Instant));
        Assert.Equal(CardZones.Hand, scenario.Instant.GetCurrentZoneName());
        Assert.True(scenario.Game.IsResponseWindowOpen());
    }

    [Fact]
    public void HerdingCallSpendsItsPrintedCostOfTwo()
    {
        HerdingScenario scenario = ReadyScenario(activeBiomass: 5);

        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        Assert.Equal(3, scenario.Active.GetCurrentBiomass());

        ResolveAfterPlay(scenario);
        Assert.Equal(3, scenario.Active.GetCurrentBiomass());
    }

    [Fact]
    public void HerdingCallMovesInstantToTarpitsAfterResolution()
    {
        HerdingScenario scenario = ReadyScenario();

        PlayAndResolve(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.Contains(scenario.Instant, scenario.Active.Tarpits.GetCards());
    }

    [Fact]
    public async Task ConcurrentHerdingCallResolutionAppliesBonusOnce()
    {
        HerdingScenario scenario = ReadyScenario();
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));

        bool[] passes = await Task.WhenAll(
            Task.Run(() => scenario.Game.PassPriority(scenario.Active)),
            Task.Run(() => scenario.Game.PassPriority(scenario.Active)));

        Assert.True(passes.Count(result => result) <= 1);
        Assert.Equal(4, scenario.Target.GetCurrentDefense());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }

    private static void AssertRejected(
        HerdingScenario scenario,
        CardInstance attemptedTarget)
    {
        int biomassBefore = scenario.Active.GetCurrentBiomass();

        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            attemptedTarget));
        Assert.True(scenario.Active.Hand.Contains(scenario.Instant));
        Assert.Equal(CardZones.Hand, scenario.Instant.GetCurrentZoneName());
        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
        Assert.True(scenario.Game.IsResponseWindowOpen());
        Assert.Equal(CardZones.InPlay, scenario.Target.GetCurrentZoneName());
    }

    private static void PlayAndResolve(HerdingScenario scenario)
    {
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        ResolveAfterPlay(scenario);
    }

    private static void ResolveAfterPlay(HerdingScenario scenario)
    {
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Active));
    }

    private static HerdingScenario ReadyScenario(
        bool targetOpponent = false,
        bool targetHerbivore = true,
        string? targetSpeciesKey = "herding-species",
        int targetSize = 2,
        int activeBiomass = 2,
        KeywordType[]? targetKeywords = null,
        bool openResponse = true)
    {
        GameInstance game = CreateStartedGame(
            out PlayerState active,
            out PlayerState opponent);
        AdvanceToMain(game);
        PlayerState targetController = targetOpponent ? opponent : active;
        CardInstance target = CreateDinosaur(
            99020,
            targetSpeciesKey,
            targetSize,
            targetHerbivore,
            targetKeywords);
        Assert.True(game.Board.AddCardToBoard(
            targetController,
            target,
            BiomeType.Tundra));

        CardInstance instant = CreateHerdingCallCard(99021);
        Assert.True(instant.SendToHand() && active.Hand.Push(instant));
        if (activeBiomass > 0)
        {
            Assert.True(active.AddBiomass(activeBiomass));
        }
        if (openResponse)
        {
            Assert.True(game.OpenResponseWindow(active));
        }

        return new HerdingScenario(
            game,
            active,
            opponent,
            target,
            instant);
    }

    private static CardInstance AddCompanion(
        HerdingScenario scenario,
        long instanceID,
        PlayerState controller,
        BiomeType biome,
        string? speciesKey = "herding-species")
    {
        CardInstance companion = CreateDinosaur(
            instanceID,
            speciesKey,
            2,
            herbivore: false);
        Assert.True(scenario.Game.Board.AddCardToBoard(
            controller,
            companion,
            biome));
        return companion;
    }

    private static GameInstance CreateStartedGame(
        out PlayerState active,
        out PlayerState opponent)
    {
        PlayerState first = new PlayerState(CreateDeck(99100));
        PlayerState second = new PlayerState(CreateDeck(99200));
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

    private static void AdvanceToCleanup(GameInstance game)
    {
        Assert.True(game.AdvancePhase());
        PlayerState active = game.GetActivePlayer()!;
        Assert.True(game.DeclareAttackers(
            active,
            new List<CardInstance>()));
        Assert.True(game.FinishBlockerDeclaration());
        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Cleanup, game.GetCurrentPhase);
    }

    private static Deck CreateDeck(int firstInstanceID)
    {
        Deck deck = new Deck();
        for (int index = 0; index < 60; index++)
        {
            Assert.True(deck.Push(CreateDinosaur(
                firstInstanceID + index,
                "deck-species",
                2,
                herbivore: false)));
        }
        return deck;
    }

    private static CardInstance CreateHerdingCallCard(long instanceID)
    {
        return new CardInstance(
            new EffectCardData(
                "Herding Call",
                TestCardIDs.FromInt((int)instanceID),
                2,
                -1,
                CardType.Instant)
            {
                AbilityKeys = new List<string> { "herding-call-effect" }
            },
            instanceID);
    }

    private static CardInstance CreatePlainInstant(long instanceID)
    {
        return new CardInstance(
            new EffectCardData(
                "Plain Instant",
                TestCardIDs.FromInt((int)instanceID),
                1,
                -1,
                CardType.Instant),
            instanceID);
    }

    private static CardInstance CreateDinosaur(
        long instanceID,
        string? speciesKey = "herding-species",
        int size = 2,
        bool herbivore = true,
        KeywordType[]? keywords = null)
    {
        DinoCardData data = new DinoCardData(
            "Herding Call Dinosaur",
            TestCardIDs.FromInt((int)instanceID),
            1,
            5,
            3,
            2,
            size,
            -1,
            speciesKey,
            (int)TribeType.Tyrannosaurs,
            herbivore
                ? new List<string> { Traits.Herbivore }
                : new List<string>(),
            keywords?.ToList() ?? new List<KeywordType>());
        return new CardInstance(data, instanceID);
    }

    private sealed record HerdingScenario(
        GameInstance Game,
        PlayerState Active,
        PlayerState Opponent,
        CardInstance Target,
        CardInstance Instant);
}
