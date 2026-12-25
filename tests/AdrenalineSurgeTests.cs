using Xunit;

public sealed class AdrenalineSurgeTests
{
    [Fact]
    public void AdrenalineSurgeMappingCreatesEffect()
    {
        CardAbilityEffectFactory factory = BuiltInInstantEffectRegistry.Create();
        PlayerState controller = new PlayerState(new Deck());
        CardInstance card = CreateAdrenaline(107000);
        CardInstance target = CreateDinosaur(107001);

        Assert.True(factory.TryCreate(
            card,
            controller,
            target,
            out InstantEffect? effect));
        Assert.IsType<AdrenalineSurgeInstantEffect>(effect);
        Assert.Same(card, effect!.InstantCard);
        Assert.Same(controller, effect.Controller);
    }

    [Fact]
    public void AdrenalineSurgeUntapsTappedTarget()
    {
        AdrenalineScenario scenario = ReadyScenario();
        Assert.True(scenario.Target.IsTapped());

        PlayAndResolve(scenario);

        Assert.False(scenario.Target.IsTapped());
    }

    [Fact]
    public void AdrenalineSurgeWorksOnUntappedTarget()
    {
        AdrenalineScenario scenario = ReadyScenario();
        Assert.True(scenario.Target.UntapCard());

        PlayAndResolve(scenario);

        Assert.False(scenario.Target.IsTapped());
        Assert.True(scenario.Target.HasKeyword(Keywords.Haste.Name));
        Assert.True(scenario.Target.HasKeyword(Keywords.Frenzied.Name));
    }

    [Fact]
    public void AdrenalineSurgeGrantsHasteAndFrenzied()
    {
        AdrenalineScenario scenario = ReadyScenario();

        PlayAndResolve(scenario);

        Assert.True(scenario.Target.HasKeyword(Keywords.Haste.Name));
        Assert.True(scenario.Target.HasKeyword(Keywords.Frenzied.Name));
        Assert.Equal(1, scenario.Target.GetKeywordLevel(Keywords.Haste.Name));
        Assert.Equal(1, scenario.Target.GetKeywordLevel(Keywords.Frenzied.Name));
    }

    [Fact]
    public void AdrenalineSurgeGrantsExpireAtCleanup()
    {
        AdrenalineScenario scenario = ReadyScenario();
        PlayAndResolve(scenario);

        Assert.True(scenario.Game.AdvancePhase());
        Assert.True(scenario.Game.DeclareAttackers(
            scenario.Active,
            new List<CardInstance> { scenario.Target }));
        Assert.True(scenario.Game.FinishBlockerDeclaration());
        Assert.True(scenario.Game.ResolveCombat());
        Assert.True(scenario.Game.AdvancePhase());
        Assert.True(scenario.Game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Cleanup, scenario.Game.GetCurrentPhase);
        Assert.True(scenario.Target.HasKeyword(Keywords.Haste.Name));
        Assert.True(scenario.Target.HasKeyword(Keywords.Frenzied.Name));

        Assert.True(scenario.Game.AdvancePhase());
        Assert.False(scenario.Target.HasKeyword(Keywords.Haste.Name));
        Assert.False(scenario.Target.HasKeyword(Keywords.Frenzied.Name));
    }

    [Fact]
    public void AdrenalineSurgePreservesPrintedHasteOrFrenzied()
    {
        AdrenalineScenario scenario = ReadyScenario(
            targetKeywords: new[] { Keywords.Haste, Keywords.Frenzied });

        PlayAndResolve(scenario);
        Assert.Equal(2, scenario.Target.GetPrintedKeywords().Count);

        Assert.True(scenario.Target.ExpireTemporaryKeywordModifiers(
            scenario.Game.GetTurnCount));

        Assert.True(scenario.Target.HasKeyword(Keywords.Haste.Name));
        Assert.True(scenario.Target.HasKeyword(Keywords.Frenzied.Name));
        Assert.Equal(2, scenario.Target.GetCurrentKeywords().Count);
    }

    [Fact]
    public void AdrenalineSurgeCanTargetEitherPlayersDinosaur()
    {
        AdrenalineScenario friendly = ReadyScenario();
        PlayAndResolve(friendly);
        Assert.True(friendly.Target.HasKeyword(Keywords.Haste.Name));

        AdrenalineScenario opposing = ReadyScenario(targetOpponent: true);
        PlayAndResolve(opposing);
        Assert.True(opposing.Target.HasKeyword(Keywords.Haste.Name));
    }

