using Xunit;

public sealed class MappedReinforceTests
{
    [Fact]
    public void PlayMappedInstantRejectsNullTarget()
    {
        ReinforceScenario scenario = ReadyScenario();

        AssertRejected(
            scenario,
            null,
            scenario.Target.GetCurrentZoneName());
    }

    [Fact]
    public void PlayMappedInstantRejectsOffBoardTargetBeforePayment()
    {
        ReinforceScenario scenario = ReadyScenario();
        CardInstance target = CreateDinosaur(80101);

        AssertRejected(scenario, target, "deck");
    }

    [Fact]
    public void PlayMappedInstantRejectsTargetInHand()
    {
        ReinforceScenario scenario = ReadyScenario();
        CardInstance target = CreateDinosaur(80102);
        Assert.True(target.SendToHand());

        AssertRejected(scenario, target, CardZones.Hand);
    }

    [Fact]
    public void PlayMappedInstantRejectsTargetInTarpits()
    {
        ReinforceScenario scenario = ReadyScenario();
        CardInstance target = CreateDinosaur(80103);
        Assert.True(target.SendToTarpits());

        AssertRejected(scenario, target, CardZones.Tarpits);
    }

    [Fact]
    public void PlayMappedInstantRejectsTargetInExile()
    {
        ReinforceScenario scenario = ReadyScenario();
        CardInstance target = CreateDinosaur(80104);
        Assert.True(target.SendToExile());

        AssertRejected(scenario, target, "exile");
    }

    [Fact]
    public void PlayMappedInstantRejectsNonDinosaurTarget()
    {
        ReinforceScenario scenario = ReadyScenario();
        CardInstance target = CreatePlainInstant(80105);

        AssertRejected(scenario, target, "deck");
    }

    [Fact]
    public void PlayMappedInstantRejectsCamoEnemyTarget()
    {
        ReinforceScenario scenario = ReadyScenario(targetOpponent: true);
        Assert.True(scenario.Target.AddKeyword(Keywords.Camo.Name, 1));

        AssertRejected(
            scenario,
            scenario.Target,
            scenario.Target.GetCurrentZoneName());
    }

    [Fact]
    public void PlayMappedInstantRejectsInsufficientBiomass()
    {
        ReinforceScenario scenario = ReadyScenario(biomass: 0);

        AssertRejected(
            scenario,
            scenario.Target,
            scenario.Target.GetCurrentZoneName());
    }

    [Fact]
    public void PlayMappedInstantRejectsCardNotInHand()
    {
        ReinforceScenario scenario = ReadyScenario(putInstantInHand: false);

        AssertRejected(
            scenario,
            scenario.Target,
            scenario.Target.GetCurrentZoneName(),
            expectedCardZone: "deck",
            cardInHand: false);
    }

    [Fact]
    public void PlayMappedInstantRejectsWhenResponseWindowIsClosed()
    {
        ReinforceScenario scenario = ReadyScenario(openResponse: false);

        AssertRejected(
            scenario,
            scenario.Target,
            scenario.Target.GetCurrentZoneName(),
            responseWindowOpen: false);
    }

