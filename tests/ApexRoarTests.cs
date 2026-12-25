using Xunit;

public sealed class ApexRoarTests
{
    [Fact]
    public void ApexRoarFactoryCreatesEffectAndRequiresCarnivoreTarget()
    {
        Scenario scenario = ReadyScenario(196000);
        CardAbilityEffectFactory factory = BuiltInInstantEffectRegistry.Create();

        Assert.True(factory.TryCreate(
            scenario.ApexRoar,
            scenario.Active,
            scenario.Carnivore,
            out InstantEffect? effect));

        ApexRoarInstantEffect apexRoar =
            Assert.IsType<ApexRoarInstantEffect>(effect);
        Assert.Same(scenario.ApexRoar, apexRoar.InstantCard);
        Assert.Same(scenario.Active, apexRoar.Controller);
        Assert.Same(scenario.Carnivore, apexRoar.Target);

        Assert.False(factory.TryCreate(
            scenario.ApexRoar,
            scenario.Active,
            null,
            out _));
    }

    [Fact]
    public void ApexRoarRedirectsEnemyInstantAndResolvesBeforeIt()
    {
        Scenario scenario = ReadyScenario(197000);
        Assert.True(scenario.Carnivore.ApplyArmorDamage(1));
        Assert.True(scenario.EnemyTarget.ApplyArmorDamage(1));
        CardInstance enemyInstant = PrepareEnemyReinforce(
            scenario,
            scenario.EnemyTarget,
            1000);

        Assert.True(PlayApexRoar(scenario));

        Assert.Equal(8, scenario.Active.GetCurrentBiomass());
        Assert.Equal(8, scenario.Opponent.GetCurrentBiomass());
        Assert.Equal(CardZones.Stack, scenario.ApexRoar.GetCurrentZoneName());
        Assert.Equal(CardZones.Stack, enemyInstant.GetCurrentZoneName());
        Assert.Equal(1, scenario.Carnivore.GetCurrentDefense());
        Assert.Equal(1, scenario.EnemyTarget.GetCurrentDefense());
        Assert.Same(scenario.Opponent, scenario.Game.GetPriorityPlayer());

        ResolveTop(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.ApexRoar.GetCurrentZoneName());
        Assert.Equal(CardZones.Stack, enemyInstant.GetCurrentZoneName());
        Assert.Equal(1, scenario.Carnivore.GetCurrentDefense());
        Assert.Equal(1, scenario.EnemyTarget.GetCurrentDefense());
        Assert.True(scenario.Game.HasPendingEffects());

        ResolveTop(scenario);

        Assert.Equal(CardZones.Tarpits, enemyInstant.GetCurrentZoneName());
        Assert.Equal(2, scenario.Carnivore.GetCurrentDefense());
        Assert.Equal(1, scenario.EnemyTarget.GetCurrentDefense());
        Assert.Single(
            scenario.Active.Tarpits.GetCards(),
            card => card == scenario.ApexRoar);
        Assert.Single(
            scenario.Opponent.Tarpits.GetCards(),
            card => card == enemyInstant);
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.False(scenario.Game.IsResponseWindowOpen());
    }

    [Fact]
    public void ApexRoarRejectsWhenThereIsNoResponseWindowOrNoPendingEffect()
    {
        Scenario scenario = ReadyScenario(198000);
        AssertApexRejected(scenario, scenario.Carnivore);
        Assert.False(scenario.Game.IsResponseWindowOpen());

        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        AssertApexRejected(scenario, scenario.Carnivore);
        Assert.True(scenario.Game.IsResponseWindowOpen());
        Assert.False(scenario.Game.HasPendingEffects());
    }

