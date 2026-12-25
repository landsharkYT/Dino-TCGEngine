using Xunit;

public sealed class MappedStarvationTests
{
    [Fact]
    public void MappedStarvationSendsEligibleDinosaurToTarpits()
    {
        PlayerState firstPlayer =
            new PlayerState(CreateDeck(83000));

        PlayerState secondPlayer =
            new PlayerState(CreateDeck(84000));

        GameInstance game = new GameInstance(
            firstPlayer,
            secondPlayer,
            new CardInstanceIDGenerator());

        Assert.True(GameTestSetup.StartAndKeepOpeningHands(game, firstPlayer, secondPlayer));

        PlayerState activePlayer =
            game.GetActivePlayer()!;

        PlayerState opponent =
            activePlayer == firstPlayer
                ? secondPlayer
                : firstPlayer;

        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());

        CardInstance target =
            CreateDinosaur(83001, biomassCost: 5);

        Assert.True(game.Board.AddCardToBoard(
            activePlayer,
            target,
            BiomeType.Tundra));

        CardInstance starvation =
            CreateStarvationCard(83002);

        Assert.True(starvation.SendToHand());
        Assert.True(activePlayer.Hand.Push(starvation));
        Assert.True(activePlayer.AddBiomass(2));
        Assert.True(game.OpenResponseWindow(activePlayer));

        Assert.True(game.PlayMappedInstant(
            activePlayer,
            starvation,
            target));

        Assert.Equal(
            CardZones.Stack,
            starvation.GetCurrentZoneName());

        Assert.True(game.PassPriority(opponent));
        Assert.True(game.PassPriority(activePlayer));

        Assert.Equal(
            CardZones.Tarpits,
            target.GetCurrentZoneName());

        Assert.Equal(
            CardZones.Tarpits,
            starvation.GetCurrentZoneName());