    [Fact]
    public void PlayMappedInstantRejectsWhenPlayerLacksPriority()
    {
        ReinforceScenario scenario = ReadyScenario();
        int biomassBefore = scenario.Active.GetCurrentBiomass();

        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Opponent,
            scenario.Instant,
            scenario.Target));
        Assert.True(scenario.Active.Hand.Contains(scenario.Instant));
        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.InPlay, scenario.Target.GetCurrentZoneName());
        Assert.True(scenario.Game.IsResponseWindowOpen());
        Assert.Same(scenario.Active, scenario.Game.GetPriorityPlayer());
    }

    [Fact]
    public void PlayMappedInstantRejectsDuringInactiveGame()
    {
        PlayerState first = new PlayerState(new Deck());
        PlayerState second = new PlayerState(new Deck());
        GameInstance game = new GameInstance(
            first,
            second,
            new CardInstanceIDGenerator());
        CardInstance instant = CreateMappedInstant(80106);
        CardInstance target = CreateDinosaur(80107);

        Assert.True(instant.SendToHand() && first.Hand.Push(instant));
        Assert.True(first.AddBiomass(2));
        Assert.True(game.Board.AddCardToBoard(second, target, BiomeType.Tundra));

        Assert.False(game.PlayMappedInstant(first, instant, target));
        Assert.True(first.Hand.Contains(instant));
        Assert.Equal(2, first.GetCurrentBiomass());
        Assert.Equal(CardZones.InPlay, target.GetCurrentZoneName());
        Assert.False(game.IsResponseWindowOpen());
    }

    [Fact]
    public void PlayMappedInstantRejectsNonInstantCard()
    {
        ReinforceScenario scenario = ReadyScenario(putInstantInHand: false);
        CardInstance dinosaur = CreateDinosaur(80108);
        Assert.True(dinosaur.SendToHand() && scenario.Active.Hand.Push(dinosaur));

        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Active,
            dinosaur,
            scenario.Target));
        Assert.True(scenario.Active.Hand.Contains(dinosaur));
        Assert.Equal(scenario.InitialBiomass, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.InPlay, scenario.Target.GetCurrentZoneName());
        Assert.True(scenario.Game.IsResponseWindowOpen());
    }

    [Fact]
    public void MappedReinforceCanPlayAndResolve()
    {
        ReinforceScenario scenario = ReadyScenario();
        Assert.True(scenario.Target.ApplyArmorDamage(1));

        Resolve(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.Equal(2, scenario.Target.GetCurrentDefense());
        Assert.False(scenario.Game.IsResponseWindowOpen());
    }

    [Fact]
    public void MappedReinforceMovesToStackBeforeResolution()
    {
        ReinforceScenario scenario = ReadyScenario();
        Assert.True(scenario.Target.ApplyArmorDamage(1));

        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));

        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());
        Assert.True(scenario.Game.HasPendingEffects());
        Assert.True(scenario.Game.IsResponseWindowOpen());
        Assert.Equal(1, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void MappedReinforceMovesToTarpitsAfterResolution()
    {
        ReinforceScenario scenario = ReadyScenario();

        Resolve(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.True(scenario.Active.Tarpits.Contains(scenario.Instant));
        Assert.False(scenario.Game.HasPendingEffects());
    }

    [Fact]
    public void MappedReinforceSpendsExactlyItsPrintedCost()
    {
        ReinforceScenario scenario = ReadyScenario(biomass: 5);
        Assert.Equal(5, scenario.Active.GetCurrentBiomass());

        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        Assert.Equal(3, scenario.Active.GetCurrentBiomass());

        ResolveAfterPlay(scenario);
        Assert.Equal(3, scenario.Active.GetCurrentBiomass());
    }

    [Fact]
    public void MappedReinforceRepairsExactlyTwoDefense()
    {
        ReinforceScenario scenario = ReadyScenario();
        Assert.True(scenario.Target.ApplyArmorDamage(2));
        Assert.Equal(0, scenario.Target.GetCurrentDefense());

        Resolve(scenario);

        Assert.Equal(2, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void MappedReinforceDoesNotChangeHealth()
    {
        ReinforceScenario scenario = ReadyScenario();
        Assert.True(scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-2, false));
        int healthBefore = scenario.Target.GetCurrentHealth();

        Resolve(scenario);

        Assert.Equal(healthBefore, scenario.Target.GetCurrentHealth());
    }

    [Fact]
    public void MappedReinforceDoesNotRemoveCounters()
    {
        ReinforceScenario scenario = ReadyScenario();
        Assert.True(scenario.Target.AddCounter("poison", 1));
        Assert.True(scenario.Target.AddCounter("bleed", 1));

        Resolve(scenario);

        Assert.True(scenario.Target.HasCounter("poison"));
        Assert.True(scenario.Target.HasCounter("bleed"));
    }

    [Fact]
    public void MappedReinforceDoesNotChangeTargetZone()
    {
        ReinforceScenario scenario = ReadyScenario();

        Resolve(scenario);

        Assert.Equal(CardZones.InPlay, scenario.Target.GetCurrentZoneName());
        Assert.Contains(scenario.Target, scenario.Game.Board.GetCardsInPlay());
    }

    [Fact]
    public void MappedReinforceCannotResolveTwice()
    {
        ReinforceScenario scenario = ReadyScenario();
        Assert.True(scenario.Target.ApplyArmorDamage(1));

        Resolve(scenario);

        Assert.False(scenario.Game.PassPriority(scenario.Active));
        Assert.Equal(2, scenario.Target.GetCurrentDefense());
        Assert.False(scenario.Game.HasPendingEffects());
    }

    [Fact]
    public void MappedReinforceClosesResponseWindowAfterResolution()
    {
        ReinforceScenario scenario = ReadyScenario();

        Resolve(scenario);

        Assert.False(scenario.Game.IsResponseWindowOpen());
        Assert.Null(scenario.Game.GetPriorityPlayer());
    }

    [Fact]
    public void ReinforceDoesNothingIfTargetLeavesPlayBeforeResolution()
    {
        ReinforceScenario scenario = ReadyScenario(targetOpponent: true);
        Assert.True(scenario.Target.ApplyArmorDamage(1));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        Assert.True(scenario.Game.Board.SendCardToTarpits(scenario.Target));
        int defenseAfterLeavingPlay = scenario.Target.GetCurrentDefense();

        ResolveAfterPlay(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Target.GetCurrentZoneName());
        Assert.Equal(defenseAfterLeavingPlay, scenario.Target.GetCurrentDefense());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }

    [Fact]
    public void ReinforceStillLeavesStackAfterTargetBecomesIllegal()
    {
        ReinforceScenario scenario = ReadyScenario(targetOpponent: true);
        Assert.True(scenario.Target.ApplyArmorDamage(1));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        Assert.True(scenario.Game.Board.SendCardToTarpits(scenario.Target));

        ResolveAfterPlay(scenario);

        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.False(scenario.Game.HasPendingEffects());
        Assert.False(scenario.Game.IsResponseWindowOpen());
    }

    [Fact]
    public void ReinforceDoesNothingIfTargetBecomesCamoBeforeResolution()
    {
        ReinforceScenario scenario = ReadyScenario(targetOpponent: true);
        Assert.True(scenario.Target.ApplyArmorDamage(1));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        Assert.True(scenario.Target.AddKeyword(Keywords.Camo.Name, 1));

        ResolveAfterPlay(scenario);

        Assert.Equal(1, scenario.Target.GetCurrentDefense());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
    }

    [Fact]
    public void ReinforceDoesNotRepairADeadTarget()
    {
        ReinforceScenario scenario = ReadyScenario();

        Assert.True(scenario.Target.ApplyArmorDamage(1));
        Assert.True(
            scenario.Target.ModifyCurrentHealthWithoutDeathResolution(-5, false));

        Assert.Equal(0, scenario.Target.GetCurrentHealth());

        int biomassBefore = scenario.Active.GetCurrentBiomass();

        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));

        Assert.Equal(1, scenario.Target.GetCurrentDefense());
        Assert.True(scenario.Active.Hand.Contains(scenario.Instant));
        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
        Assert.True(scenario.Game.IsResponseWindowOpen());
    }

    [Fact]
    public void ReinforceDoesNotRepairAnExiledTarget()
    {
        ReinforceScenario scenario = ReadyScenario();
        Assert.True(scenario.Target.ApplyArmorDamage(1));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        Assert.True(scenario.Game.Board.RemoveCardFromBoard(scenario.Target));
        Assert.True(scenario.Target.SendToExile());

        ResolveAfterPlay(scenario);

        Assert.Equal("exile", scenario.Target.GetCurrentZoneName());
        Assert.Equal(2, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void ReinforceResolutionDoesNotRefundItsCost()
    {
        ReinforceScenario scenario = ReadyScenario(biomass: 3);
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        Assert.Equal(1, scenario.Active.GetCurrentBiomass());

        ResolveAfterPlay(scenario);

        Assert.Equal(1, scenario.Active.GetCurrentBiomass());
    }

    [Fact]
    public void MappedReinforceCapsAtMaximumDefense()
    {
        ReinforceScenario scenario = ReadyScenario();
        Assert.True(scenario.Target.ApplyArmorDamage(1));

        Resolve(scenario);

        Assert.Equal(2, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void MappedReinforceRestoresArmorDamage()
    {
        ReinforceScenario scenario = ReadyScenario();
        Assert.True(scenario.Target.ApplyArmorDamage(2));

        Resolve(scenario);

        Assert.Equal(2, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void MappedReinforcePreservesNormalDefensePenalties()
    {
        ReinforceScenario scenario = ReadyScenario();
        Assert.True(scenario.Target.ModifyCurrentDefense(-1, false));
        Assert.True(scenario.Target.ApplyArmorDamage(1));
        Assert.Equal(0, scenario.Target.GetCurrentDefense());

        Resolve(scenario);

        Assert.Equal(1, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void MappedReinforceRejectsInvalidTargetState()
    {
        ReinforceScenario scenario = ReadyScenario();
        scenario.Game.Board.RemoveController(scenario.Target);
        int biomassBefore = scenario.Active.GetCurrentBiomass();

        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        Assert.True(scenario.Active.Hand.Contains(scenario.Instant));
        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
        Assert.Equal(CardZones.InPlay, scenario.Target.GetCurrentZoneName());
        Assert.True(scenario.Game.IsResponseWindowOpen());
    }

    [Fact]
    public void MappedReinforceDoesNotReduceDefenseBelowZero()
    {
        ReinforceScenario scenario = ReadyScenario();
        Assert.True(scenario.Target.ApplyArmorDamage(2));
        Assert.Equal(0, scenario.Target.GetCurrentDefense());

        Resolve(scenario);

        Assert.True(scenario.Target.GetCurrentDefense() >= 0);
        Assert.Equal(2, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void MappedReinforcePassesPriorityToOpponent()
    {
        ReinforceScenario scenario = ReadyScenario();

        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        Assert.Same(scenario.Opponent, scenario.Game.GetPriorityPlayer());
    }

    [Fact]
    public void MappedReinforceRequiresTwoPassesToResolve()
    {
        ReinforceScenario scenario = ReadyScenario();
        Assert.True(scenario.Target.ApplyArmorDamage(1));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));

        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());
        Assert.Equal(1, scenario.Target.GetCurrentDefense());
        Assert.True(scenario.Game.PassPriority(scenario.Active));
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.Equal(2, scenario.Target.GetCurrentDefense());
    }

    [Fact]
    public void MappedReinforceCannotBePlayedByOpponentWithoutPriority()
    {
        ReinforceScenario scenario = ReadyScenario();
        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Opponent,
            scenario.Instant,
            scenario.Target));
        Assert.True(scenario.Active.Hand.Contains(scenario.Instant));
        Assert.Same(scenario.Active, scenario.Game.GetPriorityPlayer());
    }

    [Fact]
    public void MappedReinforceResolutionUsesLifoOrder()
    {
        ReinforceScenario scenario = ReadyScenario();
        CardInstance secondTarget = CreateDinosaur(80109);
        Assert.True(scenario.Game.Board.AddCardToBoard(
            scenario.Active,
            secondTarget,
            BiomeType.Tundra));
        Assert.True(scenario.Target.ApplyArmorDamage(1));
        Assert.True(secondTarget.ApplyArmorDamage(1));
        CardInstance secondInstant = CreateMappedInstant(80110);
        Assert.True(secondInstant.SendToHand() && scenario.Active.Hand.Push(secondInstant));

        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            secondInstant,
            secondTarget));
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Active));

        Assert.Equal(1, scenario.Target.GetCurrentDefense());
        Assert.Equal(2, secondTarget.GetCurrentDefense());
        Assert.True(scenario.Game.HasPendingEffects());
        Assert.Same(scenario.Active, scenario.Game.GetPriorityPlayer());

        Assert.True(scenario.Game.PassPriority(scenario.Active));
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.Equal(2, scenario.Target.GetCurrentDefense());
        Assert.False(scenario.Game.HasPendingEffects());
    }

    [Fact]
    public void MappedReinforceCannotBeAddedAfterResponseWindowCloses()
    {
        ReinforceScenario scenario = ReadyScenario();
        Resolve(scenario);

        CardInstance laterInstant = CreateMappedInstant(80111);
        Assert.True(laterInstant.SendToHand() && scenario.Active.Hand.Push(laterInstant));
        int biomassBefore = scenario.Active.GetCurrentBiomass();
        Assert.False(scenario.Game.PlayMappedInstant(
            scenario.Active,
            laterInstant,
            scenario.Target));
        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
        Assert.True(scenario.Active.Hand.Contains(laterInstant));
    }

    [Fact]
    public async Task ConcurrentMappedReinforcePlayAcceptsAtMostOneAttempt()
    {
        ReinforceScenario scenario = ReadyScenario(biomass: 10);

        Task<bool>[] attempts = Enumerable.Range(0, 32)
            .Select(_ => Task.Run(() => scenario.Game.PlayMappedInstant(
                scenario.Active,
                scenario.Instant,
                scenario.Target)))
            .ToArray();
        bool[] results = await Task.WhenAll(attempts);

        Assert.True(results.Count(result => result) <= 1);
        Assert.True(scenario.Game.HasPendingEffects());
        Assert.Equal(CardZones.Stack, scenario.Instant.GetCurrentZoneName());
        Assert.Equal(8, scenario.Active.GetCurrentBiomass());
        Assert.DoesNotContain(scenario.Instant, scenario.Active.Hand.GetCards());
    }

    [Fact]
    public async Task ConcurrentMappedReinforceResolutionOccursAtMostOnce()
    {
        ReinforceScenario scenario = ReadyScenario();
        Assert.True(scenario.Target.ApplyArmorDamage(1));
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));

        bool[] finalPasses = await Task.WhenAll(
            Task.Run(() => scenario.Game.PassPriority(scenario.Active)),
            Task.Run(() => scenario.Game.PassPriority(scenario.Active)));

        Assert.True(finalPasses.Count(result => result) <= 1);
        Assert.Equal(2, scenario.Target.GetCurrentDefense());
        Assert.Equal(CardZones.Tarpits, scenario.Instant.GetCurrentZoneName());
        Assert.False(scenario.Game.HasPendingEffects());
    }

    [Fact]
    public void CatalogMappedReinforceCreatesCorrectAbilityKey()
    {
        Guid cardID = TestCardIDs.FromInt(80200);
        CardAbilityRegistry registry = new CardAbilityRegistry(
            new[] { "reinforce-effect" },
            new[] { Mapping(cardID, "reinforce-effect") });
        CardCatalog catalog = new CardCatalog(
            new[] { InstantDefinition(cardID) },
            registry);

        Assert.True(catalog.TryGetAbilities(cardID, out IReadOnlyList<string> abilities));
        Assert.Equal(new[] { "reinforce-effect" }, abilities);
    }

    [Fact]
    public void CatalogMissingAbilityMappingCannotCreateEffect()
    {
        Guid cardID = TestCardIDs.FromInt(80201);
        CardCatalog catalog = new CardCatalog(new[] { InstantDefinition(cardID) });
        CardInstance card = CardFactory.Create(
            catalog.GetDefinition(cardID)!,
            80201,
            cardID);
        CardAbilityEffectFactory factory = BuiltInInstantEffectRegistry.Create();

        Assert.False(factory.TryCreate(
            card,
            new PlayerState(new Deck()),
            CreateDinosaur(80202),
            out InstantEffect? effect));
        Assert.Null(effect);
    }

    [Fact]
    public void CatalogUnknownAbilityKeyCannotCreateEffect()
    {
        Guid cardID = TestCardIDs.FromInt(80203);
        CardAbilityRegistry registry = new CardAbilityRegistry(
            new[] { "unknown-effect" },
            new[] { Mapping(cardID, "unknown-effect") });
        CardCatalog catalog = new CardCatalog(
            new[] { InstantDefinition(cardID) },
            registry);
        Assert.True(catalog.TryGetAbilities(cardID, out IReadOnlyList<string> keys));
        CardInstance card = CardFactory.Create(
            catalog.GetDefinition(cardID)!,
            80203,
            cardID,
            abilityKeys: keys);

        Assert.False(BuiltInInstantEffectRegistry.Create().TryCreate(
            card,
            new PlayerState(new Deck()),
            CreateDinosaur(80204),
            out InstantEffect? effect));
        Assert.Null(effect);
    }

    [Fact]
    public void CatalogAbilityKeyRemainsStableForSameGuid()
    {
        Guid cardID = TestCardIDs.FromInt(80205);
        CardCatalog catalog = CatalogWithReinforce(cardID);

        Assert.True(catalog.TryGetAbilities(cardID, out IReadOnlyList<string> first));
        Assert.True(catalog.TryGetAbilities(cardID, out IReadOnlyList<string> second));
        Assert.Equal(first, second);
    }

    [Fact]
    public void CatalogAbilityKeyChangesRequireExplicitRegistration()
    {
        Guid cardID = TestCardIDs.FromInt(80206);
        CardCatalog withoutMapping = new CardCatalog(new[] { InstantDefinition(cardID) });
        CardCatalog withMapping = CatalogWithReinforce(cardID);

        Assert.False(withoutMapping.TryGetAbilities(cardID, out IReadOnlyList<string> missing));
        Assert.Empty(missing);
        Assert.True(withMapping.TryGetAbilities(cardID, out IReadOnlyList<string> registered));
        Assert.Equal(new[] { "reinforce-effect" }, registered);
    }

    [Fact]
    public void CatalogMappedInstantCanPlayThroughGameInstance()
    {
        ReinforceScenario scenario = ReadyScenario();
        Guid cardID = TestCardIDs.FromInt(80207);
        CardCatalog catalog = CatalogWithReinforce(cardID);
        Assert.True(catalog.TryGetAbilities(cardID, out IReadOnlyList<string> keys));
        CardInstance mappedCard = CardFactory.Create(
            catalog.GetDefinition(cardID)!,
            80207,
            cardID,
            abilityKeys: keys);
        Assert.True(mappedCard.SendToHand() && scenario.Active.Hand.Push(mappedCard));

        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            mappedCard,
            scenario.Target));
        Assert.Equal(CardZones.Stack, mappedCard.GetCurrentZoneName());
    }

    private static void AssertRejected(
        ReinforceScenario scenario,
        CardInstance? attemptedTarget,
        string targetZone,
        string expectedCardZone = CardZones.Hand,
        bool cardInHand = true,
        bool responseWindowOpen = true)
    {
        int biomassBefore = scenario.Active.GetCurrentBiomass();
        bool played = scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            attemptedTarget);

        Assert.False(played);
        Assert.Equal(cardInHand, scenario.Active.Hand.Contains(scenario.Instant));
        Assert.Equal(expectedCardZone, scenario.Instant.GetCurrentZoneName());
        Assert.Equal(biomassBefore, scenario.Active.GetCurrentBiomass());
        Assert.Equal(targetZone, attemptedTarget?.GetCurrentZoneName() ?? targetZone);
        Assert.Equal(CardZones.InPlay, scenario.Target.GetCurrentZoneName());
        Assert.Equal(responseWindowOpen, scenario.Game.IsResponseWindowOpen());
    }

    private static void Resolve(ReinforceScenario scenario)
    {
        Assert.True(scenario.Game.PlayMappedInstant(
            scenario.Active,
            scenario.Instant,
            scenario.Target));
        ResolveAfterPlay(scenario);
    }

    private static void ResolveAfterPlay(ReinforceScenario scenario)
    {
        Assert.True(scenario.Game.PassPriority(scenario.Opponent));
        Assert.True(scenario.Game.PassPriority(scenario.Active));
    }

    private static ReinforceScenario ReadyScenario(
        bool targetOpponent = false,
        int biomass = 5,
        bool openResponse = true,
        bool putInstantInHand = true)
    {
        GameInstance game = CreateStartedGame(
            out PlayerState active,
            out PlayerState opponent);
        AdvanceToMain(game);

        CardInstance target = CreateDinosaur(80001);
        PlayerState targetOwner = targetOpponent ? opponent : active;
        Assert.True(game.Board.AddCardToBoard(
            targetOwner,
            target,
            BiomeType.Tundra));

        CardInstance instant = CreateMappedInstant(80002);
        if (putInstantInHand)
        {
            Assert.True(instant.SendToHand() && active.Hand.Push(instant));
        }
        if (biomass > 0)
        {
            Assert.True(active.AddBiomass(biomass));
        }
        if (openResponse)
        {
            Assert.True(game.OpenResponseWindow(active));
        }

        return new ReinforceScenario(
            game,
            active,
            opponent,
            instant,
            target,
            biomass);
    }

    private static GameInstance CreateStartedGame(
        out PlayerState active,
        out PlayerState opponent)
    {
        PlayerState first = new PlayerState(CreateDeck(81000));
        PlayerState second = new PlayerState(CreateDeck(82000));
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

    private static Deck CreateDeck(int firstInstanceID)
    {
        Deck deck = new Deck();
        for (int index = 0; index < 60; index++)
        {
            int instanceID = firstInstanceID + index;
            Assert.True(deck.Push(CreateDinosaur(instanceID)));
        }
        return deck;
    }

    private static CardInstance CreateMappedInstant(long instanceID)
    {
        return CreateInstantWithKeys(instanceID, "reinforce-effect");
    }

    private static CardInstance CreateInstantWithKeys(
        long instanceID,
        params string[] keys)
    {
        EffectCardData data = new EffectCardData(
            "Mapped Reinforce",
            TestCardIDs.FromInt((int)instanceID),
            2,
            -1,
            CardType.Instant)
        {
            AbilityKeys = keys.ToList().AsReadOnly()
        };
        return new CardInstance(data, instanceID);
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

    private static CardInstance CreateDinosaur(long instanceID)
    {
        DinoCardData data = new DinoCardData(
            "Mapped Target",
            TestCardIDs.FromInt((int)instanceID),
            1,
            5,
            3,
            2,
            2,
            -1,
            "mapped-target",
            (int)TribeType.Tyrannosaurs,
            new List<string>(),
            new List<KeywordType>());
        return new CardInstance(data, instanceID);
    }

    private static DatabaseCardDefinition InstantDefinition(Guid cardID)
    {
        return new DatabaseCardDefinition
        {
            CardID = cardID,
            Slug = "mapped-reinforce",
            Name = "Mapped Reinforce",
            CardType = "instant",
            BiomassCost = 2
        };
    }

    private static CardCatalog CatalogWithReinforce(Guid cardID)
    {
        CardAbilityRegistry registry = new CardAbilityRegistry(
            new[] { "reinforce-effect" },
            new[] { Mapping(cardID, "reinforce-effect") });
        return new CardCatalog(new[] { InstantDefinition(cardID) }, registry);
    }

    private static CardAbilityMapping Mapping(Guid cardID, params string[] keys)
    {
        return new CardAbilityMapping
        {
            CardID = cardID,
            AbilityKeys = keys
        };
    }

    private sealed record ReinforceScenario(
        GameInstance Game,
        PlayerState Active,
        PlayerState Opponent,
        CardInstance Instant,
        CardInstance Target,
        int InitialBiomass);
}
