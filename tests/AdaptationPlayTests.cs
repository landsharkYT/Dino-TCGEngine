using Xunit;

public sealed class AdaptationPlayTests
{
    [Theory]
    [InlineData("mazothairos-effect", true, true)]
    [InlineData("mazothairos-effect", false, false)]
    [InlineData("titanomyrma-effect", true, true)]
    [InlineData("titanomyrma-effect", false, false)]
    [InlineData("archimylacris-effect", true, true)]
    [InlineData("archimylacris-effect", false, true)]
    [InlineData("haidomyrmex-effect", true, true)]
    [InlineData("haidomyrmex-effect", false, true)]
    [InlineData("pseudopulex-effect", true, true)]
    [InlineData("pseudopulex-effect", false, true)]
    [InlineData("bombus-cerdanyensis-effect", true, false)]
    [InlineData("bombus-cerdanyensis-effect", false, true)]
    public void AdaptationHostOwnershipFollowsTheAbilityKey(string abilityKey, bool enemyHost, bool expected)
    {
        Scenario scenario = ReadyScenario(935000);
        CardInstance host = enemyHost ? AddEnemyHost(scenario, 935202) : scenario.Host;
        Assert.True(host.AddTrait(Traits.Herbivore));
        CardInstance adaptation = AddSwarmToHand(scenario, abilityKey);

        if (!expected)
        {
            AssertRejectedWithoutChanges(scenario, scenario.Active, adaptation, host);
            return;
        }

        Assert.True(scenario.Game.PlayAdaptation(scenario.Active, adaptation, host));
        ResolveCurrentEffect(scenario);

        Assert.Same(adaptation, Assert.Single(host.GetAttachedCards()));
        Assert.Same(scenario.Active, scenario.Game.Board.GetController(adaptation));
    }
    [Theory]
    [InlineData("bombus-cerdanyensis-effect", false)]
    [InlineData("pseudopulex-effect", true)]
    public void SwarmAdaptationRejectsAnIncompatibleHost(string abilityKey, bool thickHide)
    {
        Scenario scenario = ReadyScenario(936000);
        if (thickHide)
        {
            Assert.True(scenario.Host.AddKeyword(Keywords.ThickHide.Name, 1));
        }
        CardInstance adaptation = AddSwarmToHand(scenario, abilityKey);

        AssertRejectedWithoutChanges(scenario, scenario.Active, adaptation, scenario.Host);
    }
    [Fact]
    public void EnemyCamoRequiresFriendlyKeenEyesInTheHostsBiome()
    {
        Scenario scenario = ReadyScenario(937000);
        CardInstance host = AddEnemyHost(scenario, 937202);
        Assert.True(host.AddKeyword(Keywords.Camo.Name, 1));
        Assert.True(host.AddKeyword(Keywords.KeenEyes.Name, 1));
        CardInstance scout = CreateDinosaur(937203);
        Assert.True(scout.AddKeyword(Keywords.KeenEyes.Name, 1));
        Assert.True(scenario.Game.Board.AddCardToBoard(scenario.Active, scout, BiomeType.Wetlands, scenario.Game.GetTurnCount));
        CardInstance adaptation = AddSwarmToHand(scenario, "mazothairos-effect");

        AssertRejectedWithoutChanges(scenario, scenario.Active, adaptation, host);

        Assert.True(scenario.Host.AddKeyword(Keywords.KeenEyes.Name, 1));
        Assert.True(scenario.Game.PlayAdaptation(scenario.Active, adaptation, host));
        ResolveCurrentEffect(scenario);
        Assert.Same(adaptation, Assert.Single(host.GetAttachedCards()));
    }
    [Fact]
    public void EnemyHostGainingCamoBeforeResolutionSendsAdaptationToCastersTarpits()
    {
        Scenario scenario = ReadyScenario(938000);
        CardInstance host = AddEnemyHost(scenario, 938202);
        CardInstance adaptation = AddSwarmToHand(scenario, "titanomyrma-effect");
        Assert.True(scenario.Game.PlayAdaptation(scenario.Active, adaptation, host));
        Assert.True(host.AddKeyword(Keywords.Camo.Name, 1));

        ResolveCurrentEffect(scenario);

        Assert.Empty(host.GetAttachedCards());
        Assert.Equal(CardZones.Tarpits, adaptation.GetCurrentZoneName());
        Assert.True(scenario.Active.Tarpits.Contains(adaptation));
        Assert.Null(scenario.Game.Board.GetController(adaptation));
    }
    [Fact]
    public void PlayAdaptationPaysOnceAndOpensResponseWindowBeforeAttachment()
    {
        Scenario scenario = ReadyScenario(910000);

        Assert.True(scenario.Game.PlayAdaptation(scenario.Active, scenario.Adaptation, scenario.Host));

        Assert.Equal(7, scenario.Active.GetCurrentBiomass());
        Assert.False(scenario.Active.Hand.Contains(scenario.Adaptation));
        Assert.Equal(CardZones.Stack, scenario.Adaptation.GetCurrentZoneName());
        Assert.Empty(scenario.Host.GetAttachedCards());
        Assert.Null(scenario.Game.Board.GetController(scenario.Adaptation));
        Assert.True(scenario.Game.HasPendingEffects());
        Assert.True(scenario.Game.IsResponseWindowOpen());
        Assert.Same(scenario.Opponent, scenario.Game.GetPriorityPlayer());
    }
    [Fact]
    public void PassingTwiceAttachesAdaptationAndPreservesOwnerMappingExactlyOnce()
    {
        Scenario scenario = ReadyScenario(911000);
        Assert.True(scenario.Game.PlayAdaptation(scenario.Active, scenario.Adaptation, scenario.Host));

        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.Equal(CardZones.Stack, scenario.Adaptation.GetCurrentZoneName());
        Assert.Empty(scenario.Host.GetAttachedCards());

        Assert.True(scenario.Game.PassPriority(scenario.Active));

        Assert.Equal(7, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.Attached, scenario.Adaptation.GetCurrentZoneName());
        Assert.Same(scenario.Adaptation, scenario.Host.FindAttachedCard(scenario.Adaptation.GetInstanceID()));
        Assert.Same(scenario.Active, scenario.Game.Board.GetController(scenario.Adaptation));
        Assert.Single(scenario.Host.GetAttachedCards());
        Assert.False(scenario.Game.HasPendingEffects());
        GameTestSetup.CloseEmptyResponseWindow(scenario.Game);
        Assert.Null(scenario.Game.GetPriorityPlayer());
    }
    [Fact]
    public void PlayAdaptationRejectsInvalidCardHostAndOwnerWithoutChangingState()
    {
        Scenario nonAdaptation = ReadyScenario(912000);
        CardInstance instant = CreateEffectCard(912001, CardType.Instant, 3);
        PutInHand(nonAdaptation.Active, instant);
        AssertRejectedWithoutChanges(nonAdaptation, nonAdaptation.Active, instant, nonAdaptation.Host);

        Scenario cardNotInHand = ReadyScenario(913000);
        CardInstance absentAdaptation = CreateAdaptation(913001);
        AssertRejectedWithoutChanges(cardNotInHand, cardNotInHand.Active, absentAdaptation, cardNotInHand.Host);

        Scenario offBoardHost = ReadyScenario(914000);
        CardInstance absentHost = CreateDinosaur(914001);
        AssertRejectedWithoutChanges(offBoardHost, offBoardHost.Active, offBoardHost.Adaptation, absentHost);

        Scenario phenomenonHost = ReadyScenario(915000);
        CardInstance phenomenon = CreateEffectCard(915001, CardType.Phenomenon, 0);
        Assert.True(phenomenon.SendToHand());
        Assert.True(phenomenonHost.Game.Board.AddPhenomenonToBoard(phenomenonHost.Active, phenomenon));
        AssertRejectedWithoutChanges(phenomenonHost, phenomenonHost.Active, phenomenonHost.Adaptation, phenomenon);

        Scenario opponentHost = ReadyScenario(916000);
        CardInstance enemyHost = CreateDinosaur(916001);
        Assert.True(opponentHost.Game.Board.AddCardToBoard(opponentHost.Opponent, enemyHost, BiomeType.Tundra, opponentHost.Game.GetTurnCount));
        AssertRejectedWithoutChanges(opponentHost, opponentHost.Active, opponentHost.Adaptation, enemyHost);

        Scenario deadHost = ReadyScenario(917000);
        Assert.True(deadHost.Host.ModifyCurrentHealthWithoutDeathResolution(-deadHost.Host.GetCurrentHealth(), false));
        Assert.Equal(0, deadHost.Host.GetCurrentHealth());
        AssertRejectedWithoutChanges(deadHost, deadHost.Active, deadHost.Adaptation, deadHost.Host);
    }
    [Fact]
    public void PlayAdaptationRejectsWrongTimingAndExistingResponseState()
    {
        Scenario wrongPhase = ReadyScenario(918000);
        Assert.True(GameTestSetup.AdvanceToCombat(wrongPhase.Game));
        Assert.Equal(GameInstance.GamePhases.Combat, wrongPhase.Game.GetCurrentPhase);
        AssertRejectedWithoutChanges(wrongPhase, wrongPhase.Active, wrongPhase.Adaptation, wrongPhase.Host);

        Scenario wrongPlayer = ReadyScenario(919000);
        CardInstance opponentAdaptation = CreateAdaptation(919001);
        PutInHand(wrongPlayer.Opponent, opponentAdaptation);
        CardInstance opponentHost = CreateDinosaur(919002);
        Assert.True(wrongPlayer.Game.Board.AddCardToBoard(wrongPlayer.Opponent, opponentHost, BiomeType.Tundra, wrongPlayer.Game.GetTurnCount));
        AssertRejectedWithoutChanges(wrongPlayer, wrongPlayer.Opponent, opponentAdaptation, opponentHost);

        Scenario openWindow = ReadyScenario(920000);
        Assert.True(openWindow.Game.OpenResponseWindow(openWindow.Active));
        AssertRejectedWithoutChanges(openWindow, openWindow.Active, openWindow.Adaptation, openWindow.Host);

        Scenario pendingEffect = ReadyScenario(921000);
        Assert.True(pendingEffect.Game.AddPendingEffect(new NoOpPendingEffect(pendingEffect.Active), pendingEffect.Active));
        PlayerState priorityBefore = pendingEffect.Game.GetPriorityPlayer()!;
        AssertRejectedWithoutChanges(pendingEffect, pendingEffect.Active, pendingEffect.Adaptation, pendingEffect.Host);
        Assert.Same(priorityBefore, pendingEffect.Game.GetPriorityPlayer());
    }
    [Fact]
    public void InsufficientBiomassAndFailedStackTransitionRollBack()
    {
        Scenario insufficient = ReadyScenario(922000, activeBiomass: 2);
        AssertRejectedWithoutChanges(insufficient, insufficient.Active, insufficient.Adaptation, insufficient.Host);

        Scenario cannotEnterStack = ReadyScenario(923000);
        CardInstance adaptationThatCannotEnterStack = CreateAdaptation(923001);
        Assert.Equal(CardZones.Deck, adaptationThatCannotEnterStack.GetCurrentZoneName());
        Assert.True(cannotEnterStack.Active.Hand.Push(adaptationThatCannotEnterStack));
        int biomassBefore = cannotEnterStack.Active.GetCurrentBiomass();

        Assert.False(cannotEnterStack.Game.PlayAdaptation(cannotEnterStack.Active, adaptationThatCannotEnterStack, cannotEnterStack.Host));

        Assert.Equal(biomassBefore, cannotEnterStack.Active.GetCurrentBiomass());
        Assert.True(cannotEnterStack.Active.Hand.Contains(adaptationThatCannotEnterStack));
        Assert.Equal(CardZones.Deck, adaptationThatCannotEnterStack.GetCurrentZoneName());
        Assert.Empty(cannotEnterStack.Host.GetAttachedCards());
        Assert.False(cannotEnterStack.Game.HasPendingEffects());
        Assert.False(cannotEnterStack.Game.IsResponseWindowOpen());
    }
    [Fact]
    public void AdaptationCannotBePlayedAgainAfterItIsOnTheStack()
    {
        Scenario scenario = ReadyScenario(924000);
        Assert.True(scenario.Game.PlayAdaptation(scenario.Active, scenario.Adaptation, scenario.Host));
        int biomassAfterFirstPlay = scenario.Active.GetCurrentBiomass();
        PlayerState priorityBefore = scenario.Game.GetPriorityPlayer()!;

        Assert.False(scenario.Game.PlayAdaptation(scenario.Active, scenario.Adaptation, scenario.Host));

        Assert.Equal(biomassAfterFirstPlay, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.Stack, scenario.Adaptation.GetCurrentZoneName());
        Assert.Empty(scenario.Host.GetAttachedCards());
        Assert.True(scenario.Game.HasPendingEffects());
        Assert.Same(priorityBefore, scenario.Game.GetPriorityPlayer());

        ResolveCurrentEffect(scenario);

        Assert.Equal(CardZones.Attached, scenario.Adaptation.GetCurrentZoneName());
        Assert.Single(scenario.Host.GetAttachedCards());
        Assert.Equal(biomassAfterFirstPlay, scenario.Active.GetCurrentBiomass());
        Assert.False(scenario.Game.HasPendingEffects());
        GameTestSetup.CloseEmptyResponseWindow(scenario.Game);
    }
    [Fact]
    public void AdaptationGoesToOwnersTarpitsIfHostLeavesBeforeResolution()
    {
        Scenario scenario = ReadyScenario(925000);
        Assert.True(scenario.Game.PlayAdaptation(scenario.Active, scenario.Adaptation, scenario.Host));
        Assert.True(scenario.Game.Board.SendCardToTarpits(scenario.Host));

        ResolveCurrentEffect(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Host.GetCurrentZoneName());
        Assert.Equal(CardZones.Tarpits, scenario.Adaptation.GetCurrentZoneName());
        Assert.True(scenario.Active.Tarpits.Contains(scenario.Adaptation));
        Assert.Null(scenario.Game.Board.GetController(scenario.Adaptation));
        Assert.Empty(scenario.Host.GetAttachedCards());
        Assert.False(scenario.Game.HasPendingEffects());
        GameTestSetup.CloseEmptyResponseWindow(scenario.Game);
    }
    [Fact]
    public void EvasiveManeuverCanMoveAdaptationHostBeforeAttachmentResolves()
    {
        Scenario scenario = ReadyScenario(926000);
        Assert.True(scenario.Game.PlayAdaptation(scenario.Active, scenario.Adaptation, scenario.Host));
        CardInstance evasive = CreateEvasiveInstant(926001);
        PutInHand(scenario.Opponent, evasive);

        Assert.True(scenario.Game.PlayMappedInstant(scenario.Opponent, evasive, scenario.Host, selectedBiome: BiomeType.Wetlands));

        Assert.Equal(CardZones.Stack, scenario.Adaptation.GetCurrentZoneName());
        Assert.Equal(CardZones.Stack, evasive.GetCurrentZoneName());
        Assert.Empty(scenario.Host.GetAttachedCards());
        Assert.Equal(7, scenario.Active.GetCurrentBiomass());
        Assert.Equal(8, scenario.Opponent.GetCurrentBiomass());

        Assert.True(scenario.Game.PassPriority(scenario.Active));
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));

        Assert.Equal(BiomeType.Wetlands, scenario.Host.GetCurrentBiome());
        Assert.Equal(CardZones.Tarpits, evasive.GetCurrentZoneName());
        Assert.Equal(CardZones.Stack, scenario.Adaptation.GetCurrentZoneName());
        Assert.Empty(scenario.Host.GetAttachedCards());
        Assert.True(scenario.Game.HasPendingEffects());
        Assert.True(scenario.Game.IsResponseWindowOpen());

        Assert.True(scenario.Game.PassPriority(scenario.Active));
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));

        Assert.Equal(CardZones.Attached, scenario.Adaptation.GetCurrentZoneName());
        Assert.Same(scenario.Active, scenario.Game.Board.GetController(scenario.Adaptation));
        Assert.Same(scenario.Adaptation, scenario.Host.FindAttachedCard(scenario.Adaptation.GetInstanceID()));
        Assert.Single(scenario.Host.GetAttachedCards());
        Assert.Equal(7, scenario.Active.GetCurrentBiomass());
        Assert.Equal(8, scenario.Opponent.GetCurrentBiomass());
        Assert.False(scenario.Game.HasPendingEffects());
        GameTestSetup.CloseEmptyResponseWindow(scenario.Game);
    }
    [Fact]
    public void EvasiveManeuverRejectsWrongTargetAndInvalidDestinationWhileAdaptationWaits()
    {
        Scenario wrongTarget = ReadyScenario(927000);
        CardInstance otherHost = CreateDinosaur(927001);
        Assert.True(wrongTarget.Game.Board.AddCardToBoard(wrongTarget.Active, otherHost, BiomeType.Tundra, wrongTarget.Game.GetTurnCount));
        Assert.True(wrongTarget.Game.PlayAdaptation(wrongTarget.Active, wrongTarget.Adaptation, wrongTarget.Host));
        CardInstance wrongTargetEvasive = CreateEvasiveInstant(927002);
        PutInHand(wrongTarget.Opponent, wrongTargetEvasive);
        AssertRejectedEvasive(wrongTarget, wrongTargetEvasive, otherHost, BiomeType.Wetlands);
        ResolveCurrentEffect(wrongTarget);
        Assert.Equal(CardZones.Attached, wrongTarget.Adaptation.GetCurrentZoneName());

        Scenario invalidBiome = ReadyScenario(928000);
        Assert.True(invalidBiome.Game.PlayAdaptation(invalidBiome.Active, invalidBiome.Adaptation, invalidBiome.Host));
        CardInstance invalidBiomeEvasive = CreateEvasiveInstant(928001);
        PutInHand(invalidBiome.Opponent, invalidBiomeEvasive);
        AssertRejectedEvasive(invalidBiome, invalidBiomeEvasive, invalidBiome.Host, BiomeType.Scorched_Earth);
        AssertRejectedEvasive(invalidBiome, invalidBiomeEvasive, invalidBiome.Host, BiomeType.None);
        ResolveCurrentEffect(invalidBiome);
        Assert.Equal(CardZones.Attached, invalidBiome.Adaptation.GetCurrentZoneName());
        Assert.Equal(BiomeType.Tundra, invalidBiome.Host.GetCurrentBiome());
    }
    [Fact]
    public void AlphaGrantsTwoAttackAndApex()
    {
        Scenario scenario = ReadyScenario(929000);

        Assert.Equal(3, scenario.Host.GetCurrentAttack());
        CardInstance alpha = AttachPassiveAdaptation(scenario, 929202, "alpha-effect");

        Assert.Equal(5, scenario.Host.GetCurrentAttack());
        Assert.True(scenario.Host.HasKeyword(Keywords.Apex.Name));
        Assert.Equal(1, scenario.Host.GetKeywordLevel(Keywords.Apex.Name));
        Assert.Same(alpha, scenario.Host.FindAttachedCard(alpha.GetInstanceID()));
    }
    [Fact]
    public void VenomGlandsGrantsVenomousAndTriggersCombatPoison()
    {
        Scenario scenario = ReadyScenario(930000);
        AttachPassiveAdaptation(scenario, 930202, "venom-glands-effect");
        Assert.False(scenario.Host.IsTapped());
        CardInstance blocker = CreateDinosaur(930203);
        Assert.True(scenario.Game.Board.AddCardToBoard(scenario.Opponent, blocker, BiomeType.Tundra, scenario.Game.GetTurnCount));
        Assert.False(blocker.IsTapped());
        Assert.True(scenario.Host.HasKeyword(Keywords.Venomous.Name));

        Assert.True(GameTestSetup.AdvanceToCombat(scenario.Game));
        Assert.True(scenario.Game.DeclareAttackers(scenario.Active, new List<CardInstance> { scenario.Host }));
        GameTestSetup.CloseEmptyResponseWindow(scenario.Game);
        Assert.True(scenario.Game.DeclareBlocker(scenario.Opponent, scenario.Host, blocker));
        Assert.True(scenario.Game.FinishBlockerDeclaration());
        GameTestSetup.CloseEmptyResponseWindow(scenario.Game);
        Assert.True(scenario.Game.ResolveCombat());

        Assert.Equal(4, blocker.GetCurrentHealth());
        Assert.True(blocker.HasCounter(Counters.Poison.Name));
    }
    [Fact]
    public void OsteodermArmorGrantsDefenseAndThickHideCombatProtection()
    {
        Scenario scenario = ReadyScenario(931000);
        AttachPassiveAdaptation(scenario, 931202, "osteoderm-armor-effect");
        Assert.False(scenario.Host.IsTapped());
        CardInstance blocker = CreateDinosaur(931203);
        Assert.True(blocker.AddKeyword(Keywords.Venomous.Name, 1));
        Assert.True(blocker.ModifyCurrentAttack(3));
        Assert.True(scenario.Game.Board.AddCardToBoard(scenario.Opponent, blocker, BiomeType.Tundra, scenario.Game.GetTurnCount));
        Assert.False(blocker.IsTapped());

        Assert.Equal(5, scenario.Host.GetCurrentDefense());
        Assert.True(scenario.Host.HasKeyword(Keywords.ThickHide.Name));
        Assert.True(GameTestSetup.AdvanceToCombat(scenario.Game));
        Assert.True(scenario.Game.DeclareAttackers(scenario.Active, new List<CardInstance> { scenario.Host }));
        GameTestSetup.CloseEmptyResponseWindow(scenario.Game);
        Assert.True(scenario.Game.DeclareBlocker(scenario.Opponent, scenario.Host, blocker));
        Assert.True(scenario.Game.FinishBlockerDeclaration());
        GameTestSetup.CloseEmptyResponseWindow(scenario.Game);
        Assert.True(scenario.Game.ResolveCombat());

        Assert.Equal(4, scenario.Host.GetCurrentHealth());
        Assert.False(scenario.Host.HasCounter(Counters.Poison.Name));
    }
    [Fact]
    public void FeatheredCoatGrantsEndothermAndAppearsInCurrentTraits()
    {
        Scenario scenario = ReadyScenario(932000);
        CardInstance ectotherm = CreateDinosaur(932202, Traits.Ectotherm);
        Assert.True(scenario.Game.Board.AddCardToBoard(scenario.Active, ectotherm, BiomeType.Tundra, scenario.Game.GetTurnCount - 1));
        Assert.True(ectotherm.HasTrait(Traits.Ectotherm));
        Assert.False(ectotherm.HasTrait(Traits.Endotherm));
        Assert.DoesNotContain(Traits.Endotherm, ectotherm.GetCurrentTraits());
        Assert.False(scenario.Game.CombatResolver.CanAttack(ectotherm, scenario.Game.GetTurnCount));

        AttachPassiveAdaptation(scenario, 932203, "feathered-coat-effect", ectotherm);

        Assert.True(ectotherm.HasTrait(Traits.Endotherm));
        Assert.Contains(Traits.Endotherm, ectotherm.GetCurrentTraits());
        Assert.True(scenario.Game.CombatResolver.CanAttack(ectotherm, scenario.Game.GetTurnCount));
    }
    [Fact]
    public void RemovingAttachedAdaptationRemovesItsHostGrant()
    {
        Scenario scenario = ReadyScenario(933000);
        CardInstance alpha = AttachPassiveAdaptation(scenario, 933202, "alpha-effect");
        Assert.Equal(5, scenario.Host.GetCurrentAttack());
        Assert.True(scenario.Host.HasKeyword(Keywords.Apex.Name));

        Assert.True(scenario.Game.Board.DestroyAttachedAdaptations(scenario.Host));

        Assert.Empty(scenario.Host.GetAttachedCards());
        Assert.Equal(CardZones.Tarpits, alpha.GetCurrentZoneName());
        Assert.Null(scenario.Game.Board.GetController(alpha));
        Assert.Equal(3, scenario.Host.GetCurrentAttack());
        Assert.False(scenario.Host.HasKeyword(Keywords.Apex.Name));
    }
    private static Scenario ReadyScenario(int seed, int activeBiomass = 10)
    {
        PlayerState first = new PlayerState(CreateDeck(seed));
        PlayerState second = new PlayerState(CreateDeck(seed + 100));
        GameInstance game = new GameInstance(first, second, new CardInstanceIDGenerator());
        Assert.True(GameTestSetup.StartAndKeepOpeningHands(game, first, second));
        GameTestSetup.AdvanceEmptyTurns(game, 2);

        PlayerState active = game.GetActivePlayer()!;
        PlayerState opponent = active == first ? second : first;
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Main, game.GetCurrentPhase);
        Assert.True(active.AddBiomass(activeBiomass));
        Assert.True(opponent.AddBiomass(10));

        CardInstance host = CreateDinosaur(seed + 200);
        Assert.True(game.Board.AddCardToBoard(active, host, BiomeType.Tundra, game.GetTurnCount - 1));
        CardInstance adaptation = CreateAdaptation(seed + 201);
        PutInHand(active, adaptation);

        return new Scenario(game, active, opponent, host, adaptation);
    }
    private static CardInstance AddEnemyHost(Scenario scenario, long instanceId)
    {
        CardInstance host = CreateDinosaur(instanceId);
        Assert.True(scenario.Game.Board.AddCardToBoard(scenario.Opponent, host, BiomeType.Tundra, scenario.Game.GetTurnCount));
        return host;
    }
    private static CardInstance AddSwarmToHand(Scenario scenario, string abilityKey)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        EffectCardData data = new EffectCardData("Swarm test Adaptation", TestCardIDs.FromInt((int)id), 3, -1, CardType.Adaptation)
        {
            Traits = new[] { Traits.Swarm },
            AbilityKeys = new[] { abilityKey }
        };
        CardInstance adaptation = new CardInstance(data, id);
        PutInHand(scenario.Active, adaptation);
        return adaptation;
    }
    private static CardInstance CreateDinosaur(long instanceId, params string[] traits)
    {
        DinoCardData data = new DinoCardData("Adaptation Host", TestCardIDs.FromInt((int)instanceId), 0, 5, 3, 2, 2, -1, "adaptation-host", (int)TribeType.Tyrannosaurs, new List<string>(traits), new List<KeywordType>());
        return new CardInstance(data, instanceId);
    }
    private static CardInstance AttachPassiveAdaptation(Scenario scenario, long instanceId, string abilityKey, CardInstance? host = null)
    {
        EffectCardData data = new EffectCardData($"Passive Adaptation {instanceId}", TestCardIDs.FromInt((int)instanceId), 3, -1, CardType.Adaptation)
        {
            AbilityKeys = new List<string> { abilityKey }
        };
        CardInstance adaptation = new CardInstance(data, instanceId);
        PutInHand(scenario.Active, adaptation);
        Assert.True(scenario.Game.Board.AttachAdaptation(scenario.Active, host ?? scenario.Host, adaptation));
        return adaptation;
    }
    private static CardInstance CreateAdaptation(long instanceId, bool isHatchling = false)
    {
        return CreateEffectCard(instanceId, CardType.Adaptation, 3, isHatchling);
    }
    private static CardInstance CreateEffectCard(long instanceId, CardType cardType, int cost, bool isHatchling = false)
    {
        EffectCardData data = new EffectCardData($"Adaptation test {instanceId}", TestCardIDs.FromInt((int)instanceId), cost, -1, cardType);
        return new CardInstance(data, instanceId, isHatchling);
    }
    private static CardInstance CreateEvasiveInstant(long instanceId)
    {
        EffectCardData data = new EffectCardData("Evasive Maneuver", TestCardIDs.FromInt((int)instanceId), 2, -1, CardType.Instant)
        {
            AbilityKeys = new List<string> { "evasive-maneuver-effect" }
        };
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
            DinoCardData data = new DinoCardData($"Adaptation setup dinosaur {index}", TestCardIDs.FromInt((int)instanceId), 0, 1, 0, 0, 1, -1, "adaptation-setup-dinosaur", (int)TribeType.Tyrannosaurs, new List<string>(), new List<KeywordType>());
            Assert.True(deck.Push(new CardInstance(data, instanceId)));
        }
        return deck;
    }
    private static void AssertRejectedWithoutChanges(Scenario scenario, PlayerState caller, CardInstance adaptation, CardInstance host)
    {
        int biomassBefore = caller.GetCurrentBiomass();
        string adaptationZoneBefore = adaptation.GetCurrentZoneName();
        bool handContainsBefore = caller.Hand.Contains(adaptation);
        int handCountBefore = caller.Hand.Size();
        int attachmentCountBefore = host.GetAttachedCards().Count;
        bool pendingBefore = scenario.Game.HasPendingEffects();
        bool responseOpenBefore = scenario.Game.IsResponseWindowOpen();
        PlayerState? priorityBefore = scenario.Game.GetPriorityPlayer();

        Assert.False(scenario.Game.PlayAdaptation(caller, adaptation, host));

        Assert.Equal(biomassBefore, caller.GetCurrentBiomass());
        Assert.Equal(adaptationZoneBefore, adaptation.GetCurrentZoneName());
        Assert.Equal(handCountBefore, caller.Hand.Size());
        Assert.Equal(handContainsBefore, caller.Hand.Contains(adaptation));
        Assert.Equal(attachmentCountBefore, host.GetAttachedCards().Count);
        Assert.DoesNotContain(adaptation, host.GetAttachedCards());
        Assert.Equal(pendingBefore, scenario.Game.HasPendingEffects());
        Assert.Equal(responseOpenBefore, scenario.Game.IsResponseWindowOpen());
        Assert.Same(priorityBefore, scenario.Game.GetPriorityPlayer());
    }
    private static void AssertRejectedEvasive(Scenario scenario, CardInstance evasive, CardInstance target, BiomeType destination)
    {
        int biomassBefore = scenario.Opponent.GetCurrentBiomass();
        string zoneBefore = evasive.GetCurrentZoneName();
        PlayerState? priorityBefore = scenario.Game.GetPriorityPlayer();
        int attachmentCountBefore = scenario.Host.GetAttachedCards().Count;

        Assert.False(scenario.Game.PlayMappedInstant(scenario.Opponent, evasive, target, selectedBiome: destination));

        Assert.Equal(biomassBefore, scenario.Opponent.GetCurrentBiomass());
        Assert.Equal(zoneBefore, evasive.GetCurrentZoneName());
        Assert.True(scenario.Opponent.Hand.Contains(evasive));
        Assert.Equal(CardZones.Stack, scenario.Adaptation.GetCurrentZoneName());
        Assert.Equal(attachmentCountBefore, scenario.Host.GetAttachedCards().Count);
        Assert.True(scenario.Game.HasPendingEffects());
        Assert.True(scenario.Game.IsResponseWindowOpen());
        Assert.Same(priorityBefore, scenario.Game.GetPriorityPlayer());
    }
    private static void ResolveCurrentEffect(Scenario scenario)
    {
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Active));
    }

    private sealed record Scenario(GameInstance Game, PlayerState Active, PlayerState Opponent, CardInstance Host, CardInstance Adaptation);

    private sealed class NoOpPendingEffect : PendingEffect
    {
        public NoOpPendingEffect(PlayerState controller)
            : base(null, controller)
        {
        }
        public override bool Resolve(GameInstance game) => true;
    }
}