    [Fact]
    public void ApexRoarRejectsWhenTopEffectBelongsToItsController()
    {
        Scenario scenario = ReadyScenario(199000);
        Assert.True(scenario.EnemyTarget.ApplyArmorDamage(1));
        CardInstance ownInstant = CreateMappedInstant(
            200000,
            "Reinforce",
            "reinforce-effect",
            2);
        PutInHand(scenario.Active, ownInstant);
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            ownInstant,
            scenario.EnemyTarget));
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.Same(scenario.Active, scenario.Game.GetPriorityPlayer());

        AssertApexRejected(scenario, scenario.Carnivore);
        Assert.Equal(CardZones.Stack, ownInstant.GetCurrentZoneName());
    }

    [Fact]
    public void ApexRoarRejectsNonTargetedInstantAndAdaptationAtTopOfStack()
    {
        Scenario nonTargeted = ReadyScenario(201000);
        CardInstance toxicSpores = CreateMappedInstant(
            202000,
            "Toxic Spores",
            "toxic-spores-effect",
            2);
        PutInHand(nonTargeted.Opponent, toxicSpores);
        Assert.True(nonTargeted.Game.OpenResponseWindow(nonTargeted.Opponent));
        Assert.True(nonTargeted.Game.PlayMappedInstant(
            nonTargeted.Opponent,
            toxicSpores));
        AssertApexRejected(nonTargeted, nonTargeted.Carnivore);
        Assert.Equal(CardZones.Stack, toxicSpores.GetCurrentZoneName());

        Scenario adaptationScenario = ReadyScenario(203000);
        CardInstance adaptation = CreateEffectCard(
            204000,
            CardType.Adaptation,
            1);
        PutInHand(adaptationScenario.Active, adaptation);
        Assert.True(adaptationScenario.Game.PlayAdaptation(
            adaptationScenario.Active,
            adaptation,
            adaptationScenario.Carnivore));
        Assert.True(adaptationScenario.Game.PassPriority(
            adaptationScenario.Opponent));

        AssertApexRejected(
            adaptationScenario,
            adaptationScenario.Carnivore);
        Assert.Equal(CardZones.Stack, adaptation.GetCurrentZoneName());
    }

    [Fact]
    public void ApexRoarRejectsInvalidCarnivoreTargetsWithoutChangingResponseState()
    {
        Scenario nonDinosaur = ReadyScenario(205000);
        PrepareEnemyReinforce(nonDinosaur, nonDinosaur.EnemyTarget, 1000);
        AssertApexRejected(
            nonDinosaur,
            CreateEffectCard(206000, CardType.Adaptation, 0));

        Scenario nonCarnivore = ReadyScenario(207000);
        PrepareEnemyReinforce(nonCarnivore, nonCarnivore.EnemyTarget, 1000);
        CardInstance plainDinosaur = CreateDinosaur(208000);
        Assert.True(nonCarnivore.Game.Board.AddCardToBoard(
            nonCarnivore.Active,
            plainDinosaur,
            BiomeType.Tundra));
        AssertApexRejected(nonCarnivore, plainDinosaur);

        Scenario dead = ReadyScenario(209000);
        PrepareEnemyReinforce(dead, dead.EnemyTarget, 1000);
        Assert.True(dead.Carnivore.ModifyCurrentHealthWithoutDeathResolution(
            -dead.Carnivore.GetCurrentHealth(),
            false));
        AssertApexRejected(dead, dead.Carnivore);

        Scenario offBoard = ReadyScenario(210000);
        PrepareEnemyReinforce(offBoard, offBoard.EnemyTarget, 1000);
        CardInstance absentCarnivore = CreateDinosaur(
            211000,
            isCarnivore: true);
        AssertApexRejected(offBoard, absentCarnivore);

        Scenario opposing = ReadyScenario(212000);
        PrepareEnemyReinforce(opposing, opposing.EnemyTarget, 1000);
        CardInstance opponentCarnivore = CreateDinosaur(
            213000,
            isCarnivore: true);
        Assert.True(opposing.Game.Board.AddCardToBoard(
            opposing.Opponent,
            opponentCarnivore,
            BiomeType.Tundra));
        AssertApexRejected(opposing, opponentCarnivore);
    }

    [Fact]
    public void ApexRoarRejectsInsufficientBiomassWithoutChangingPendingEffect()
    {
        Scenario scenario = ReadyScenario(214000, activeBiomass: 1);
        CardInstance enemyInstant = PrepareEnemyReinforce(
            scenario,
            scenario.EnemyTarget,
            1000);
        PlayerState? priorityBefore = scenario.Game.GetPriorityPlayer();
        int biomassBefore = scenario.Active.GetCurrentBiomass();

        Assert.False(PlayApexRoar(scenario));

        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
        Assert.True(scenario.Active.Hand.Contains(scenario.ApexRoar));
        Assert.Equal(CardZones.Hand, scenario.ApexRoar.GetCurrentZoneName());
        Assert.Equal(CardZones.Stack, enemyInstant.GetCurrentZoneName());
        Assert.True(scenario.Game.HasPendingEffects());
        Assert.True(scenario.Game.IsResponseWindowOpen());
        Assert.Same(priorityBefore, scenario.Game.GetPriorityPlayer());
    }

    [Fact]
    public void ApexRoarDoesNothingIfCarnivoreLeavesOrDiesBeforeResolution()
    {
        Scenario leftPlay = ReadyScenario(215000);
        Assert.True(leftPlay.EnemyTarget.ApplyArmorDamage(1));
        CardInstance firstEnemyInstant = PrepareEnemyReinforce(
            leftPlay,
            leftPlay.EnemyTarget,
            1000);
        Assert.True(PlayApexRoar(leftPlay));
        Assert.True(leftPlay.Game.Board.SendCardToTarpits(leftPlay.Carnivore));

        ResolveTop(leftPlay);
        Assert.Equal(CardZones.Tarpits, leftPlay.ApexRoar.GetCurrentZoneName());
        Assert.Equal(CardZones.Stack, firstEnemyInstant.GetCurrentZoneName());
        ResolveTop(leftPlay);
        Assert.Equal(2, leftPlay.EnemyTarget.GetCurrentDefense());
        Assert.Equal(CardZones.Tarpits, firstEnemyInstant.GetCurrentZoneName());

        Scenario dead = ReadyScenario(216000);
        Assert.True(dead.Carnivore.ApplyArmorDamage(1));
        Assert.True(dead.EnemyTarget.ApplyArmorDamage(1));
        CardInstance secondEnemyInstant = PrepareEnemyReinforce(
            dead,
            dead.EnemyTarget,
            1000);
        Assert.True(PlayApexRoar(dead));
        Assert.True(dead.Carnivore.ModifyCurrentHealthWithoutDeathResolution(
            -dead.Carnivore.GetCurrentHealth(),
            false));

        ResolveTop(dead);
        ResolveTop(dead);

        Assert.Equal(2, dead.EnemyTarget.GetCurrentDefense());
        Assert.Equal(1, dead.Carnivore.GetCurrentDefense());
        Assert.Equal(CardZones.Tarpits, secondEnemyInstant.GetCurrentZoneName());
    }

    [Fact]
    public void LaterResponseResolvesBeforeApexRedirectsTheInstantBeneathIt()
    {
        Scenario scenario = ReadyScenario(217000);
        Assert.True(scenario.Carnivore.ApplyArmorDamage(1));
        Assert.True(scenario.EnemyTarget.ApplyArmorDamage(1));
        CardInstance firstEnemyInstant = PrepareEnemyReinforce(
            scenario,
            scenario.EnemyTarget,
            1000);
        Assert.True(PlayApexRoar(scenario));

        CardInstance laterResponseTarget = CreateDinosaur(300000);
        Assert.True(scenario.Game.Board.AddCardToBoard(
            scenario.Opponent,
            laterResponseTarget,
            BiomeType.Tundra));
        Assert.True(laterResponseTarget.ApplyArmorDamage(1));
        CardInstance laterEnemyInstant = CreateMappedInstant(
            219000,
            "Later Reinforce",
            "reinforce-effect",
            2);
        PutInHand(scenario.Opponent, laterEnemyInstant);
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Opponent,
            laterEnemyInstant,
            laterResponseTarget));

        ResolveTop(scenario);
        Assert.Equal(2, laterResponseTarget.GetCurrentDefense());
        Assert.Equal(1, scenario.Carnivore.GetCurrentDefense());
        Assert.Equal(1, scenario.EnemyTarget.GetCurrentDefense());
        Assert.Equal(CardZones.Stack, firstEnemyInstant.GetCurrentZoneName());
        Assert.Equal(CardZones.Stack, scenario.ApexRoar.GetCurrentZoneName());

        ResolveTop(scenario);
        Assert.Equal(CardZones.Tarpits, scenario.ApexRoar.GetCurrentZoneName());
        Assert.Equal(CardZones.Stack, firstEnemyInstant.GetCurrentZoneName());
        Assert.Equal(1, scenario.Carnivore.GetCurrentDefense());

        ResolveTop(scenario);
        Assert.Equal(2, scenario.Carnivore.GetCurrentDefense());
        Assert.Equal(1, scenario.EnemyTarget.GetCurrentDefense());
        Assert.Equal(CardZones.Tarpits, firstEnemyInstant.GetCurrentZoneName());
        Assert.Equal(CardZones.Tarpits, laterEnemyInstant.GetCurrentZoneName());
    }

    [Fact]
    public void EvasiveManeuverCanRespondToApexRoarAndMoveItsCarnivoreTarget()
    {
        Scenario scenario = ReadyScenario(220000);
        CardInstance enemyInstant = PrepareEnemyReinforce(
            scenario,
            scenario.EnemyTarget,
            1000);
        Assert.True(PlayApexRoar(scenario));

        CardInstance evasive = CreateMappedInstant(
            221000,
            "Evasive Maneuver",
            "evasive-maneuver-effect",
            2);
        PutInHand(scenario.Opponent, evasive);
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Opponent,
            evasive,
            scenario.Carnivore,
            selectedBiome: BiomeType.Wetlands));

        ResolveTop(scenario);
        Assert.Equal(BiomeType.Wetlands, scenario.Carnivore.GetCurrentBiome());
        Assert.Equal(CardZones.Tarpits, evasive.GetCurrentZoneName());
        Assert.Equal(CardZones.Stack, scenario.ApexRoar.GetCurrentZoneName());
        Assert.Equal(CardZones.Stack, enemyInstant.GetCurrentZoneName());

        ResolveTop(scenario);
        Assert.Equal(CardZones.Tarpits, scenario.ApexRoar.GetCurrentZoneName());
        Assert.Equal(CardZones.Stack, enemyInstant.GetCurrentZoneName());
        ResolveTop(scenario);

        Assert.Equal(2, scenario.Carnivore.GetCurrentDefense());
        Assert.Equal(CardZones.Tarpits, enemyInstant.GetCurrentZoneName());
        Assert.Equal(BiomeType.Wetlands, scenario.Carnivore.GetCurrentBiome());
    }

    [Fact]
    public void ApexRoarCanRedirectEvasiveButEvasiveFizzlesWhenTargetNoLongerMatches()
    {
        Scenario scenario = ReadyScenario(222000);
        Assert.True(scenario.EnemyTarget.ApplyArmorDamage(1));
        CardInstance originalInstant = CreateMappedInstant(
            223000,
            "Original Reinforce",
            "reinforce-effect",
            2);
        PutInHand(scenario.Active, originalInstant);
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Active));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            originalInstant,
            scenario.EnemyTarget));

        CardInstance evasive = CreateMappedInstant(
            224000,
            "Evasive Maneuver",
            "evasive-maneuver-effect",
            2);
        PutInHand(scenario.Opponent, evasive);
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Opponent,
            evasive,
            scenario.EnemyTarget,
            selectedBiome: BiomeType.Wetlands));

        Assert.True(PlayApexRoar(scenario));
        ResolveTop(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.ApexRoar.GetCurrentZoneName());
        Assert.Equal(CardZones.Stack, evasive.GetCurrentZoneName());
        Assert.Equal(BiomeType.Tundra, scenario.Carnivore.GetCurrentBiome());

        ResolveTop(scenario);

        Assert.Equal(CardZones.Tarpits, evasive.GetCurrentZoneName());
        Assert.Equal(BiomeType.Tundra, scenario.Carnivore.GetCurrentBiome());
        Assert.Equal(CardZones.Stack, originalInstant.GetCurrentZoneName());

        ResolveTop(scenario);

        Assert.Equal(2, scenario.EnemyTarget.GetCurrentDefense());
        Assert.Equal(BiomeType.Tundra, scenario.Carnivore.GetCurrentBiome());
        Assert.Equal(CardZones.Tarpits, originalInstant.GetCurrentZoneName());
    }

    private static Scenario ReadyScenario(
        int seed,
        int activeBiomass = 10,
        int opponentBiomass = 10)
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
        Assert.True(active.AddBiomass(activeBiomass));
        Assert.True(opponent.AddBiomass(opponentBiomass));

        CardInstance carnivore = CreateDinosaur(seed + 1000, isCarnivore: true);
        CardInstance enemyTarget = CreateDinosaur(seed + 1001);
        Assert.True(game.Board.AddCardToBoard(
            active,
            carnivore,
            BiomeType.Tundra));
        Assert.True(game.Board.AddCardToBoard(
            opponent,
            enemyTarget,
            BiomeType.Tundra));

        CardInstance apexRoar = CreateMappedInstant(
            seed + 1002,
            "Apex Roar",
            "apex-roar-effect",
            2);
        PutInHand(active, apexRoar);

        return new Scenario(
            game,
            active,
            opponent,
            carnivore,
            enemyTarget,
            apexRoar);
    }

    private static CardInstance PrepareEnemyReinforce(
        Scenario scenario,
        CardInstance target,
        int offset)
    {
        CardInstance enemyInstant = CreateMappedInstant(
            scenario.ApexRoar.GetInstanceID() + offset,
            "Enemy Reinforce",
            "reinforce-effect",
            2);
        PutInHand(scenario.Opponent, enemyInstant);
        Assert.True(scenario.Game.OpenResponseWindow(scenario.Opponent));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Opponent,
            enemyInstant,
            target));
        Assert.Same(scenario.Active, scenario.Game.GetPriorityPlayer());
        return enemyInstant;
    }

    private static bool PlayApexRoar(Scenario scenario) =>
        scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.ApexRoar,
            scenario.Carnivore);

    private static void AssertApexRejected(
        Scenario scenario,
        CardInstance target)
    {
        int biomassBefore = scenario.Active.GetCurrentBiomass();
        string cardZoneBefore = scenario.ApexRoar.GetCurrentZoneName();
        string targetZoneBefore = target.GetCurrentZoneName();
        int targetHealthBefore = target.GetCurrentHealth();
        int targetDefenseBefore = target.GetCurrentDefense();
        BiomeType targetBiomeBefore = target.GetCurrentBiome();
        bool hasPendingBefore = scenario.Game.HasPendingEffects();
        bool responseOpenBefore = scenario.Game.IsResponseWindowOpen();
        PlayerState? priorityBefore = scenario.Game.GetPriorityPlayer();

        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.ApexRoar,
            target));

        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
        Assert.Equal(cardZoneBefore, scenario.ApexRoar.GetCurrentZoneName());
        Assert.True(scenario.Active.Hand.Contains(scenario.ApexRoar));
        Assert.Equal(targetZoneBefore, target.GetCurrentZoneName());
        Assert.Equal(targetHealthBefore, target.GetCurrentHealth());
        Assert.Equal(targetDefenseBefore, target.GetCurrentDefense());
        Assert.Equal(targetBiomeBefore, target.GetCurrentBiome());
        Assert.Equal(hasPendingBefore, scenario.Game.HasPendingEffects());
        Assert.Equal(responseOpenBefore, scenario.Game.IsResponseWindowOpen());
        Assert.Same(priorityBefore, scenario.Game.GetPriorityPlayer());
    }

    private static void ResolveTop(Scenario scenario)
    {
        PlayerState priority = scenario.Game.GetPriorityPlayer()!;
        PlayerState other = priority == scenario.Active
            ? scenario.Opponent
            : scenario.Active;
        Assert.True(scenario.Game.PassPriority(priority));
        Assert.True(scenario.Game.PassPriority(other));
    }

    private static CardInstance CreateDinosaur(
        long instanceId,
        bool isCarnivore = false)
    {
        DinoCardData data = new DinoCardData(
            "Apex Roar Dinosaur",
            TestCardIDs.FromInt((int)instanceId),
            0,
            5,
            3,
            2,
            2,
            -1,
            $"apex-roar-dinosaur-{instanceId}",
            (int)TribeType.Tyrannosaurs,
            isCarnivore ? new List<string> { Traits.Carnivore } : new List<string>(),
            new List<KeywordType>());
        return new CardInstance(data, instanceId);
    }

    private static CardInstance CreateMappedInstant(
        long instanceId,
        string name,
        string abilityKey,
        int cost)
    {
        EffectCardData data = new EffectCardData(
            name,
            TestCardIDs.FromInt((int)instanceId),
            cost,
            -1,
            CardType.Instant)
        {
            AbilityKeys = new List<string> { abilityKey }
        };
        return new CardInstance(data, instanceId);
    }

    private static CardInstance CreateEffectCard(
        long instanceId,
        CardType cardType,
        int cost)
    {
        EffectCardData data = new EffectCardData(
            "Apex Roar non-dinosaur target",
            TestCardIDs.FromInt((int)instanceId),
            cost,
            -1,
            cardType);
        return new CardInstance(data, instanceId);
    }

    private static void PutInHand(PlayerState player, CardInstance card)
    {
        Assert.True(card.SendToHand());
        Assert.True(player.Hand.Push(card));
    }

    private static Deck CreateDeck(int firstInstanceId)
    {
        Deck deck = new Deck();
        for (int index = 0; index < 60; index++)
        {
            long instanceId = firstInstanceId + index;
            DinoCardData data = new DinoCardData(
                $"Apex Roar setup Dinosaur {index}",
                TestCardIDs.FromInt((int)instanceId),
                0,
                1,
                0,
                0,
                1,
                -1,
                "apex-roar-setup-dinosaur",
                (int)TribeType.Tyrannosaurs,
                new List<string>(),
                new List<KeywordType>());
            Assert.True(deck.Push(new CardInstance(data, instanceId)));
        }
        return deck;
    }

    private sealed record Scenario(
        GameInstance Game,
        PlayerState Active,
        PlayerState Opponent,
        CardInstance Carnivore,
        CardInstance EnemyTarget,
        CardInstance ApexRoar);
}