        Assert.False(game.HasPendingEffects());
        Assert.False(game.IsResponseWindowOpen());
    }

    [Fact]
    public void StarvationKeyCreatesStarvationEffect()
    {
        CardAbilityEffectFactory factory =
            BuiltInInstantEffectRegistry.Create();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance card = CreateStarvationCard(83100);
        CardInstance target = CreateDinosaur(83101, 5);

        Assert.True(factory.TryCreate(
            card,
            controller,
            target,
            out InstantEffect? effect));
        Assert.IsType<StarvationInstantEffect>(effect);
        Assert.Same(card, effect!.InstantCard);
        Assert.Same(controller, effect.Controller);
    }

    [Fact]
    public void UnknownStarvationKeyDoesNotCreateEffect()
    {
        CardAbilityEffectFactory factory =
            BuiltInInstantEffectRegistry.Create();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance card = CreateInstantWithKeys(83102, "unknown-starvation");

        Assert.False(factory.TryCreate(
            card,
            controller,
            CreateDinosaur(83103, 5),
            out InstantEffect? effect));
        Assert.Null(effect);
    }

    [Fact]
    public void StarvationRequiresATarget()
    {
        CardAbilityEffectFactory factory =
            BuiltInInstantEffectRegistry.Create();
        PlayerState controller = new PlayerState(new Deck());

        Assert.False(factory.TryCreate(
            CreateStarvationCard(83104),
            controller,
            null,
            out InstantEffect? effect));
        Assert.Null(effect);
    }

    [Fact]
    public void FactoryRejectsNonInstantStarvationCard()
    {
        CardAbilityEffectFactory factory =
            BuiltInInstantEffectRegistry.Create();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance dinosaur = CreateDinosaur(
            83105,
            5,
            abilityKeys: new[] { "starvation-effect" });

        Assert.False(factory.TryCreate(
            dinosaur,
            controller,
            CreateDinosaur(83106, 5),
            out InstantEffect? effect));
        Assert.Null(effect);
    }

    [Fact]
    public void StarvationRejectsTargetWhoseCostEqualsBiomassRowSize()
    {
        StarvationScenario scenario = ReadyScenario(
            targetCost: 3,
            activeRowCards: 3);

        AssertRejected(scenario, scenario.Target);
    }

    [Fact]
    public void StarvationRejectsTargetWhoseCostIsBelowBiomassRowSize()
    {
        StarvationScenario scenario = ReadyScenario(
            targetCost: 2,
            activeRowCards: 3);

        AssertRejected(scenario, scenario.Target);
    }

    [Fact]
    public void StarvationAcceptsTargetWhoseCostIsOneAboveBiomassRowSize()
    {
        StarvationScenario scenario = ReadyScenario(
            targetCost: 4,
            activeRowCards: 3);

        PlayAndResolve(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Target.GetCurrentZoneName());
    }

    [Fact]
    public void StarvationRejectsOffBoardTarget()
    {
        StarvationScenario scenario = ReadyScenario();
        CardInstance target = CreateDinosaur(83107, 5);

        AssertRejected(scenario, target);
    }

    [Fact]
    public void StarvationRejectsNonDinosaurTarget()
    {
        StarvationScenario scenario = ReadyScenario();
        CardInstance target = CreateInstantWithKeys(83108, "starvation-effect");

        AssertRejected(scenario, target);
    }

    [Fact]
    public void StarvationRejectsDeadTarget()
    {
        StarvationScenario scenario = ReadyScenario();
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-5, false));

        AssertRejected(scenario, scenario.Target);
    }

    [Fact]
    public void StarvationRejectsEnemyCamoTarget()
    {
        StarvationScenario scenario = ReadyScenario(targetOpponent: true);
        Assert.True(scenario.Target.AddKeyword(Keywords.Camo.Name, 1));

        AssertRejected(scenario, scenario.Target);
    }

    [Fact]
    public void StarvationAllowsFriendlyTarget()
    {
        StarvationScenario scenario = ReadyScenario();

        PlayAndResolve(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Target.GetCurrentZoneName());
    }

    [Fact]
    public void StarvationAllowsEnemyTargetWithoutCamo()
    {
        StarvationScenario scenario = ReadyScenario(targetOpponent: true);

        PlayAndResolve(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Target.GetCurrentZoneName());
    }

    [Fact]
    public void StarvationUsesTargetControllerBiomassRow()
    {
        StarvationScenario scenario = ReadyScenario(
            targetOpponent: true,
            targetCost: 5,
            activeRowCards: 5,
            opponentRowCards: 4);

        PlayAndResolve(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Target.GetCurrentZoneName());
    }

    [Fact]
    public void StarvationUsesBiomassRowCardCountNotNumericBiomassPool()
    {
        StarvationScenario scenario = ReadyScenario(
            targetCost: 2,
            activeRowCards: 2,
            activeBiomass: 100);

        AssertRejected(scenario, scenario.Target);
    }

    [Fact]
    public void StarvationRejectsInsufficientBiomass()
    {
        StarvationScenario scenario = ReadyScenario(activeBiomass: 1);

        AssertRejected(scenario, scenario.Target);
    }

    [Fact]
    public void StarvationDoesNotSpendBiomassWhenTargetIsIllegal()
    {
        StarvationScenario scenario = ReadyScenario(
            targetCost: 3,
            activeRowCards: 3);

        int biomassBefore = scenario.Active.GetCurrentBiomass();
        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Starvation,
            scenario.Target));
        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
    }

    [Fact]
    public void StarvationDoesNotMoveCardWhenTargetIsIllegal()
    {
        StarvationScenario scenario = ReadyScenario(
            targetCost: 3,
            activeRowCards: 3);

        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Starvation,
            scenario.Target));
        Assert.Equal(CardZones.Hand, scenario.Starvation.GetCurrentZoneName());
        Assert.True(scenario.Active.Hand.Contains(scenario.Starvation));
    }

    [Fact]
    public void StarvationSpendsExactlyItsPrintedCost()
    {
        StarvationScenario scenario = ReadyScenario(activeBiomass: 5);

        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Starvation,
            scenario.Target));
        Assert.Equal(3, scenario.Active.GetCurrentBiomass());

        ResolveAfterPlay(scenario);
        Assert.Equal(3, scenario.Active.GetCurrentBiomass());
    }

    [Fact]
    public void StarvationDoesNotRefundItsCostAfterResolution()
    {
        StarvationScenario scenario = ReadyScenario(activeBiomass: 5);

        PlayAndResolve(scenario);

        Assert.Equal(3, scenario.Active.GetCurrentBiomass());
    }

    [Fact]
    public void StarvationMovesToStackBeforeResolution()
    {
        StarvationScenario scenario = ReadyScenario();

        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Starvation,
            scenario.Target));
        Assert.Equal(CardZones.Stack, scenario.Starvation.GetCurrentZoneName());
        Assert.Equal(CardZones.InPlay, scenario.Target.GetCurrentZoneName());
        Assert.True(scenario.Game.HasPendingEffects());
    }

    [Fact]
    public void StarvationMovesTargetToTarpitsOnResolution()
    {
        StarvationScenario scenario = ReadyScenario();

        PlayAndResolve(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Target.GetCurrentZoneName());
        Assert.Equal(CardZones.Tarpits, scenario.Starvation.GetCurrentZoneName());
    }

    [Fact]
    public void StarvationDoesNothingIfTargetBecomesIneligibleBeforeResolution()
    {
        StarvationScenario scenario = ReadyScenario(targetCost: 5);
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Starvation,
            scenario.Target));
        AddBiomassRowCards(scenario.TargetController, 5, 83120);

        ResolveAfterPlay(scenario);

        Assert.Equal(CardZones.InPlay, scenario.Target.GetCurrentZoneName());
        Assert.Equal(CardZones.Tarpits, scenario.Starvation.GetCurrentZoneName());
    }

    [Fact]
    public void StarvationDoesNothingIfTargetLeavesPlayBeforeResolution()
    {
        StarvationScenario scenario = ReadyScenario();
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Starvation,
            scenario.Target));
        Assert.True(scenario.Game.Board.SendCardToTarpits(scenario.Target));

        ResolveAfterPlay(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Target.GetCurrentZoneName());
        Assert.Equal(CardZones.Tarpits, scenario.Starvation.GetCurrentZoneName());
    }

    [Fact]
    public void StarvationDoesNothingIfTargetGainsCamoBeforeResolution()
    {
        StarvationScenario scenario = ReadyScenario(targetOpponent: true);
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Starvation,
            scenario.Target));
        Assert.True(scenario.Target.AddKeyword(Keywords.Camo.Name, 1));

        ResolveAfterPlay(scenario);

        Assert.Equal(CardZones.InPlay, scenario.Target.GetCurrentZoneName());
        Assert.Equal(CardZones.Tarpits, scenario.Starvation.GetCurrentZoneName());
    }

    [Fact]
    public void StarvationStillMovesItselfToTarpitsWhenTargetBecomesIllegal()
    {
        StarvationScenario scenario = ReadyScenario(targetOpponent: true);
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Starvation,
            scenario.Target));
        Assert.True(scenario.Target.AddKeyword(Keywords.Camo.Name, 1));

        ResolveAfterPlay(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Starvation.GetCurrentZoneName());
        Assert.False(scenario.Game.HasPendingEffects());
    }

    [Fact]
    public void StarvationResolvesOnlyOnce()
    {
        StarvationScenario scenario = ReadyScenario();

        PlayAndResolve(scenario);

        Assert.False(scenario.Game.PassPriority(scenario.Active));
        Assert.Equal(1, scenario.Active.Tarpits.GetCards()
            .Count(card => card == scenario.Starvation));
        Assert.False(scenario.Game.HasPendingEffects());
    }

    [Fact]
    public void StarvationRemovesTargetFromBoard()
    {
        StarvationScenario scenario = ReadyScenario();

        PlayAndResolve(scenario);

        Assert.DoesNotContain(scenario.Target, scenario.Game.Board.GetCardsInPlay());
    }

    [Fact]
    public void StarvationRemovesTargetControllerMapping()
    {
        StarvationScenario scenario = ReadyScenario();
        Assert.Same(scenario.TargetController,
            scenario.Game.Board.GetController(scenario.Target));

        PlayAndResolve(scenario);

        Assert.Null(scenario.Game.Board.GetController(scenario.Target));
    }

    [Fact]
    public void StarvationDestroysTargetAdaptations()
    {
        StarvationScenario scenario = ReadyScenario();
        CardInstance adaptation = AttachAdaptation(scenario, 83130);

        PlayAndResolve(scenario);

        Assert.DoesNotContain(adaptation, scenario.Target.GetAttachedCards());
        Assert.Equal(CardZones.Tarpits, adaptation.GetCurrentZoneName());
        Assert.Contains(adaptation, scenario.TargetController.Tarpits.GetCards());
    }

    [Fact]
    public void StarvationClearsDestroyedAdaptationMappings()
    {
        StarvationScenario scenario = ReadyScenario();
        CardInstance adaptation = AttachAdaptation(scenario, 83131);

        PlayAndResolve(scenario);

        Assert.Null(scenario.Game.Board.GetController(adaptation));
    }

    [Fact]
    public void StarvationPreservesTargetDecomposeResolution()
    {
        StarvationScenario scenario = ReadyScenario(
            activeBiomass: 5,
            targetKeywords: new[] { Keywords.Decompose });

        PlayAndResolve(scenario);

        Assert.Equal(4, scenario.Active.GetCurrentBiomass());
        Assert.Contains(scenario.Target, scenario.Active.Tarpits.GetCards());
    }

    [Fact]
    public void StarvationClosesResponseWindowAfterResolution()
    {
        StarvationScenario scenario = ReadyScenario();

        PlayAndResolve(scenario);

        Assert.False(scenario.Game.IsResponseWindowOpen());
        Assert.Null(scenario.Game.GetPriorityPlayer());
    }

    [Fact]
    public void StarvationPassesPriorityToOpponent()
    {
        StarvationScenario scenario = ReadyScenario();

        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Starvation,
            scenario.Target));
        Assert.Same(scenario.Opponent, scenario.Game.GetPriorityPlayer());
    }

    [Fact]
    public void StarvationRequiresTwoPriorityPasses()
    {
        StarvationScenario scenario = ReadyScenario();

        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Starvation,
            scenario.Target));
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.Equal(CardZones.Stack, scenario.Starvation.GetCurrentZoneName());
        Assert.True(scenario.Game.PassPriority(scenario.Active));
        Assert.Equal(CardZones.Tarpits, scenario.Starvation.GetCurrentZoneName());
    }

    [Fact]
    public void StarvationRejectsPlayWithoutPriority()
    {
        StarvationScenario scenario = ReadyScenario();

        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Opponent,
            scenario.Starvation,
            scenario.Target));
        Assert.True(scenario.Active.Hand.Contains(scenario.Starvation));
        Assert.Same(scenario.Active, scenario.Game.GetPriorityPlayer());
    }

    [Fact]
    public async Task ConcurrentStarvationPlayAcceptsAtMostOneAttempt()
    {
        StarvationScenario scenario = ReadyScenario(activeBiomass: 10);

        Task<bool>[] attempts = Enumerable.Range(0, 32)
            .Select(_ => Task.Run(() => scenario.Game.PlayMappedInstant(
                scenario.Active,
                scenario.Starvation,
                scenario.Target)))
            .ToArray();
        bool[] results = await Task.WhenAll(attempts);

        Assert.True(results.Count(result => result) <= 1);
        Assert.Equal(CardZones.Stack, scenario.Starvation.GetCurrentZoneName());
        Assert.Equal(8, scenario.Active.GetCurrentBiomass());
        Assert.DoesNotContain(scenario.Starvation, scenario.Active.Hand.GetCards());
    }

    [Fact]
    public async Task ConcurrentStarvationResolutionOccursAtMostOnce()
    {
        StarvationScenario scenario = ReadyScenario();
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Starvation,
            scenario.Target));
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));

        bool[] passes = await Task.WhenAll(
            Task.Run(() => scenario.Game.PassPriority(scenario.Active)),
            Task.Run(() => scenario.Game.PassPriority(scenario.Active)));

        Assert.True(passes.Count(result => result) <= 1);
        Assert.Equal(CardZones.Tarpits, scenario.Target.GetCurrentZoneName());
        Assert.Equal(CardZones.Tarpits, scenario.Starvation.GetCurrentZoneName());
        Assert.False(scenario.Game.HasPendingEffects());
    }

    private static void AssertRejected(
        StarvationScenario scenario,
        CardInstance attemptedTarget)
    {
        int biomassBefore = scenario.Active.GetCurrentBiomass();

        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Starvation,
            attemptedTarget));
        Assert.True(scenario.Active.Hand.Contains(scenario.Starvation));
        Assert.Equal(CardZones.Hand, scenario.Starvation.GetCurrentZoneName());
        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
        Assert.True(scenario.Game.IsResponseWindowOpen());
        Assert.Equal(CardZones.InPlay, scenario.Target.GetCurrentZoneName());
    }

    private static void PlayAndResolve(StarvationScenario scenario)
    {
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Starvation,
            scenario.Target));
        ResolveAfterPlay(scenario);
    }

    private static void ResolveAfterPlay(StarvationScenario scenario)
    {
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Active));
    }

    private static StarvationScenario ReadyScenario(
        bool targetOpponent = false,
        int targetCost = 5,
        int activeBiomass = 2,
        int activeRowCards = 0,
        int opponentRowCards = 0,
        KeywordType[]? targetKeywords = null)
    {
        GameInstance game = CreateStartedGame(
            out PlayerState active,
            out PlayerState opponent);
        AdvanceToMain(game);

        PlayerState targetController = targetOpponent ? opponent : active;
        CardInstance target = CreateDinosaur(
            83001,
            targetCost,
            targetKeywords: targetKeywords);
        Assert.True(game.Board.AddCardToBoard(
            targetController,
            target,
            BiomeType.Tundra));

        AddBiomassRowCards(active, activeRowCards, 85000);
        AddBiomassRowCards(opponent, opponentRowCards, 86000);

        CardInstance starvation = CreateStarvationCard(83002);
        Assert.True(starvation.SendToHand());
        Assert.True(active.Hand.Push(starvation));
        if (activeBiomass > 0)
        {
            Assert.True(active.AddBiomass(activeBiomass));
        }
        Assert.True(game.OpenResponseWindow(active));

        return new StarvationScenario(
            game,
            active,
            opponent,
            targetController,
            target,
            starvation);
    }

    private static GameInstance CreateStartedGame(
        out PlayerState active,
        out PlayerState opponent)
    {
        PlayerState first = new PlayerState(CreateDeck(83000));
        PlayerState second = new PlayerState(CreateDeck(84000));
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

    private static void AddBiomassRowCards(
        PlayerState player,
        int count,
        int firstInstanceID)
    {
        for (int index = 0; index < count; index++)
        {
            CardInstance card = CreateDinosaur(
                firstInstanceID + index,
                biomassCost: 0);
            Assert.True(card.SendToHand());
            Assert.True(card.SendToBiomass());
            Assert.True(player.Biomass.Push(card));
        }
    }

    private static CardInstance AttachAdaptation(
        StarvationScenario scenario,
        long instanceID)
    {
        CardInstance adaptation = new CardInstance(
            new EffectCardData(
                "Starvation Adaptation",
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

    private static CardInstance CreateInstantWithKeys(
        long instanceID,
        params string[] abilityKeys)
    {
        EffectCardData data = new EffectCardData(
            "Starvation Test Instant",
            TestCardIDs.FromInt((int)instanceID),
            2,
            -1,
            CardType.Instant)
        {
            AbilityKeys = abilityKeys.ToList().AsReadOnly()
        };
        return new CardInstance(data, instanceID);
    }

    private static CardInstance CreateStarvationCard(
        long instanceID)
    {
        EffectCardData data = new EffectCardData(
            "Starvation",
            TestCardIDs.FromInt((int)instanceID),
            2,
            -1,
            CardType.Instant)
        {
            AbilityKeys = new List<string>
            {
                "starvation-effect"
            }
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
            "Starvation Target",
            TestCardIDs.FromInt((int)instanceID),
            biomassCost,
            5,
            3,
            2,
            2,
            -1,
            "starvation-target",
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

    private sealed record StarvationScenario(
        GameInstance Game,
        PlayerState Active,
        PlayerState Opponent,
        PlayerState TargetController,
        CardInstance Target,
        CardInstance Starvation);
}
