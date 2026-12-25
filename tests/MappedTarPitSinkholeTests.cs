using Xunit;

public sealed class MappedTarPitSinkholeTests
{
    [Fact]
    public void TarPitSinkholeKeyCreatesCorrectEffect()
    {
        CardAbilityEffectFactory factory = BuiltInInstantEffectRegistry.Create();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance card = CreateSinkholeCard(90100);
        CardInstance target = CreateDinosaur(90101, 0);

        Assert.True(factory.TryCreate(
            card,
            controller,
            target,
            out InstantEffect? effect));
        Assert.IsType<TarPitSinkholeInstantEffect>(effect);
        Assert.Same(card, effect!.InstantCard);
        Assert.Same(controller, effect.Controller);
    }

    [Fact]
    public void TarPitSinkholeRequiresATarget()
    {
        CardAbilityEffectFactory factory = BuiltInInstantEffectRegistry.Create();

        Assert.False(factory.TryCreate(
            CreateSinkholeCard(90102),
            new PlayerState(new Deck()),
            null,
            out InstantEffect? effect));
        Assert.Null(effect);
    }

    [Fact]
    public void UnknownTarPitSinkholeKeyDoesNotCreateEffect()
    {
        CardAbilityEffectFactory factory = BuiltInInstantEffectRegistry.Create();

        Assert.False(factory.TryCreate(
            CreateInstantWithKeys(90103, "unknown-sinkhole-effect"),
            new PlayerState(new Deck()),
            CreateDinosaur(90104, 0),
            out InstantEffect? effect));
        Assert.Null(effect);
    }

    [Fact]
    public void FactoryRejectsNonInstantTarPitSinkholeCard()
    {
        CardAbilityEffectFactory factory = BuiltInInstantEffectRegistry.Create();
        CardInstance dinosaur = CreateDinosaur(
            90105,
            0,
            abilityKeys: new[] { "tar-pit-sinkhole-effect" });

        Assert.False(factory.TryCreate(
            dinosaur,
            new PlayerState(new Deck()),
            CreateDinosaur(90106, 0),
            out InstantEffect? effect));
        Assert.Null(effect);
    }

    [Fact]
    public void TarPitSinkholeAcceptsTappedDinosaur()
    {
        SinkholeScenario scenario = ReadyScenario();

        PlayAndResolve(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Target.GetCurrentZoneName());
    }

    [Fact]
    public void TarPitSinkholeRejectsUntappedDinosaur()
    {
        SinkholeScenario scenario = ReadyScenario(targetTapped: false);

        AssertRejected(scenario, scenario.Target);
    }

    [Fact]
    public void TarPitSinkholeRejectsNonDinosaurTarget()
    {
        SinkholeScenario scenario = ReadyScenario();

        AssertRejected(
            scenario,
            CreateInstantWithKeys(90107, "tar-pit-sinkhole-effect"));
    }

    [Fact]
    public void TarPitSinkholeRejectsOffBoardTarget()
    {
        SinkholeScenario scenario = ReadyScenario();

        AssertRejected(scenario, CreateDinosaur(90108, 0));
    }

    [Fact]
    public void TarPitSinkholeRejectsTargetInHand()
    {
        SinkholeScenario scenario = ReadyScenario();
        CardInstance target = CreateDinosaur(90109, 0);
        Assert.True(target.SendToHand());

        AssertRejected(scenario, target);
    }

    [Fact]
    public void TarPitSinkholeRejectsTargetInTarpits()
    {
        SinkholeScenario scenario = ReadyScenario();
        CardInstance target = CreateDinosaur(90110, 0);
        Assert.True(target.SendToTarpits());

        AssertRejected(scenario, target);
    }

    [Fact]
    public void TarPitSinkholeRejectsTargetInExile()
    {
        SinkholeScenario scenario = ReadyScenario();
        CardInstance target = CreateDinosaur(90111, 0);
        Assert.True(target.SendToExile());

        AssertRejected(scenario, target);
    }

