using Xunit;

public sealed class DinosaurCombatDeclarationTests
{
    [Fact]
    public void ApatosaurusAttackOpensPriorityBeforeBlockersAndDamagesEnemiesInItsDeclarationBiome()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game, active, BiomeType.Tundra, new[] { "apatosaurus-effect" }, new[] { Keywords.Haste });
        CardInstance ally = AddDinosaur(game, active, BiomeType.Tundra, Array.Empty<string>());
        CardInstance blocker = AddDinosaur(game, defender, BiomeType.Tundra, Array.Empty<string>());
        CardInstance lethalTarget = AddDinosaur(game, defender, BiomeType.Tundra, Array.Empty<string>(), health: 1);
        CardInstance otherBiome = AddDinosaur(game, defender, BiomeType.Plains, Array.Empty<string>());
        Assert.False(blocker.IsTapped());

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        Assert.Same(active, game.GetPriorityPlayer());
        Assert.Equal(5, blocker.GetCurrentHealth());
        Assert.False(game.DeclareBlocker(defender, attacker, blocker));
        Assert.True(game.Board.SendCardToTarpits(attacker));
        BeachedTestFixtures.ResolveTopEffect(game);

        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.Equal(4, blocker.GetCurrentHealth());
        Assert.Contains(lethalTarget, defender.Tarpits.GetCards());
        Assert.Equal(5, ally.GetCurrentHealth());
        Assert.Equal(5, otherBiome.GetCurrentHealth());
        Assert.True(game.FinishBlockerDeclaration());
    }
    [Theory]
    [InlineData(3, 3)]
    [InlineData(4, 2)]
    public void DefenderTriggersResolveBeforeTylosaurusWeakensBothBlockersOnce(int attackerSize, int spikedDamage)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game, active, BiomeType.Tundra, new[] { "tylosaurus-effect" }, new[] { Keywords.Haste, Keywords.Fearsome }, health: 8, size: attackerSize);
        Assert.True(attacker.AddTrait(Traits.Flying));
        CardInstance firstBlocker = AddDinosaur(game, defender, BiomeType.Tundra, new[] { "amargasaurus-effect" }, new[] { Keywords.Reach });
        CardInstance secondBlocker = AddDinosaur(game, defender, BiomeType.Tundra, new[] { "kentrosaurus-effect", "sauropelta-effect" }, new[] { Keywords.Reach, Keywords.Spiked });
        Assert.False(firstBlocker.IsTapped());
        Assert.False(secondBlocker.IsTapped());

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.DeclareBlocker(defender, attacker, firstBlocker));
        Assert.False(game.FinishBlockerDeclaration());
        Assert.False(game.IsResponseWindowOpen());
        Assert.Equal(2, game.CombatState.PendingBlockDeclarationEffects.Count);
        Assert.True(game.DeclareBlocker(defender, attacker, secondBlocker));
        Assert.Equal(8, attacker.GetCurrentHealth());

        Assert.True(game.FinishBlockerDeclaration());
        Assert.Same(active, game.GetPriorityPlayer());
        Assert.Empty(game.CombatState.PendingBlockDeclarationEffects);
        Assert.False(game.ResolveCombat());

        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.Equal(8 - spikedDamage, attacker.GetCurrentHealth());
        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.True(attacker.HasCounter(Counters.Bleed.Name));
        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.Equal(6 - spikedDamage, attacker.GetCurrentHealth());
        Assert.Equal(3, firstBlocker.GetCurrentAttack());
        Assert.Equal(3, secondBlocker.GetCurrentAttack());
        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.Equal(1, firstBlocker.GetCurrentAttack());
        Assert.Equal(1, secondBlocker.GetCurrentAttack());
        Assert.False(game.ResolveCombat());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
    }
    [Theory]
    [InlineData("deinosuchus-effect", 5, Traits.Herbivore)]
    [InlineData("deinosuchus-effect", 6, Traits.Aquatic)]
    [InlineData("fasolasuchus-effect", 6, Traits.Omnivore)]
    public void NonqualifyingBlockerDoesNotQueueAttackBonus(string abilityKey, int blockerSize, string blockerTrait)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game, active, BiomeType.Wetlands, new[] { abilityKey }, new[] { Keywords.Haste, Keywords.Amphibious });
        CardInstance blocker = AddDinosaur(game, defender, BiomeType.Wetlands, Array.Empty<string>(), size: blockerSize);
        Assert.True(blocker.AddTrait(blockerTrait));
        Assert.False(blocker.IsTapped());

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.DeclareBlocker(defender, attacker, blocker));
        Assert.Empty(game.CombatState.PendingBlockDeclarationEffects);
        Assert.True(game.FinishBlockerDeclaration());
        Assert.True(game.IsResponseWindowOpen());
        Assert.False(game.HasPendingEffects());
        Assert.Same(active, game.GetPriorityPlayer());
        Assert.Equal(3, attacker.GetCurrentAttack());
    }
    [Theory]
    [InlineData("deinosuchus-effect", 6, Traits.Carnivore)]
    [InlineData("fasolasuchus-effect", 2, Traits.Herbivore)]
    public void LaterQualifyingBlockersQueueOneAttackBonusThatLastsThroughCleanup(string abilityKey, int qualifyingSize, string qualifyingTrait)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game, active, BiomeType.Wetlands, new[] { abilityKey }, new[] { Keywords.Haste, Keywords.Fearsome }, health: 8);
        CardInstance firstBlocker = AddDinosaur(game, defender, BiomeType.Wetlands, Array.Empty<string>());
        CardInstance secondBlocker = AddDinosaur(game, defender, BiomeType.Wetlands, Array.Empty<string>(), size: qualifyingSize);
        CardInstance thirdBlocker = AddDinosaur(game, defender, BiomeType.Wetlands, Array.Empty<string>(), size: qualifyingSize);
        Assert.True(secondBlocker.AddTrait(qualifyingTrait));
        Assert.True(thirdBlocker.AddTrait(qualifyingTrait));
        Assert.False(firstBlocker.IsTapped());
        Assert.False(secondBlocker.IsTapped());
        Assert.False(thirdBlocker.IsTapped());

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.DeclareBlocker(defender, attacker, firstBlocker));
        Assert.Empty(game.CombatState.PendingBlockDeclarationEffects);
        Assert.True(game.DeclareBlocker(defender, attacker, secondBlocker));
        Assert.Single(game.CombatState.PendingBlockDeclarationEffects);
        Assert.True(game.DeclareBlocker(defender, attacker, thirdBlocker));
        Assert.Single(game.CombatState.PendingBlockDeclarationEffects);
        Assert.False(game.IsResponseWindowOpen());
        Assert.Equal(3, attacker.GetCurrentAttack());

        Assert.True(game.FinishBlockerDeclaration());
        Assert.False(game.ResolveCombat());
        BeachedTestFixtures.ResolveTopEffect(game);
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.Equal(5, attacker.GetCurrentAttack());

        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        Assert.Empty(game.CombatState.TriggeredBlockAbilities);
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Cleanup, game.GetCurrentPhase);
        Assert.Equal(5, attacker.GetCurrentAttack());
        Assert.True(game.AdvancePhase());
        Assert.Equal(3, attacker.GetCurrentAttack());
    }
    [Theory]
    [InlineData(BiomeType.Wetlands, 5, true)]
    [InlineData(BiomeType.Wetlands, 4, false)]
    [InlineData(BiomeType.Plains, 5, false)]
    public void IchthyosaurusWeakensLargerAttackersInWetlandsUntilCombatEnds(BiomeType biome, int attackerSize, bool triggers)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game, active, biome, Array.Empty<string>(), new[] { Keywords.Haste }, size: attackerSize);
        CardInstance ichthyosaurus = AddDinosaur(game, defender, biome, new[] { "ichthyosaurus-effect" }, new[] { Keywords.Haste, Keywords.Amphibious }, size: 4);
        Assert.True(ichthyosaurus.AddTrait(Traits.Aquatic));
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.DeclareBlocker(defender, attacker, ichthyosaurus));
        Assert.Equal(3, attacker.GetCurrentAttack());
        Assert.True(game.FinishBlockerDeclaration());
        Assert.Equal(triggers, game.HasPendingEffects());
        int expectedDamage = 1;
        if (triggers)
        {
            BeachedTestFixtures.ResolveTopEffect(game);
            Assert.Equal(2, attacker.GetCurrentAttack());
            expectedDamage = 0;
        }

        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
        Assert.Equal(5 - expectedDamage, ichthyosaurus.GetCurrentHealth());
        Assert.True(game.AdvancePhase());
        Assert.Equal(3, attacker.GetCurrentAttack());
    }
    [Fact]
    public void StethacanthusEffectResolvesWhenItsTargetLeavesPlay()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game, active, BiomeType.Plains, Array.Empty<string>(), new[] { Keywords.Haste }, size: 5);
        CardInstance blocker = AddDinosaur(game, defender, BiomeType.Plains, new[] { "stethacanthus-effect" }, new[] { Keywords.Haste });

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ProposeBlock(defender, attacker, blocker));
        Assert.True(game.CommitProposedBlocks(defender));
        Assert.True(game.HasPendingEffects());
        Assert.True(game.Board.SendCardToTarpits(attacker));

        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.False(game.HasPendingEffects());
        Assert.Equal(3, attacker.GetCurrentAttack());
        Assert.Equal(5, attacker.GetCurrentHealth());
        Assert.Contains(attacker, active.Tarpits.GetCards());
    }
    [Theory]
    [InlineData(4, 1, 1, 3)]
    [InlineData(5, -1, 2, 1)]
    public void StethacanthusChecksSizeAtDeclarationAndWeakensThroughTurnEnd(int declaredSize, int sizeChange, int expectedEffectCount, int expectedAttack)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game, active, BiomeType.Plains, Array.Empty<string>(), new[] { Keywords.Haste }, health: 8, size: declaredSize);
        CardInstance blocker = AddDinosaur(game, defender, BiomeType.Plains, new[] { "stethacanthus-effect" }, new[] { Keywords.Haste, Keywords.Spiked });

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ProposeBlock(defender, attacker, blocker));
        Assert.True(game.CommitProposedBlocks(defender));
        Assert.Equal(expectedEffectCount, game.GetPendingEffectViews().Count);
        Assert.Equal(3, attacker.GetCurrentAttack());
        Assert.True(attacker.ModifyCurrentSize(sizeChange));

        while (game.HasPendingEffects())
        {
            BeachedTestFixtures.ResolveTopEffect(game);
        }

        Assert.Equal(6, attacker.GetCurrentHealth());
        Assert.Equal(expectedAttack, attacker.GetCurrentAttack());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Cleanup, game.GetCurrentPhase);
        Assert.Equal(expectedAttack, attacker.GetCurrentAttack());
        Assert.True(game.AdvancePhase());
        Assert.Equal(3, attacker.GetCurrentAttack());
    }
    [Fact]
    public void TenontosaurusPaysOnlyForValidChoicesAndCannotBeUsedAgainAfterUntapping()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game, active, BiomeType.Plains, Array.Empty<string>(), new[] { Keywords.Haste });
        CardInstance secondAttacker = AddDinosaur(game, active, BiomeType.Plains, Array.Empty<string>(), new[] { Keywords.Haste });
        CardInstance blocker = AddDinosaur(game, defender, BiomeType.Plains, Array.Empty<string>(), new[] { Keywords.Haste });
        CardInstance secondBlocker = AddDinosaur(game, defender, BiomeType.Plains, Array.Empty<string>(), new[] { Keywords.Haste, Keywords.Herd });
        CardInstance firstSource = AddDinosaur(game, defender, BiomeType.Plains, new[] { "tenontosaurus-effect" }, new[] { Keywords.Haste });
        CardInstance secondSource = AddDinosaur(game, defender, BiomeType.Plains, new[] { "tenontosaurus-effect" }, new[] { Keywords.Haste });
        CardInstance unusedSource = AddDinosaur(game, defender, BiomeType.Plains, new[] { "tenontosaurus-effect" }, new[] { Keywords.Haste });
        CardInstance wrongBiome = AddDinosaur(game, defender, BiomeType.Tundra, new[] { "tenontosaurus-effect" }, new[] { Keywords.Haste });
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker, secondAttacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);

        Assert.False(game.DeclareBlocker(defender, attacker, blocker, tenontosaurusSources: new[] { firstSource }));
        Assert.True(blocker.AddKeyword(Keywords.Herd.Name, 1));
        Assert.False(game.DeclareBlocker(defender, attacker, blocker, tenontosaurusSources: new[] { firstSource, wrongBiome }));
        Assert.False(game.DeclareBlocker(defender, attacker, blocker, tenontosaurusSources: new[] { firstSource, firstSource }));
        Assert.Empty(game.CombatState.Blockers[attacker]);
        Assert.Empty(game.CombatState.PendingBlockDeclarationEffects);
        Assert.False(firstSource.IsTapped());
        Assert.False(blocker.IsTapped());

        Assert.True(game.DeclareBlocker(defender, attacker, blocker, tenontosaurusSources: new[] { firstSource, secondSource }));
        Assert.True(firstSource.IsTapped());
        Assert.True(secondSource.IsTapped());
        Assert.False(unusedSource.IsTapped());
        Assert.Equal(2, blocker.GetCurrentDefense());
        Assert.True(firstSource.UntapCard());
        Assert.False(game.DeclareBlocker(defender, secondAttacker, secondBlocker, tenontosaurusSources: new[] { firstSource }));
        Assert.True(game.DeclareBlocker(defender, secondAttacker, secondBlocker));
        Assert.True(game.FinishBlockerDeclaration());

        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.Equal(3, blocker.GetCurrentDefense());
        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.Equal(4, blocker.GetCurrentDefense());
        Assert.Equal(2, secondBlocker.GetCurrentDefense());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        Assert.Equal(2, blocker.GetCurrentDefense());
    }
    [Theory]
    [InlineData(false, 2, 1)]
    [InlineData(true, 3, 0)]
    public void TrilobitePaysOnlyWhenChosenAndKeepsTheBonusUntilCombatEnds(bool pay, int defense, int remainingBiomass)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game, active, BiomeType.Wetlands, Array.Empty<string>(), new[] { Keywords.Haste });
        CardInstance trilobite = AddDinosaur(game, defender, BiomeType.Wetlands, new[] { "unrelated-effect", "trilobite-effect" });
        Assert.True(attacker.AddTrait(Traits.Aquatic));
        Assert.True(trilobite.AddTrait(Traits.Aquatic));
        Assert.False(trilobite.IsTapped());
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.False(game.DeclareBlocker(defender, attacker, trilobite, payForTrilobite: true));
        Assert.False(trilobite.IsTapped());
        Assert.Empty(game.CombatState.Blockers[attacker]);
        Assert.True(defender.AddBiomass(1));

        Assert.True(game.DeclareBlocker(defender, attacker, trilobite, payForTrilobite: pay));
        Assert.True(game.FinishBlockerDeclaration());
        Assert.Equal(pay, game.HasPendingEffects());
        Assert.Equal(1, defender.GetCurrentBiomass());
        Assert.Equal(2, trilobite.GetCurrentDefense());
        if (pay)
        {
            BeachedTestFixtures.ResolveTopEffect(game);
        }
        Assert.Equal(remainingBiomass, defender.GetCurrentBiomass());
        Assert.Equal(defense, trilobite.GetCurrentDefense());

        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
        Assert.Equal(5 - (3 - defense), trilobite.GetCurrentHealth());
        Assert.True(game.AdvancePhase());
        Assert.Equal(2, trilobite.GetCurrentDefense());
    }
    [Theory]
    [InlineData(false, 2, 3)]
    [InlineData(true, 3, 2)]
    public void TrilobiteTriggersRecheckAvailableBiomassAndWhetherTheirBlockerIsInPlay(bool removeSecondBlocker, int firstDefense, int secondDefense)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance firstAttacker = AddDinosaur(game, active, BiomeType.Wetlands, Array.Empty<string>(), new[] { Keywords.Haste });
        CardInstance secondAttacker = AddDinosaur(game, active, BiomeType.Wetlands, Array.Empty<string>(), new[] { Keywords.Haste });
        CardInstance firstBlocker = AddDinosaur(game, defender, BiomeType.Wetlands, new[] { "trilobite-effect" }, new[] { Keywords.Haste });
        CardInstance secondBlocker = AddDinosaur(game, defender, BiomeType.Wetlands, new[] { "trilobite-effect" }, new[] { Keywords.Haste });
        Assert.True(defender.AddBiomass(1));
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { firstAttacker, secondAttacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.DeclareBlocker(defender, firstAttacker, firstBlocker, payForTrilobite: true));
        Assert.True(game.DeclareBlocker(defender, secondAttacker, secondBlocker, payForTrilobite: true));
        Assert.True(game.FinishBlockerDeclaration());
        if (removeSecondBlocker)
        {
            Assert.True(game.Board.SendCardToTarpits(secondBlocker));
        }

        BeachedTestFixtures.ResolveTopEffect(game);
        BeachedTestFixtures.ResolveTopEffect(game);

        Assert.Equal(firstDefense, firstBlocker.GetCurrentDefense());
        Assert.Equal(secondDefense, secondBlocker.GetCurrentDefense());
        Assert.Equal(0, defender.GetCurrentBiomass());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
    }
    [Fact]
    public void ProposedBlockChoicesAreValidatedAcrossTheSetWithoutApplyingThem()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CombatCoordinator coordinator = new CombatCoordinator(game);
        CardInstance firstAttacker = AddDinosaur(game, active, BiomeType.Plains, Array.Empty<string>(), new[] { Keywords.Haste });
        CardInstance secondAttacker = AddDinosaur(game, active, BiomeType.Plains, Array.Empty<string>(), new[] { Keywords.Haste });
        CardInstance firstBlocker = AddDinosaur(game, defender, BiomeType.Plains, new[] { "trilobite-effect" }, new[] { Keywords.Haste, Keywords.Herd, Keywords.Grappler }, size: 5);
        CardInstance secondBlocker = AddDinosaur(game, defender, BiomeType.Plains, new[] { "trilobite-effect" }, new[] { Keywords.Haste, Keywords.Herd });
        CardInstance source = AddDinosaur(game, defender, BiomeType.Plains, new[] { "tenontosaurus-effect" }, new[] { Keywords.Haste });
        ProposedBlock first = new ProposedBlock(firstAttacker, firstBlocker, firstAttacker, new[] { source }, true);
        ProposedBlock second = new ProposedBlock(secondAttacker, secondBlocker, null, Array.Empty<CardInstance>(), true);
        ProposedBlock[] proposals = new[] { first, second };
        Assert.True(defender.AddBiomass(1));
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { firstAttacker, secondAttacker }));
        Assert.False(coordinator.CanCommitProposedBlocks(defender, new[] { first }));
        GameTestSetup.CloseEmptyResponseWindow(game);

        Assert.True(coordinator.CanCommitProposedBlocks(defender, new[] { first }));
        Assert.False(coordinator.CanCommitProposedBlocks(defender, proposals));
        Assert.True(defender.AddBiomass(1));
        Assert.False(coordinator.CanCommitProposedBlocks(defender, new[] { first, second with { TenontosaurusSources = new[] { source } } }));
        Assert.False(coordinator.CanCommitProposedBlocks(defender, new[] { first with { GrapplerTarget = source }, second }));
        Assert.True(coordinator.CanCommitProposedBlocks(defender, proposals));

        Assert.Equal(2, defender.GetCurrentBiomass());
        Assert.False(source.IsTapped());
        Assert.False(firstBlocker.IsTapped());
        Assert.False(secondBlocker.IsTapped());
        Assert.False(firstAttacker.WasGrappledBy(firstBlocker.GetInstanceID()));
        Assert.All(game.CombatState.Blockers.Values, blockers => Assert.Empty(blockers));
        Assert.Empty(game.CombatState.PendingBlockDeclarationEffects);
    }
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CommitRejectsTenontosaurusUsedAsBothBlockerAndSupport(bool tenontosaurusBlocksFirst)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance firstAttacker = AddDinosaur(game, active, BiomeType.Plains, Array.Empty<string>(), new[] { Keywords.Haste });
        CardInstance secondAttacker = AddDinosaur(game, active, BiomeType.Plains, Array.Empty<string>(), new[] { Keywords.Haste });
        CardInstance tenontosaurus = AddDinosaur(game, defender, BiomeType.Plains, new[] { "tenontosaurus-effect" }, new[] { Keywords.Haste });
        CardInstance herdBlocker = AddDinosaur(game, defender, BiomeType.Plains, Array.Empty<string>(), new[] { Keywords.Haste, Keywords.Herd });
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { firstAttacker, secondAttacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);

        if (tenontosaurusBlocksFirst)
        {
            Assert.True(game.ProposeBlock(defender, firstAttacker, tenontosaurus));
        }
        Assert.True(game.ProposeBlock(defender, secondAttacker, herdBlocker, tenontosaurusSources: new[] { tenontosaurus }));
        if (!tenontosaurusBlocksFirst)
        {
            Assert.True(game.ProposeBlock(defender, firstAttacker, tenontosaurus));
        }

        Assert.False(game.CommitProposedBlocks(defender));
        Assert.False(tenontosaurus.IsTapped());
        Assert.True(tenontosaurus.CanUseTenontosaurusAbilityThisTurn(game.GetTurnCount));
        Assert.False(herdBlocker.IsTapped());
        Assert.All(game.CombatState.Blockers.Values, blockers => Assert.Empty(blockers));
        Assert.Empty(game.CombatState.PendingBlockDeclarationEffects);
        Assert.False(game.IsResponseWindowOpen());
        Assert.Equal(2, game.CombatState.ProposedBlocks.Count);
        Assert.True(game.ClearProposedBlocks(defender));

        Assert.True(game.ProposeBlock(defender, secondAttacker, herdBlocker, tenontosaurusSources: new[] { tenontosaurus }));
        Assert.True(game.CommitProposedBlocks(defender));
        Assert.True(tenontosaurus.IsTapped());
    }
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CommitRejectsCorrosiveSpitAgainstAdaptationWithNoController(bool attackerSpits)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        KeywordType[] spitKeywords = new[] { Keywords.Haste, Keywords.CorrosiveSpit };
        KeywordType[] hasteKeywords = new[] { Keywords.Haste };
        CardInstance firstAttacker = AddDinosaur(game, active, BiomeType.Plains, Array.Empty<string>(), spitKeywords);
        CardInstance firstBlocker = AddDinosaur(game, defender, BiomeType.Plains, Array.Empty<string>(), hasteKeywords);
        CardInstance secondAttacker = AddDinosaur(game, active, BiomeType.Plains, Array.Empty<string>(), attackerSpits ? spitKeywords : hasteKeywords);
        CardInstance secondBlocker = AddDinosaur(game, defender, BiomeType.Plains, Array.Empty<string>(), attackerSpits ? hasteKeywords : spitKeywords);
        CardInstance validAdaptation = GameEngineCliHarness.InHand(defender, GameEngineCliHarness.Effect(CardType.Adaptation));
        Assert.True(game.Board.AttachAdaptation(defender, firstBlocker, validAdaptation));
        PlayerState owner = attackerSpits ? defender : active;
        CardInstance host = attackerSpits ? secondBlocker : secondAttacker;
        CardInstance invalidAdaptation = GameEngineCliHarness.InHand(owner, GameEngineCliHarness.Effect(CardType.Adaptation));
        Assert.True(game.Board.AttachAdaptation(owner, host, invalidAdaptation));
        game.Board.RemoveController(invalidAdaptation);

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { firstAttacker, secondAttacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ProposeBlock(defender, firstAttacker, firstBlocker));
        Assert.True(game.ProposeBlock(defender, secondAttacker, secondBlocker));

        Assert.False(game.CommitProposedBlocks(defender));
        Assert.All(game.CombatState.Blockers.Values, blockers => Assert.Empty(blockers));
        Assert.Empty(game.CombatState.PendingBlockDeclarationEffects);
        Assert.Equal(2, game.CombatState.ProposedBlocks.Count);
        Assert.False(firstBlocker.IsTapped());
        Assert.False(secondBlocker.IsTapped());
        Assert.Contains(validAdaptation, firstBlocker.GetAttachedCards());
        Assert.Contains(invalidAdaptation, host.GetAttachedCards());

        game.Board.SetController(invalidAdaptation, owner);
        Assert.True(game.CommitProposedBlocks(defender));
        Assert.Contains(validAdaptation, defender.Tarpits.GetCards());
        Assert.Contains(invalidAdaptation, owner.Tarpits.GetCards());
    }
    [Fact]
    public void CorrosiveSpitRejectsDuplicateAttachmentBeforeMutatingBlocksOrAttachments()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game, active, BiomeType.Plains, Array.Empty<string>(), new[] { Keywords.Haste, Keywords.CorrosiveSpit });
        CardInstance blocker = AddDinosaur(game, defender, BiomeType.Plains, Array.Empty<string>(), new[] { Keywords.Haste });
        CardInstance adaptation = GameEngineCliHarness.InHand(defender, GameEngineCliHarness.Effect(CardType.Adaptation));
        Assert.True(game.Board.AttachAdaptation(defender, blocker, adaptation));
        Assert.True(blocker.AttachCard(adaptation));

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ProposeBlock(defender, attacker, blocker));

        Assert.False(game.CommitProposedBlocks(defender));
        Assert.Empty(game.CombatState.Blockers[attacker]);
        Assert.False(blocker.IsTapped());
        Assert.Single(game.CombatState.ProposedBlocks);

        Assert.False(game.Board.DestroyAttachedAdaptations(blocker));
        Assert.Equal(new[] { adaptation, adaptation }, blocker.GetAttachedCards());
        Assert.Equal(CardZones.Attached, adaptation.GetCurrentZoneName());
        Assert.Same(defender, game.Board.GetController(adaptation));
        Assert.DoesNotContain(adaptation, defender.Tarpits.GetCards());
    }
    [Fact]
    public void CorrosiveSpitCannotPartiallyCommitLaterGrapplerBlock()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);

        CardInstance attacker = AddDinosaur(game, active, BiomeType.Plains, Array.Empty<string>(), new[] { Keywords.Haste, Keywords.Fearsome }, size: 5);
        CardInstance firstBlocker = AddDinosaur(game, defender, BiomeType.Plains, Array.Empty<string>(), new[] { Keywords.CorrosiveSpit });
        CardInstance secondBlocker = AddDinosaur(game, defender, BiomeType.Plains, Array.Empty<string>(), new[] { Keywords.Grappler }, size: 5);
        CardInstance adaptation = AdaptationAbilityTestFixtures.Attach(game, active, attacker, "insular-dwarfism-effect");
        Assert.False(firstBlocker.IsTapped());
        Assert.False(secondBlocker.IsTapped());

        Assert.Equal(3, attacker.GetCurrentSize());
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);

        Assert.True(game.ProposeBlock(defender, attacker, firstBlocker));
        Assert.True(game.ProposeBlock(defender, attacker, secondBlocker, grapplerTarget: attacker));

        Assert.True(game.CommitProposedBlocks(defender));
        Assert.Equal(2, game.CombatState.Blockers[attacker].Count);
        Assert.Contains(adaptation, active.Tarpits.GetCards());
        Assert.True(attacker.WasGrappledBy(secondBlocker.GetInstanceID()));
    }
    [Fact]
    public async Task BlockCommandCombinesGrapplerTenontosaurusAndTrilobiteChoices()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);
        GameInstance game = fixture.Game;
        CardInstance attacker = AddDinosaur(game, fixture.Active, BiomeType.Plains, Array.Empty<string>(), new[] { Keywords.Haste });
        CardInstance blocker = AddDinosaur(game, fixture.Opponent, BiomeType.Plains, new[] { "trilobite-effect" }, new[] { Keywords.Haste, Keywords.Herd, Keywords.Grappler }, size: 5);
        CardInstance firstSource = AddDinosaur(game, fixture.Opponent, BiomeType.Plains, new[] { "tenontosaurus-effect" }, new[] { Keywords.Haste });
        CardInstance secondSource = AddDinosaur(game, fixture.Opponent, BiomeType.Plains, new[] { "tenontosaurus-effect" }, new[] { Keywords.Haste });
        Assert.True(fixture.Opponent.AddBiomass(1));
        Assert.True(game.DeclareAttackers(fixture.Active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        string block = $"block {attacker.GetInstanceID()} {blocker.GetInstanceID()}";
        string duplicate = $"{block} tenontosaurus {firstSource.GetInstanceID()} tenontosaurus {firstSource.GetInstanceID()}";
        string wrongTrilobite = $"{block} trilobite {firstSource.GetInstanceID()}";
        string trilobiteChoice = $"trilobite {blocker.GetInstanceID()}";
        string duplicateTrilobite = $"{block} {trilobiteChoice} {trilobiteChoice}";
        string valid = $"{block} tenontosaurus {firstSource.GetInstanceID()} grappler {attacker.GetInstanceID()} {trilobiteChoice} tenontosaurus {secondSource.GetInstanceID()}";
        using StringReader input = new StringReader(string.Join('\n', duplicate, wrongTrilobite, duplicateTrilobite, valid, "block-done", "pass", "pass", "pass", "pass", "pass", "pass", "quit"));
        using StringWriter output = new StringWriter();
        ConsolePlayerCommandSource source = new ConsolePlayerCommandSource(input, output);
        GameCliRunner runner = new GameCliRunner(source, source);

        MatchRunResult result = await runner.RunAsync(game, fixture.First, fixture.Second);

        Assert.Equal(MatchRunOutcome.Interrupted, result.Outcome);
        Assert.Contains("That Tenontosaurus ID must identify one of your distinct Dinosaurs in play.", output.ToString());
        Assert.Equal(2, output.ToString().Split("Usage: block ").Length - 1);
        Assert.Same(blocker, Assert.Single(game.CombatState.Blockers[attacker]));
        Assert.True(attacker.WasGrappledBy(blocker.GetInstanceID()));
        Assert.True(firstSource.IsTapped());
        Assert.True(secondSource.IsTapped());
        Assert.Equal(0, fixture.Opponent.GetCurrentBiomass());
        Assert.Equal(5, blocker.GetCurrentDefense());
    }
    [Fact]
    public void TypedBlockForwardsGrapplerTenontosaurusAndTrilobiteChoices()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);
        GameInstance game = fixture.Game;
        CardInstance attacker = AddDinosaur(game, fixture.Active, BiomeType.Plains, Array.Empty<string>(), new[] { Keywords.Haste });
        CardInstance blocker = AddDinosaur(game, fixture.Opponent, BiomeType.Plains, new[] { "trilobite-effect" }, new[] { Keywords.Haste, Keywords.Herd, Keywords.Grappler }, size: 5);
        CardInstance source = AddDinosaur(game, fixture.Opponent, BiomeType.Plains, new[] { "tenontosaurus-effect" }, new[] { Keywords.Haste });
        Assert.True(fixture.Opponent.AddBiomass(1));
        Assert.True(game.DeclareAttackers(fixture.Active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        AgentAction block = new AgentAction
        {
            Type = AgentActionKind.DeclareBlocker,
            AttackerInstanceId = attacker.GetInstanceID(),
            BlockerInstanceId = blocker.GetInstanceID(),
            GrapplerTargetInstanceId = attacker.GetInstanceID(),
            TenontosaurusSourceInstanceIds = new[] { source.GetInstanceID() },
            PayForTrilobite = true
        };

        Assert.False(game.SubmitAgentAction(fixture.Active, block));
        Assert.False(game.SubmitAgentAction(fixture.Opponent, block with { AttackerInstanceId = source.GetInstanceID() }));
        Assert.False(game.SubmitAgentAction(fixture.Opponent, block with { TenontosaurusSourceInstanceIds = new[] { source.GetInstanceID(), source.GetInstanceID() } }));
        Assert.False(game.SubmitAgentAction(fixture.Opponent, block with { TenontosaurusSourceInstanceIds = new[] { attacker.GetInstanceID() } }));
        Assert.Empty(game.CombatState.Blockers[attacker]);
        Assert.False(blocker.IsTapped());
        Assert.False(source.IsTapped());
        Assert.False(attacker.WasGrappledBy(blocker.GetInstanceID()));
        Assert.Equal(1, fixture.Opponent.GetCurrentBiomass());

        Assert.True(game.SubmitAgentAction(fixture.Opponent, block));
        Assert.Empty(game.CombatState.Blockers[attacker]);
        Assert.False(blocker.IsTapped());
        Assert.False(source.IsTapped());
        Assert.False(attacker.WasGrappledBy(blocker.GetInstanceID()));
        Assert.True(game.SubmitAgentAction(fixture.Opponent, new AgentAction { Type = AgentActionKind.FinishBlockerDeclaration }));
        Assert.Same(blocker, Assert.Single(game.CombatState.Blockers[attacker]));
        Assert.True(blocker.IsTapped());
        Assert.True(source.IsTapped());
        Assert.True(attacker.WasGrappledBy(blocker.GetInstanceID()));
        BeachedTestFixtures.ResolveTopEffect(game);
        BeachedTestFixtures.ResolveTopEffect(game);
        Assert.Equal(4, blocker.GetCurrentDefense());
        Assert.Equal(0, fixture.Opponent.GetCurrentBiomass());
    }
    [Fact]
    public void CommitRejectsOneAdaptationAttachedToTwoCorrosiveTargets()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);

        CardInstance firstAttacker = AddDinosaur(game, active, BiomeType.Plains, Array.Empty<string>(), new[] { Keywords.Haste, Keywords.CorrosiveSpit });
        CardInstance secondAttacker = AddDinosaur(game, active, BiomeType.Plains, Array.Empty<string>(), new[] { Keywords.Haste, Keywords.CorrosiveSpit });
        CardInstance firstBlocker = AddDinosaur(game, defender, BiomeType.Plains, Array.Empty<string>());
        CardInstance secondBlocker = AddDinosaur(game, defender, BiomeType.Plains, Array.Empty<string>());
        CardInstance adaptation = GameEngineCliHarness.InHand(defender, GameEngineCliHarness.Effect(CardType.Adaptation));

        Assert.True(game.Board.AttachAdaptation(defender, firstBlocker, adaptation));
        // Deliberately create malformed attachment state through the low-level API.
        Assert.True(secondBlocker.AttachCard(adaptation));
        Assert.False(firstBlocker.IsTapped());
        Assert.False(secondBlocker.IsTapped());
        Assert.False(game.Board.CanDestroyAttachedAdaptations(firstBlocker));
        Assert.False(game.Board.CanDestroyAttachedAdaptations(secondBlocker));
        Assert.False(game.Board.DestroyAttachedAdaptations(firstBlocker));

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { firstAttacker, secondAttacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);

        Assert.True(game.ProposeBlock(defender, firstAttacker, firstBlocker));
        Assert.True(game.ProposeBlock(defender, secondAttacker, secondBlocker));
        Assert.False(game.CommitProposedBlocks(defender));

        Assert.Empty(game.CombatState.Blockers[firstAttacker]);
        Assert.Empty(game.CombatState.Blockers[secondAttacker]);
        Assert.False(firstBlocker.IsTapped());
        Assert.False(secondBlocker.IsTapped());
        Assert.Equal(2, game.CombatState.ProposedBlocks.Count);
        Assert.Contains(adaptation, firstBlocker.GetAttachedCards());
        Assert.Contains(adaptation, secondBlocker.GetAttachedCards());
        Assert.Equal(CardZones.Attached, adaptation.GetCurrentZoneName());
        Assert.Same(defender, game.Board.GetController(adaptation));
        Assert.DoesNotContain(adaptation, defender.Tarpits.GetCards());
    }
    [Theory]
    [InlineData(2, 0, 1)]
    [InlineData(2, -2, 0)]
    [InlineData(0, 2, 1)]
    public void EuoplocephalusBlockAppliesArmorDamageUpToCurrentDefense(int printedDefense, int temporaryDefense, int expectedArmorDamage)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game, active, BiomeType.Plains, Array.Empty<string>(), new[] { Keywords.Haste }, defense: printedDefense);
        CardInstance blocker = AddDinosaur(game, defender, BiomeType.Plains, new[] { "euoplocephalus-effect" });
        if (temporaryDefense != 0)
        {
            Assert.True(attacker.AddTemporaryStatModifier(TemporaryStat.Defense, temporaryDefense, game.GetTurnCount, TemporaryStatModifierDuration.EndOfCombatPhase, null));
        }
        int initialDefense = attacker.GetCurrentDefense();
        Assert.Equal(printedDefense + temporaryDefense, initialDefense);

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ProposeBlock(defender, attacker, blocker));
        Assert.True(game.CommitProposedBlocks(defender));
        Assert.True(game.HasPendingEffects());
        Assert.Equal(0, attacker.GetCurrentArmorDamage());

        BeachedTestFixtures.ResolveTopEffect(game);

        Assert.Equal(expectedArmorDamage, attacker.GetCurrentArmorDamage());
        Assert.Equal(initialDefense - expectedArmorDamage, attacker.GetCurrentDefense());
        Assert.Equal(5, attacker.GetCurrentHealth());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
    }
    private static CardInstance AddDinosaur(GameInstance game, PlayerState controller, BiomeType biome, string[] abilityKeys, KeywordType[]? keywords = null, int health = 5, int size = 2, int defense = 2)
    {
        long instanceID = BeachedTestFixtures.NextInstanceId();
        DinoCardData data = new DinoCardData("Combat declaration test dinosaur", TestCardIDs.FromInt((int)instanceID), 0, health, 3, defense, size, -1, "combat-declaration-test-dinosaur", (int)TribeType.Tyrannosaurs, new List<string>(), keywords?.ToList() ?? new List<KeywordType>())
        {
            AbilityKeys = abilityKeys
        };
        CardInstance card = new CardInstance(data, instanceID);
        Assert.True(game.Board.AddCardToBoard(controller, card, biome, Math.Max(1, game.GetTurnCount - 1)));
        return card;
    }
}