    [Fact]
    public void AdrenalineSurgeRejectsIllegalTargetBeforePayment()
    {
        AdrenalineScenario missingTarget = ReadyScenario();
        AssertRejected(missingTarget, null);

        AdrenalineScenario nonDinosaur = ReadyScenario();
        AssertRejected(nonDinosaur, CreateInstant(107010));

        AdrenalineScenario dead = ReadyScenario();
        Assert.True(dead.Target.ModifyCurrentHealthWithoutDeathResolution(-5, false));
        AssertRejected(dead, dead.Target);

        AdrenalineScenario offBoard = ReadyScenario();
        AssertRejected(offBoard, CreateDinosaur(107011));

        AdrenalineScenario camo = ReadyScenario(
            targetOpponent: true,
            targetKeywords: new[] { Keywords.Camo });
        AssertRejected(camo, camo.Target);
    }

    [Fact]
    public void AdrenalineSurgeTargetBecomesIllegalBeforeResolution()
    {
        AdrenalineScenario scenario = ReadyScenario(targetOpponent: true);

        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        Assert.True(scenario.Target.AddKeyword(Keywords.Camo.Name, 1));

        ResolveAfterPlay(scenario);

        Assert.False(scenario.Target.HasKeyword(Keywords.Haste.Name));
        Assert.False(scenario.Target.HasKeyword(Keywords.Frenzied.Name));
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }

    [Fact]
    public void TemporaryHasteEnablesInstantSpeedAbility()
    {
        AdrenalineScenario scenario = ReadyScenario(
            targetKeywords: new[] { Keywords.Runner });
        PlayAndResolve(scenario);

        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.UseRunner(
            scenario.Active,
            scenario.Target,
            BiomeType.Wetlands));
        Assert.Equal(BiomeType.Wetlands, scenario.Target.GetCurrentBiome());
    }

    [Fact]
    public void TemporaryFrenziedAffectsAttackerDeclaration()
    {
        AdrenalineScenario scenario = ReadyScenario();
        PlayAndResolve(scenario);

        Assert.True(scenario.Game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Combat, scenario.Game.GetCurrentPhase);
        Assert.True(scenario.Game.DeclareAttackers(
            scenario.Active,
            new List<CardInstance> { scenario.Target }));
        Assert.Contains(scenario.Target, scenario.Game.CombatState.Attackers);
    }

    private static void AssertRejected(
        AdrenalineScenario scenario,
        CardInstance? target)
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
        Assert.False(scenario.Target.HasKeyword(Keywords.Haste.Name));
        Assert.False(scenario.Target.HasKeyword(Keywords.Frenzied.Name));
    }

    private static void PlayAndResolve(AdrenalineScenario scenario)
    {
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        ResolveAfterPlay(scenario);
    }

    private static void ResolveAfterPlay(AdrenalineScenario scenario)
    {
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Active));
    }

    private static AdrenalineScenario ReadyScenario(
        bool targetOpponent = false,
        KeywordType[]? targetKeywords = null)
    {
        GameInstance game = CreateStartedGame(
            out PlayerState active,
            out PlayerState opponent);
        AdvanceToMain(game);
        PlayerState targetController = targetOpponent ? opponent : active;
        CardInstance target = CreateDinosaur(
            107020,
            targetKeywords);
        Assert.True(game.Board.AddCardToBoard(
            targetController,
            target,
            BiomeType.Tundra));

        CardInstance instant = CreateAdrenaline(107021);
        Assert.True(instant.SendToHand());
        Assert.True(active.Hand.Push(instant));
        Assert.True(active.AddBiomass(2));
        Assert.True(game.OpenResponseWindow(active));

        return new AdrenalineScenario(
            game,
            active,
            opponent,
            target,
            instant);
    }

    private static GameInstance CreateStartedGame(
        out PlayerState active,
        out PlayerState opponent)
    {
        PlayerState first = new PlayerState(CreateDeck(108000));
        PlayerState second = new PlayerState(CreateDeck(109000));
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

    private static CardInstance CreateAdrenaline(long instanceID)
    {
        return new CardInstance(
            new EffectCardData(
                "Adrenaline Surge",
                TestCardIDs.FromInt((int)instanceID),
                2,
                -1,
                CardType.Instant)
            {
                AbilityKeys = new List<string>
                {
                    "adrenaline-surge-effect"
                }
            },
            instanceID);
    }

    private static CardInstance CreateInstant(long instanceID)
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

    private static CardInstance CreateDinosaur(
        long instanceID,
        KeywordType[]? keywords = null)
    {
        DinoCardData data = new DinoCardData(
            "Adrenaline Target",
            TestCardIDs.FromInt((int)instanceID),
            1,
            5,
            3,
            2,
            2,
            -1,
            "adrenaline-target",
            (int)TribeType.Tyrannosaurs,
            new List<string>(),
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

    private sealed record AdrenalineScenario(
        GameInstance Game,
        PlayerState Active,
        PlayerState Opponent,
        CardInstance Target,
        CardInstance Instant);
}