    [Fact]
    public void TarPitSinkholeRejectsDeadTarget()
    {
        SinkholeScenario scenario = ReadyScenario();
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-5, false));

        AssertRejected(scenario, scenario.Target);
    }

    [Fact]
    public void TarPitSinkholeRejectsEnemyCamoTarget()
    {
        SinkholeScenario scenario = ReadyScenario(
            targetOpponent: true,
            targetKeywords: new[] { Keywords.Camo });

        AssertRejected(scenario, scenario.Target);
    }

    [Fact]
    public void TarPitSinkholeAllowsFriendlyCamoTarget()
    {
        SinkholeScenario scenario = ReadyScenario(
            targetKeywords: new[] { Keywords.Camo });

        PlayAndResolve(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Target.GetCurrentZoneName());
    }

    [Fact]
    public void TarPitSinkholeAllowsEnemyTargetWithoutCamo()
    {
        SinkholeScenario scenario = ReadyScenario(targetOpponent: true);

        PlayAndResolve(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Target.GetCurrentZoneName());
    }

    [Fact]
    public void TarPitSinkholeDoesNotCheckStarvationCost()
    {
        SinkholeScenario scenario = ReadyScenario(targetCost: 0);

        PlayAndResolve(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Target.GetCurrentZoneName());
    }

    [Fact]
    public void TarPitSinkholeAllowsTargetWithAnyBiomassCost()
    {
        SinkholeScenario scenario = ReadyScenario(targetCost: 999);

        PlayAndResolve(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Target.GetCurrentZoneName());
    }

    [Fact]
    public void TarPitSinkholeUsesItsPrintedCost()
    {
        SinkholeScenario scenario = ReadyScenario(activeBiomass: 5);

        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Sinkhole,
            scenario.Target));
        Assert.Equal(3, scenario.Active.GetCurrentBiomass());

        ResolveAfterPlay(scenario);
        Assert.Equal(3, scenario.Active.GetCurrentBiomass());
    }

    [Fact]
    public void TarPitSinkholeRejectsInsufficientBiomass()
    {
        SinkholeScenario scenario = ReadyScenario(activeBiomass: 1);

        AssertRejected(scenario, scenario.Target);
    }

    [Fact]
    public void TarPitSinkholeDoesNotSpendBiomassWhenTargetIsIllegal()
    {
        SinkholeScenario scenario = ReadyScenario(targetTapped: false);
        int biomassBefore = scenario.Active.GetCurrentBiomass();

        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Sinkhole,
            scenario.Target));
        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
    }

    [Fact]
    public void TarPitSinkholeDoesNotMoveCardWhenTargetIsIllegal()
    {
        SinkholeScenario scenario = ReadyScenario(targetTapped: false);

        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Sinkhole,
            scenario.Target));
        Assert.Equal(CardZones.Hand, scenario.Sinkhole.GetCurrentZoneName());
        Assert.True(scenario.Active.Hand.Contains(scenario.Sinkhole));
    }

    [Fact]
    public void TarPitSinkholeLeavesTargetUntouchedWhenRejected()
    {
        SinkholeScenario scenario = ReadyScenario(targetTapped: false);
        string zoneBefore = scenario.Target.GetCurrentZoneName();
        int healthBefore = scenario.Target.GetCurrentHealth();
        bool tappedBefore = scenario.Target.IsTapped();

        AssertRejected(scenario, scenario.Target);

        Assert.Equal(zoneBefore, scenario.Target.GetCurrentZoneName());
        Assert.Equal(healthBefore, scenario.Target.GetCurrentHealth());
        Assert.Equal(tappedBefore, scenario.Target.IsTapped());
    }

    [Fact]
    public void TarPitSinkholeMovesToStackBeforeResolution()
    {
        SinkholeScenario scenario = ReadyScenario();

        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Sinkhole,
            scenario.Target));
        Assert.Equal(CardZones.Stack, scenario.Sinkhole.GetCurrentZoneName());
        Assert.Equal(CardZones.InPlay, scenario.Target.GetCurrentZoneName());
        Assert.True(scenario.Game.HasPendingEffects());
    }

    [Fact]
    public void TarPitSinkholeMovesTappedTargetToTarpits()
    {
        SinkholeScenario scenario = ReadyScenario();

        PlayAndResolve(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Target.GetCurrentZoneName());
    }

    [Fact]
    public void TarPitSinkholeMovesItselfToTarpitsAfterResolution()
    {
        SinkholeScenario scenario = ReadyScenario();

        PlayAndResolve(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Sinkhole.GetCurrentZoneName());
        Assert.Contains(scenario.Sinkhole, scenario.Active.Tarpits.GetCards());
    }

    [Fact]
    public void TarPitSinkholeRequiresTwoPriorityPasses()
    {
        SinkholeScenario scenario = ReadyScenario();

        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Sinkhole,
            scenario.Target));
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.Equal(CardZones.Stack, scenario.Sinkhole.GetCurrentZoneName());
        Assert.True(scenario.Game.PassPriority(scenario.Active));
        Assert.Equal(CardZones.Tarpits, scenario.Sinkhole.GetCurrentZoneName());
    }

    [Fact]
    public void TarPitSinkholePassesPriorityToOpponent()
    {
        SinkholeScenario scenario = ReadyScenario();

        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Sinkhole,
            scenario.Target));
        Assert.Same(scenario.Opponent, scenario.Game.GetPriorityPlayer());
    }

    [Fact]
    public void TarPitSinkholeClosesResponseWindowAfterResolution()
    {
        SinkholeScenario scenario = ReadyScenario();

        PlayAndResolve(scenario);

        Assert.False(scenario.Game.IsResponseWindowOpen());
        Assert.Null(scenario.Game.GetPriorityPlayer());
    }

    [Fact]
    public void TarPitSinkholeResolvesOnlyOnce()
    {
        SinkholeScenario scenario = ReadyScenario();

        PlayAndResolve(scenario);

        Assert.False(scenario.Game.PassPriority(scenario.Active));
        Assert.Equal(1, scenario.Active.Tarpits.GetCards()
            .Count(card => card == scenario.Sinkhole));
        Assert.False(scenario.Game.HasPendingEffects());
    }

    [Fact]
    public void TarPitSinkholeDoesNothingIfTargetUntapsBeforeResolution()
    {
        SinkholeScenario scenario = ReadyScenario();
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Sinkhole,
            scenario.Target));
        Assert.True(scenario.Target.UntapCard());

        ResolveAfterPlay(scenario);

        Assert.Equal(CardZones.InPlay, scenario.Target.GetCurrentZoneName());
        Assert.Equal(CardZones.Tarpits, scenario.Sinkhole.GetCurrentZoneName());
    }

    [Fact]
    public void TarPitSinkholeResolvesIfTargetBecomesTappedBeforeResolution()
    {
        SinkholeScenario scenario = ReadyScenario();
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Sinkhole,
            scenario.Target));
        Assert.True(scenario.Target.UntapCard());
        Assert.True(scenario.Target.TapCard());

        ResolveAfterPlay(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Target.GetCurrentZoneName());
    }

    [Fact]
    public void TarPitSinkholeDoesNothingIfTargetLeavesPlayBeforeResolution()
    {
        SinkholeScenario scenario = ReadyScenario();
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Sinkhole,
            scenario.Target));
        Assert.True(scenario.Game.Board.SendCardToTarpits(scenario.Target));

        ResolveAfterPlay(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Target.GetCurrentZoneName());
        Assert.Equal(CardZones.Tarpits, scenario.Sinkhole.GetCurrentZoneName());
    }

    [Fact]
    public void TarPitSinkholeDoesNothingIfTargetBecomesDeadBeforeResolution()
    {
        SinkholeScenario scenario = ReadyScenario();
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Sinkhole,
            scenario.Target));
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-5, false));

        ResolveAfterPlay(scenario);

        Assert.Equal(CardZones.InPlay, scenario.Target.GetCurrentZoneName());
        Assert.Equal(CardZones.Tarpits, scenario.Sinkhole.GetCurrentZoneName());
    }

    [Fact]
    public void TarPitSinkholeDoesNothingIfEnemyTargetGainsCamoBeforeResolution()
    {
        SinkholeScenario scenario = ReadyScenario(targetOpponent: true);
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Sinkhole,
            scenario.Target));
        Assert.True(scenario.Target.AddKeyword(Keywords.Camo.Name, 1));

        ResolveAfterPlay(scenario);

        Assert.Equal(CardZones.InPlay, scenario.Target.GetCurrentZoneName());
        Assert.Equal(CardZones.Tarpits, scenario.Sinkhole.GetCurrentZoneName());
    }

    [Fact]
    public void TarPitSinkholeStillMovesItselfToTarpitsWhenTargetBecomesIllegal()
    {
        SinkholeScenario scenario = ReadyScenario(targetOpponent: true);
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Sinkhole,
            scenario.Target));
        Assert.True(scenario.Target.AddKeyword(Keywords.Camo.Name, 1));

        ResolveAfterPlay(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Sinkhole.GetCurrentZoneName());
        Assert.False(scenario.Game.HasPendingEffects());
    }

    [Fact]
    public void TarPitSinkholeRemovesTargetFromBoard()
    {
        SinkholeScenario scenario = ReadyScenario();

        PlayAndResolve(scenario);

        Assert.DoesNotContain(scenario.Target, scenario.Game.Board.GetCardsInPlay());
    }

    [Fact]
    public void TarPitSinkholeRemovesTargetControllerMapping()
    {
        SinkholeScenario scenario = ReadyScenario();
        Assert.Same(scenario.TargetController,
            scenario.Game.Board.GetController(scenario.Target));

        PlayAndResolve(scenario);

        Assert.Null(scenario.Game.Board.GetController(scenario.Target));
    }

    [Fact]
    public void TarPitSinkholeDestroysTargetAdaptations()
    {
        SinkholeScenario scenario = ReadyScenario();
        CardInstance adaptation = AttachAdaptation(scenario, 90120);

        PlayAndResolve(scenario);

        Assert.DoesNotContain(adaptation, scenario.Target.GetAttachedCards());
        Assert.Equal(CardZones.Tarpits, adaptation.GetCurrentZoneName());
        Assert.Contains(adaptation, scenario.TargetController.Tarpits.GetCards());
    }

    [Fact]
    public void TarPitSinkholeClearsDestroyedAdaptationMappings()
    {
        SinkholeScenario scenario = ReadyScenario();
        CardInstance adaptation = AttachAdaptation(scenario, 90121);

        PlayAndResolve(scenario);

        Assert.Null(scenario.Game.Board.GetController(adaptation));
    }

    [Fact]
    public void TarPitSinkholePreservesDecomposeBehavior()
    {
        SinkholeScenario scenario = ReadyScenario(
            activeBiomass: 5,
            targetKeywords: new[] { Keywords.Decompose });

        PlayAndResolve(scenario);

        Assert.Equal(4, scenario.Active.GetCurrentBiomass());
        Assert.Contains(scenario.Target, scenario.Active.Tarpits.GetCards());
    }

    [Fact]
    public void TarPitSinkholeClearsTappedStateWhenTargetLeavesPlay()
    {
        SinkholeScenario scenario = ReadyScenario();

        PlayAndResolve(scenario);

        Assert.False(scenario.Target.IsTapped());
    }

    [Fact]
    public void TarPitSinkholeRejectsPlayWithoutPriority()
    {
        SinkholeScenario scenario = ReadyScenario();

        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Opponent,
            scenario.Sinkhole,
            scenario.Target));
        Assert.True(scenario.Active.Hand.Contains(scenario.Sinkhole));
        Assert.Same(scenario.Active, scenario.Game.GetPriorityPlayer());
    }

    [Fact]
    public void TarPitSinkholeRejectsWhenResponseWindowIsClosed()
    {
        SinkholeScenario scenario = ReadyScenario(openResponse: false);

        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Sinkhole,
            scenario.Target));
        Assert.True(scenario.Active.Hand.Contains(scenario.Sinkhole));
        Assert.False(scenario.Game.IsResponseWindowOpen());
    }

    [Fact]
    public void TarPitSinkholeRejectsDuringInactiveGame()
    {
        PlayerState first = new PlayerState(new Deck());
        PlayerState second = new PlayerState(new Deck());
        GameInstance game = new GameInstance(
            first,
            second,
            new CardInstanceIDGenerator());
        CardInstance sinkhole = CreateSinkholeCard(90122);
        CardInstance target = CreateDinosaur(90123, 0);

        Assert.True(sinkhole.SendToHand() && first.Hand.Push(sinkhole));
        Assert.True(first.AddBiomass(2));
        Assert.True(game.Board.AddCardToBoard(second, target, BiomeType.Tundra));

        Assert.False(game.PlayMappedInstant(first, sinkhole, target));
        Assert.True(first.Hand.Contains(sinkhole));
        Assert.Equal(2, first.GetCurrentBiomass());
        Assert.False(game.IsResponseWindowOpen());
    }

    [Fact]
    public async Task ConcurrentTarPitSinkholePlayAcceptsAtMostOneAttempt()
    {
        SinkholeScenario scenario = ReadyScenario(activeBiomass: 10);

        Task<bool>[] attempts = Enumerable.Range(0, 32)
            .Select(_ => Task.Run(() => scenario.Game.PlayMappedInstant(
                scenario.Active,
                scenario.Sinkhole,
                scenario.Target)))
            .ToArray();
        bool[] results = await Task.WhenAll(attempts);

        Assert.True(results.Count(result => result) <= 1);
        Assert.Equal(CardZones.Stack, scenario.Sinkhole.GetCurrentZoneName());
        Assert.Equal(8, scenario.Active.GetCurrentBiomass());
        Assert.DoesNotContain(scenario.Sinkhole, scenario.Active.Hand.GetCards());
    }

    [Fact]
    public async Task ConcurrentTarPitSinkholeResolutionOccursAtMostOnce()
    {
        SinkholeScenario scenario = ReadyScenario();
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Sinkhole,
            scenario.Target));
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));

        bool[] passes = await Task.WhenAll(
            Task.Run(() => scenario.Game.PassPriority(scenario.Active)),
            Task.Run(() => scenario.Game.PassPriority(scenario.Active)));

        Assert.True(passes.Count(result => result) <= 1);
        Assert.Equal(CardZones.Tarpits, scenario.Target.GetCurrentZoneName());
        Assert.Equal(CardZones.Tarpits, scenario.Sinkhole.GetCurrentZoneName());
        Assert.False(scenario.Game.HasPendingEffects());
    }

    private static void AssertRejected(
        SinkholeScenario scenario,
        CardInstance attemptedTarget)
    {
        int biomassBefore = scenario.Active.GetCurrentBiomass();

        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Sinkhole,
            attemptedTarget));
        Assert.True(scenario.Active.Hand.Contains(scenario.Sinkhole));
        Assert.Equal(CardZones.Hand, scenario.Sinkhole.GetCurrentZoneName());
        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
        Assert.True(scenario.Game.IsResponseWindowOpen());
        Assert.Equal(CardZones.InPlay, scenario.Target.GetCurrentZoneName());
    }

    private static void PlayAndResolve(SinkholeScenario scenario)
    {
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Sinkhole,
            scenario.Target));
        ResolveAfterPlay(scenario);
    }

    private static void ResolveAfterPlay(SinkholeScenario scenario)
    {
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Active));
    }

    private static SinkholeScenario ReadyScenario(
        bool targetOpponent = false,
        bool targetTapped = true,
        int targetCost = 0,
        int activeBiomass = 2,
        bool openResponse = true,
        KeywordType[]? targetKeywords = null)
    {
        GameInstance game = CreateStartedGame(
            out PlayerState active,
            out PlayerState opponent);
        AdvanceToMain(game);

        PlayerState targetController = targetOpponent ? opponent : active;
        CardInstance target = CreateDinosaur(
            90001,
            targetCost,
            targetKeywords: targetKeywords);
        Assert.True(game.Board.AddCardToBoard(
            targetController,
            target,
            BiomeType.Tundra));
        if (!targetTapped)
        {
            Assert.True(target.UntapCard());
        }

        CardInstance sinkhole = CreateSinkholeCard(90002);
        Assert.True(sinkhole.SendToHand());
        Assert.True(active.Hand.Push(sinkhole));
        if (activeBiomass > 0)
        {
            Assert.True(active.AddBiomass(activeBiomass));
        }
        if (openResponse)
        {
            Assert.True(game.OpenResponseWindow(active));
        }

        return new SinkholeScenario(
            game,
            active,
            opponent,
            targetController,
            target,
            sinkhole);
    }

    private static GameInstance CreateStartedGame(
        out PlayerState active,
        out PlayerState opponent)
    {
        PlayerState first = new PlayerState(CreateDeck(87000));
        PlayerState second = new PlayerState(CreateDeck(88000));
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

    private static CardInstance AttachAdaptation(
        SinkholeScenario scenario,
        long instanceID)
    {
        CardInstance adaptation = new CardInstance(
            new EffectCardData(
                "Sinkhole Adaptation",
                TestCardIDs.FromInt((int)instanceID),
                0,
                -1,
                CardType.Adaptation),
            instanceID);

        Assert.True(adaptation.SendToHand());
        Assert.True(scenario.TargetController.Hand.Push(adaptation));
        Assert.True(scenario.Game.Board.AttachAdaptation(
            scenario.TargetController,
            scenario.Target,
            adaptation));
        return adaptation;
    }

    private static Deck CreateDeck(int firstInstanceID)
    {
        Deck deck = new Deck();
        for (int index = 0; index < 60; index++)
        {
            Assert.True(deck.Push(CreateDinosaur(
                firstInstanceID + index,
                biomassCost: 0)));
        }
        return deck;
    }

    private static CardInstance CreateSinkholeCard(long instanceID)
    {
        return CreateInstantWithKeys(instanceID, "tar-pit-sinkhole-effect");
    }

    private static CardInstance CreateInstantWithKeys(
        long instanceID,
        params string[] abilityKeys)
    {
        EffectCardData data = new EffectCardData(
            "Tar Pit Sinkhole",
            TestCardIDs.FromInt((int)instanceID),
            2,
            -1,
            CardType.Instant)
        {
            AbilityKeys = abilityKeys.ToList().AsReadOnly()
        };
        return new CardInstance(data, instanceID);
    }

    private static CardInstance CreateDinosaur(
        long instanceID,
        int biomassCost,
        KeywordType[]? targetKeywords = null,
        IReadOnlyList<string>? abilityKeys = null)
    {
        DinoCardData data = new DinoCardData(
            "Sinkhole Target",
            TestCardIDs.FromInt((int)instanceID),
            biomassCost,
            5,
            3,
            2,
            2,
            -1,
            "sinkhole-target",
            (int)TribeType.Tyrannosaurs,
            new List<string>(),
            targetKeywords?.ToList() ?? new List<KeywordType>())
        {
            AbilityKeys = abilityKeys is null
                ? Array.Empty<string>()
                : abilityKeys.ToList().AsReadOnly()
        };
        return new CardInstance(data, instanceID);
    }

    private sealed record SinkholeScenario(
        GameInstance Game,
        PlayerState Active,
        PlayerState Opponent,
        PlayerState TargetController,
        CardInstance Target,
        CardInstance Sinkhole);
}
