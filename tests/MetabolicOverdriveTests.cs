using Xunit;

public sealed class MetabolicOverdriveTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MetabolicOverdriveAcceptsLivingFriendlyOrOpposingDinosaur(
        bool targetIsOpponent)
    {
        Scenario scenario = ReadyScenario(targetControllerIsOpponent: targetIsOpponent);
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-2, false));

        PlayAndResolve(scenario);

        Assert.Equal(scenario.Target.GetMaxHealth(), scenario.Target.GetCurrentHealth());
        Assert.False(scenario.Target.CanAttackOnTurn(scenario.Game.GetTurnCount));
    }

    [Fact]
    public void MetabolicOverdriveRejectsNonDinosaurOffBoardAndDeadTargetsBeforePayment()
    {
        Scenario nonDinosaur = ReadyScenario();
        CardInstance instantTarget = CreateNonDinosaur(191001);
        AssertRejected(nonDinosaur, instantTarget);

        Scenario offBoard = ReadyScenario();
        CardInstance offBoardDinosaur = CreateDinosaur(191002);
        AssertRejected(offBoard, offBoardDinosaur);

        Scenario dead = ReadyScenario();
        Assert.True(dead.Target.ModifyCurrentHealthWithoutDeathResolution(
            -dead.Target.GetCurrentHealth(),
            false));
        AssertRejected(dead, dead.Target);
    }

    [Fact]
    public void MetabolicOverdriveRejectsOpposingCamoTargetBeforePayment()
    {
        Scenario scenario = ReadyScenario(targetControllerIsOpponent: true);
        Assert.True(scenario.Target.AddKeyword(Keywords.Camo.Name, 1));

        AssertRejected(scenario, scenario.Target);
    }

    [Fact]
    public void MetabolicOverdriveDoesNothingIfTargetBecomesIllegalBeforeResolution()
    {
        Scenario scenario = ReadyScenario(targetControllerIsOpponent: true);
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-2, false));
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        int turn = scenario.Game.GetTurnCount;
        Assert.True(scenario.Target.AddKeyword(Keywords.Camo.Name, 1));

        ResolvePlayed(scenario);

        Assert.Equal(3, scenario.Target.GetCurrentHealth());
        Assert.True(scenario.Target.CanAttackOnTurn(turn));
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }

    [Fact]
    public void MetabolicOverdriveDoesNothingIfTargetLeavesPlayBeforeResolution()
    {
        Scenario scenario = ReadyScenario();
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-2, false));
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        int turn = scenario.Game.GetTurnCount;
        Assert.True(scenario.Game.Board.SendCardToTarpits(scenario.Target));

        ResolvePlayed(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Target.GetCurrentZoneName());
        Assert.True(scenario.Target.CanAttackOnTurn(turn));
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }

    [Fact]
    public void MetabolicOverdriveDoesNotApplyHealingOrRestrictionBeforeResolution()
    {
        Scenario scenario = ReadyScenario();
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-2, false));
        int turn = scenario.Game.GetTurnCount;

        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));

        Assert.Equal(3, scenario.Target.GetCurrentHealth());
        Assert.True(scenario.Target.CanAttackOnTurn(turn));
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());
    }

    [Fact]
    public void MetabolicOverdriveHealsDamagedTargetToMaximum()
    {
        Scenario scenario = ReadyScenario();
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-3, false));

        PlayAndResolve(scenario);

        Assert.Equal(scenario.Target.GetMaxHealth(), scenario.Target.GetCurrentHealth());
    }

    [Fact]
    public void MetabolicOverdriveKeepsHealthyTargetAtMaximumAndRestrictsAttack()
    {
        Scenario scenario = ReadyScenario();
        Assert.Equal(scenario.Target.GetMaxHealth(), scenario.Target.GetCurrentHealth());
        Assert.True(scenario.Target.ModifyCurrentHealth(10, false));

        PlayAndResolve(scenario);

        Assert.Equal(scenario.Target.GetMaxHealth(), scenario.Target.GetCurrentHealth());
        Assert.False(scenario.Target.CanAttackOnTurn(scenario.Game.GetTurnCount));
    }

    [Fact]
    public void MetabolicOverdriveBlocksAttackThisTurnButAllowsItLater()
    {
        Scenario scenario = ReadyScenario();
        int turn = scenario.Game.GetTurnCount;

        PlayAndResolve(scenario);

        Assert.False(scenario.Target.CanAttackOnTurn(turn));
        Assert.True(scenario.Target.CanAttackOnTurn(turn + 1));
    }

    [Fact]
    public void MetabolicOverdriveDoesNotShortenLongerAttackRestriction()
    {
        Scenario scenario = ReadyScenario();
        int turn = scenario.Game.GetTurnCount;
        Assert.True(scenario.Target.ExtendCannotAttackUntilTurn(turn + 3));

        PlayAndResolve(scenario);

        Assert.False(scenario.Target.CanAttackOnTurn(turn + 3));
        Assert.True(scenario.Target.CanAttackOnTurn(turn + 4));
    }

    [Fact]
    public void MetabolicOverdriveDoesNotBlockOtherActivatedAbilities()
    {
        Scenario scenario = ReadyScenario(targetKeywords: new[] { Keywords.Runner });
        Assert.False(scenario.Target.IsTapped());

        PlayAndResolve(scenario);

        Assert.True(scenario.Game.UseRunner(
            scenario.Active,
            scenario.Target,
            BiomeType.Wetlands));
        Assert.Equal(BiomeType.Wetlands, scenario.Target.GetCurrentBiome());
        Assert.False(scenario.Target.CanAttackOnTurn(scenario.Game.GetTurnCount));
    }

    [Fact]
    public void LeavingAndReplayingTargetClearsMetabolicOverdriveRestriction()
    {
        Scenario scenario = ReadyScenario(targetKeywords: new[] { Keywords.Haste });
        int turn = scenario.Game.GetTurnCount;
        PlayAndResolve(scenario);
        Assert.False(scenario.Target.CanAttackOnTurn(turn));

        Assert.True(scenario.Game.Board.SendCardToTarpits(scenario.Target));
        Assert.True(scenario.Active.Tarpits.Remove(scenario.Target));
        Assert.True(scenario.Target.SendToHand());
        Assert.True(scenario.Active.Hand.Push(scenario.Target));
        Assert.True(scenario.Active.AddBiomass(1));
        Assert.True(scenario.Game.PlayCard(
            scenario.Active,
            scenario.Target,
            BiomeType.Tundra));

        Assert.True(scenario.Target.CanAttackOnTurn(turn));
    }

    [Fact]
    public void MetabolicOverdriveDoesNotRemoveAlreadyDeclaredAttackerFromCombat()
    {
        Scenario scenario = ReadyScenario(targetKeywords: new[] { Keywords.Haste });
        Assert.True(scenario.Game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Combat, scenario.Game.GetCurrentPhase);
        Assert.True(scenario.Game.DeclareAttackers(
            scenario.Active,
            new List<CardInstance> { scenario.Target }));
        Assert.Contains(scenario.Target, scenario.Game.CombatState.Attackers);
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));

        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        ResolvePlayed(scenario);

        Assert.Contains(scenario.Target, scenario.Game.CombatState.Attackers);
        Assert.False(scenario.Target.CanAttackOnTurn(scenario.Game.GetTurnCount));

        PlayerState defender = scenario.Opponent;
        int healthBeforeCombat = defender.GetHealth();
        Assert.True(scenario.Game.FinishBlockerDeclaration());
        Assert.True(scenario.Game.ResolveCombat());
        Assert.Equal(healthBeforeCombat - scenario.Target.GetCurrentAttack(), defender.GetHealth());
    }

    [Fact]
    public void MetabolicOverdrivePaysOnceAndUsesStackAndTarpitsLifecycle()
    {
        Scenario scenario = ReadyScenario(biomass: 5);
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-1, false));
        Assert.Equal(5, scenario.Active.GetCurrentBiomass());
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));

        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        Assert.Equal(3, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());
        Assert.Equal(4, scenario.Target.GetCurrentHealth());

        ResolvePlayed(scenario);

        Assert.Equal(3, scenario.Active.GetCurrentBiomass());
        Assert.Equal(scenario.Target.GetMaxHealth(), scenario.Target.GetCurrentHealth());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.Equal(1, scenario.Active.Tarpits.GetCards()
            .Count(card => card == scenario.Instant));
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.False(scenario.Game.IsResponseWindowOpen());
        Assert.False(scenario.Game.PassPriority(scenario.Active));
    }

    private static void AssertRejected(Scenario scenario, CardInstance target)
    {
        int biomassBefore = scenario.Active.GetCurrentBiomass();
        int targetHealthBefore = target.GetCurrentHealth();
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));

        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            target));

        Assert.True(scenario.Active.Hand.Contains(scenario.Instant));
        Assert.Equal(CardZones.Hand, scenario.Instant.GetCurrentZoneName());
        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
        Assert.Equal(targetHealthBefore, target.GetCurrentHealth());
        Assert.True(scenario.Game.IsResponseWindowOpen());
        Assert.False(scenario.Game.HasPendingEffects());
    }

    private static Scenario ReadyScenario(
        int biomass = 5,
        bool targetControllerIsOpponent = false,
        KeywordType[]? targetKeywords = null)
    {
        PlayerState first = new PlayerState(CreateDeck(192000));
        PlayerState second = new PlayerState(CreateDeck(193000));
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
        PlayerState targetController = targetControllerIsOpponent
            ? opponent
            : active;
        CardInstance target = CreateDinosaur(191100, targetKeywords);
        Assert.True(game.Board.AddCardToBoard(
            targetController,
            target,
            BiomeType.Tundra));
        if (!target.HasKeyword(Keywords.Haste.Name))
        {
            Assert.True(target.UntapCard());
        }

        CardInstance instant = CreateInstant(191101);
        Assert.True(instant.SendToHand());
        Assert.True(active.Hand.Push(instant));
        Assert.True(active.AddBiomass(biomass));

        return new Scenario(game, active, opponent, target, instant);
    }

    private static void PlayAndResolve(Scenario scenario)
    {
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        ResolvePlayed(scenario);
    }

    private static void ResolvePlayed(Scenario scenario)
    {
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Active));
    }

    private static CardInstance CreateDinosaur(
        long instanceID,
        KeywordType[]? keywords = null)
    {
        DinoCardData data = new DinoCardData(
            "Metabolic Overdrive Test Dinosaur",
            TestCardIDs.FromInt((int)instanceID),
            1,
            5,
            3,
            2,
            2,
            -1,
            "metabolic-overdrive-test-dinosaur",
            (int)TribeType.Tyrannosaurs,
            new List<string>(),
            keywords?.ToList() ?? new List<KeywordType>());
        return new CardInstance(data, instanceID);
    }

    private static CardInstance CreateNonDinosaur(long instanceID)
    {
        return new CardInstance(
            new EffectCardData(
                "Not a Dinosaur",
                TestCardIDs.FromInt((int)instanceID),
                1,
                -1,
                CardType.Instant),
            instanceID);
    }

    private static CardInstance CreateInstant(long instanceID)
    {
        EffectCardData data = new EffectCardData(
            "Metabolic Overdrive",
            TestCardIDs.FromInt((int)instanceID),
            2,
            -1,
            CardType.Instant)
        {
            AbilityKeys = new List<string> { "metabolic-overdrive-effect" }
        };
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

    private sealed record Scenario(
        GameInstance Game,
        PlayerState Active,
        PlayerState Opponent,
        CardInstance Target,
        CardInstance Instant);
}
