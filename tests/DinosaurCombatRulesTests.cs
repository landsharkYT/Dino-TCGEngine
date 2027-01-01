using Xunit;

public sealed class DinosaurCombatRulesTests
{
    [Theory]
    [InlineData(false, 2, 3)]
    [InlineData(true, 5, 5)]
    public void LandBridgesAllowsOneCrossBiomeBlockAndTracksMigration(bool blockerMigrates, int attackerHealth, int blockerHealth)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        AddLandBridges(game, active);
        CardInstance firstAttacker = AddDinosaur(game.Board, active, biome: BiomeType.Plains);
        CardInstance secondAttacker = AddDinosaur(game.Board, active, biome: BiomeType.Scorched_Earth);
        CardInstance firstBlocker = AddDinosaur(game.Board, defender, size: 3, attack: 3, biome: BiomeType.Scorched_Earth);
        CardInstance secondBlocker = AddDinosaur(game.Board, defender, size: 3, biome: BiomeType.Plains);

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { firstAttacker, secondAttacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ProposeBlock(defender, firstAttacker, firstBlocker));
        Assert.True(game.ProposeBlock(defender, secondAttacker, secondBlocker));
        Assert.False(game.CommitProposedBlocks(defender));
        Assert.Empty(game.CombatState.Blockers[firstAttacker]);
        Assert.Empty(game.CombatState.Blockers[secondAttacker]);
        Assert.Empty(game.CombatState.LandBridgeBlockers);
        Assert.False(firstBlocker.IsTapped());
        Assert.False(secondBlocker.IsTapped());

        Assert.True(game.ClearProposedBlocks(defender));
        Assert.True(game.ProposeBlock(defender, firstAttacker, firstBlocker));
        Assert.True(game.CommitProposedBlocks(defender));
        Assert.Same(firstBlocker, Assert.Single(game.CombatState.LandBridgeBlockers));
        if (blockerMigrates)
        {
            Assert.True(game.Board.MigrateCardByEffect(firstBlocker, BiomeType.Plains));
        }
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
        Assert.Equal(attackerHealth, firstAttacker.GetCurrentHealth());
        Assert.Equal(blockerHealth, firstBlocker.GetCurrentHealth());
        Assert.True(game.AdvancePhase());
        Assert.Empty(game.CombatState.LandBridgeBlockers);
    }
    [Theory]
    [InlineData(BiomeType.Scorched_Earth, 3, true, false, false, true)]
    [InlineData(BiomeType.Scorched_Earth, 3, false, false, false, false)]
    [InlineData(BiomeType.Scorched_Earth, 2, true, false, false, false)]
    [InlineData(BiomeType.Wetlands, 3, true, false, false, false)]
    [InlineData(BiomeType.Tundra, 3, true, false, false, false)]
    [InlineData(BiomeType.Scorched_Earth, 3, true, true, false, false)]
    [InlineData(BiomeType.Scorched_Earth, 3, true, false, true, false)]
    [InlineData(BiomeType.Scorched_Earth, 4, true, false, true, true)]
    public void LandBridgesRespectsBiomeSizeFlyingAndApexRestrictions(BiomeType blockerBiome, int blockerSize, bool landBridges, bool flying, bool apex, bool canBlock)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        if (landBridges)
        {
            AddLandBridges(game, active);
        }
        CardInstance attacker = AddDinosaur(game.Board, active, size: 4, keywords: apex ? new[] { Keywords.Apex } : null, biome: BiomeType.Plains);
        if (flying)
        {
            Assert.True(attacker.AddTrait(Traits.Flying));
        }
        CardInstance blocker = AddDinosaur(game.Board, defender, size: blockerSize, biome: blockerBiome);

        Assert.Equal(canBlock, game.CombatResolver.CanBlock(blocker, attacker, active, game.GetTurnCount));
    }
    [Theory]
    [InlineData("chasmosaurus-effect", true)]
    [InlineData("dreadnoughtus-effect", true)]
    [InlineData("leedsichthys-effect", true)]
    [InlineData(null, false)]
    public void OnlyPermittedDinosaursCanBlockFearsomeAlone(string? abilityKey, bool canFinish)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game.Board, active, keywords: new[] { Keywords.Fearsome });
        CardInstance blocker = AddDinosaur(game.Board, defender, abilityKey);

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.DeclareBlocker(defender, attacker, blocker));
        Assert.Equal(canFinish, game.FinishBlockerDeclaration());
    }
    [Fact]
    public void ProposedFearsomeBlocksAreValidatedWithoutDeclaringThem()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game.Board, active, keywords: new[] { Keywords.Fearsome, Keywords.CorrosiveSpit });
        CardInstance first = AddDinosaur(game.Board, defender);
        CardInstance second = AddDinosaur(game.Board, defender);
        CardInstance adaptation = GameEngineCliHarness.InHand(defender, GameEngineCliHarness.Effect(CardType.Adaptation));
        Assert.True(game.Board.AttachAdaptation(defender, first, adaptation));
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);

        CombatState state = game.CombatState;
        ProposedBlock firstBlock = new ProposedBlock(attacker, first, null, Array.Empty<CardInstance>(), false);
        ProposedBlock secondBlock = new ProposedBlock(attacker, second, null, Array.Empty<CardInstance>(), false);
        Assert.True(game.CombatResolver.CanFinishProposedBlocks(defender, active, state, Array.Empty<ProposedBlock>(), game.GetTurnCount));
        Assert.False(game.CombatResolver.CanFinishProposedBlocks(defender, active, state, new[] { firstBlock }, game.GetTurnCount));
        Assert.False(game.CombatResolver.CanFinishProposedBlocks(defender, active, state, new[] { firstBlock, firstBlock }, game.GetTurnCount));
        Assert.True(game.CombatResolver.CanFinishProposedBlocks(defender, active, state, new[] { firstBlock, secondBlock }, game.GetTurnCount));

        Assert.Equal(GameInstance.CombatStep.DeclareBlockers, state.Step);
        Assert.Empty(state.Blockers[attacker]);
        Assert.Empty(state.PendingBlockDeclarationEffects);
        Assert.False(first.IsTapped());
        Assert.False(second.IsTapped());
        Assert.Contains(adaptation, first.GetAttachedCards());
    }
    [Fact]
    public void DefenderCanClearAndRetryRejectedBlockProposals()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game.Board, active, keywords: new[] { Keywords.Fearsome, Keywords.CorrosiveSpit });
        CardInstance first = AddDinosaur(game.Board, defender);
        CardInstance second = AddDinosaur(game.Board, defender);
        CardInstance adaptation = GameEngineCliHarness.InHand(defender, GameEngineCliHarness.Effect(CardType.Adaptation));
        Assert.True(game.Board.AttachAdaptation(defender, first, adaptation));
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        Assert.False(game.ProposeBlock(defender, attacker, first));
        Assert.False(game.ClearProposedBlocks(defender));
        Assert.False(game.CommitProposedBlocks(defender));
        GameTestSetup.CloseEmptyResponseWindow(game);

        CombatState state = game.CombatState;
        Assert.True(game.ProposeBlock(defender, attacker, first));
        Assert.False(game.ProposeBlock(defender, attacker, first));
        Assert.False(game.CommitProposedBlocks(defender));
        Assert.False(game.ClearProposedBlocks(active));
        Assert.Same(first, Assert.Single(state.ProposedBlocks).Blocker);
        Assert.Empty(state.Blockers[attacker]);
        Assert.False(first.IsTapped());
        Assert.Contains(adaptation, first.GetAttachedCards());
        Assert.True(game.ClearProposedBlocks(defender));
        Assert.Empty(state.ProposedBlocks);

        Assert.True(game.ProposeBlock(defender, attacker, second));
        Assert.True(game.ProposeBlock(defender, attacker, first));
        Assert.False(game.CommitProposedBlocks(active));
        Assert.Empty(state.Blockers[attacker]);
        Assert.Empty(state.PendingBlockDeclarationEffects);
        Assert.False(first.IsTapped());
        Assert.False(second.IsTapped());
        Assert.Contains(adaptation, first.GetAttachedCards());

        Assert.True(game.CommitProposedBlocks(defender));
        Assert.Empty(state.ProposedBlocks);
        Assert.Equal(new[] { second, first }, state.Blockers[attacker]);
        Assert.True(first.IsTapped());
        Assert.True(second.IsTapped());
        Assert.DoesNotContain(adaptation, first.GetAttachedCards());
        Assert.Equal(GameInstance.CombatStep.Damage, state.Step);
        Assert.True(game.IsResponseWindowOpen());
        Assert.Same(active, game.GetPriorityPlayer());
    }
    [Fact]
    public void FearsomeAttackerMayRemainUnblockedWhenDefenderHasNoLegalBlocker()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game.Board, active, attack: 3, keywords: new[] { Keywords.Fearsome }, biome: BiomeType.Wetlands);
        CardInstance defenderCard = AddDinosaur(game.Board, defender, biome: BiomeType.Plains);
        int healthBefore = defender.GetHealth();

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.False(game.DeclareBlocker(defender, attacker, defenderCard));
        Assert.True(game.FinishBlockerDeclaration());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
        Assert.Equal(healthBefore - 3, defender.GetHealth());
    }
    [Fact]
    public void GiganotosaurusCanBlockLargerApexButStillObeysFlyingRestrictions()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game.Board, active, size: 6, keywords: new[] { Keywords.Apex });
        CardInstance giganotosaurus = AddDinosaur(game.Board, defender, "giganotosaurus-effect");
        CardInstance otherBlocker = AddDinosaur(game.Board, defender);

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.False(game.DeclareBlocker(defender, attacker, otherBlocker));
        Assert.True(attacker.AddTrait(Traits.Flying));
        Assert.False(game.DeclareBlocker(defender, attacker, giganotosaurus));
        Assert.True(giganotosaurus.AddKeyword(Keywords.Reach.Name, 1));
        Assert.True(game.DeclareBlocker(defender, attacker, giganotosaurus));
    }
    [Theory]
    [InlineData(BiomeType.Wetlands, false, 3, true)]
    [InlineData(BiomeType.Tundra, false, 2, false)]
    [InlineData(BiomeType.Plains, false, 2, false)]
    [InlineData(BiomeType.Scorched_Earth, false, 2, false)]
    [InlineData(BiomeType.Plains, true, 2, false)]
    public void OxalaiaGainsAttackAndCanBlockFlyingOnlyInWetlands(BiomeType biome, bool waterspoutActive, int effectiveAttack, bool canBlock)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        if (waterspoutActive)
        {
            long instanceID = BeachedTestFixtures.NextInstanceId();
            EffectCardData data = new EffectCardData("Waterspout", TestCardIDs.FromInt((int)instanceID), 0, -1, CardType.Phenomenon)
            {
                AbilityKeys = new[] { BuiltInPhenomenonEffectRegistry.WaterspoutAbilityKey }
            };
            Assert.True(game.Board.AddPhenomenonToBoard(active, new CardInstance(data, instanceID)));
            Assert.True(game.Board.GetBiomeEnvironment(biome).AllowsAquaticEntry);
        }
        CardInstance flyer = AddDinosaur(game.Board, active, biome: biome);
        Assert.True(flyer.AddTrait(Traits.Flying));
        CardInstance oxalaia = AddDinosaur(game.Board, defender, "oxalaia-effect", biome: biome);

        Assert.Equal(effectiveAttack, game.Board.GetEffectiveAttack(oxalaia));
        Assert.Equal(2, oxalaia.GetCurrentAttack());
        Assert.False(oxalaia.HasKeyword(Keywords.Reach.Name));
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { flyer }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.Equal(canBlock, game.DeclareBlocker(defender, flyer, oxalaia));
    }
    [Theory]
    [InlineData("aegisuchus-effect")]
    [InlineData("edmontosaurus-effect")]
    [InlineData("leedsichthys-effect")]
    public void HunterRequiresAnEligibleTargetThatAnotherHunterHasNotChosen(string abilityKey)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance firstHunter = AddDinosaur(game.Board, active, keywords: new[] { Keywords.Hunter });
        CardInstance secondHunter = AddDinosaur(game.Board, active, keywords: new[] { Keywords.Hunter });
        CardInstance required = AddDinosaur(game.Board, defender, abilityKey);
        CardInstance optional = AddDinosaur(game.Board, defender);
        CardInstance tapped = AddDinosaur(game.Board, defender, abilityKey);
        Assert.True(tapped.TapCard());
        List<CardInstance> attackers = new List<CardInstance> { firstHunter, secondHunter };
        Dictionary<CardInstance, CardInstance> hunterTargets = new Dictionary<CardInstance, CardInstance> { [firstHunter] = optional };

        Assert.False(game.DeclareAttackers(active, attackers));
        Assert.False(game.DeclareAttackers(active, attackers, hunterTargets: hunterTargets));
        Assert.Empty(game.CombatState.Attackers);
        Assert.False(firstHunter.IsTapped());
        Assert.False(secondHunter.IsTapped());

        hunterTargets[secondHunter] = required;
        Assert.True(game.DeclareAttackers(active, attackers, hunterTargets: hunterTargets));
        Assert.Same(required, game.CombatState.HunterTargets[secondHunter]);
        Assert.Same(optional, game.CombatState.HunterTargets[firstHunter]);
    }
    [Theory]
    [InlineData("haste")]
    [InlineData("prowler")]
    public void BasilosaurusCanBlockVoluntarilyAndIgnoresProtectedHunterChoices(string keyword)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance hunter = AddDinosaur(game.Board, active, keywords: new[] { Keywords.Hunter });
        CardInstance basilosaurus = AddDinosaur(game.Board, defender, "basilosaurus-effect");
        List<CardInstance> attackers = new List<CardInstance> { hunter };
        Dictionary<CardInstance, CardInstance> hunterTargets = new Dictionary<CardInstance, CardInstance> { [hunter] = basilosaurus };

        Assert.True(game.Board.CanTargetCard(hunter, basilosaurus));
        Assert.True(hunter.AddKeyword(keyword, 1));
        Assert.False(game.Board.CanTargetCard(hunter, basilosaurus));
        Assert.False(game.DeclareAttackers(active, attackers, hunterTargets: hunterTargets));
        Assert.True(game.DeclareAttackers(active, attackers));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.DeclareBlocker(defender, hunter, basilosaurus));
        Assert.True(game.FinishBlockerDeclaration());
    }
    [Theory]
    [InlineData("dreadnoughtus-effect", true)]
    [InlineData("leedsichthys-effect", true)]
    [InlineData(null, false)]
    public void IntimidateLeavesImmuneDinosaursAbleToBlock(string? abilityKey, bool canBlock)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game.Board, active, size: 6, keywords: new[] { Keywords.Intimidate });
        CardInstance blocker = AddDinosaur(game.Board, defender, abilityKey);

        Assert.True(game.Board.ResolveIntimidate(attacker, blocker, game.GetTurnCount));
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.Equal(canBlock, game.DeclareBlocker(defender, attacker, blocker));
    }
    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 5)]
    public void ChasmosaurusPreventsStampedeOverflowUntilItLeavesCombat(bool doubleStrike, int playerDamage)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game.Board, active, attack: 10, keywords: new[] { Keywords.Stampede });
        CardInstance blocker = AddDinosaur(game.Board, defender, "chasmosaurus-effect", health: 2);
        if (doubleStrike)
        {
            Assert.True(attacker.AddKeyword(Keywords.DoubleStrike.Name, 1));
        }
        int startingHealth = defender.GetHealth();

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.DeclareBlocker(defender, attacker, blocker));
        Assert.True(game.FinishBlockerDeclaration());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
        Assert.Contains(blocker, defender.Tarpits.GetCards());
        Assert.Equal(startingHealth - playerDamage, defender.GetHealth());
    }
    [Theory]
    [InlineData("carbonemys-effect")]
    [InlineData("diplocaulus-effect")]
    [InlineData("gigantspinosaurus-effect")]
    [InlineData("opisthomyzon-effect")]
    public void GrappleImmuneDinosaursStayUntappedAndCanAct(string abilityKey)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance grappler = AddDinosaur(game.Board, active, size: 4, keywords: new[] { Keywords.Grappler });
        CardInstance target = AddDinosaur(game.Board, defender, abilityKey);

        Assert.True(game.Board.CannotBeGrappled(target));
        Assert.False(game.Board.ResolveGrappler(grappler, target, game.GetTurnCount));
        Assert.False(target.IsTapped());
        Assert.True(target.CanActOnTurn(game.GetTurnCount));
    }
    [Fact]
    public void DryosaurusRequiresAnotherFriendlyHerbivoreInPlay()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance grappler = AddDinosaur(game.Board, active, size: 4, keywords: new[] { Keywords.Grappler });
        CardInstance dryosaurus = AddDinosaur(game.Board, defender, "dryosaurus-effect");
        Assert.True(grappler.AddTrait(Traits.Herbivore));
        Assert.True(dryosaurus.AddTrait(Traits.Herbivore));
        Assert.False(game.Board.CannotBeGrappled(dryosaurus));

        CardInstance companion = AddDinosaur(game.Board, defender, biome: BiomeType.Plains);
        Assert.True(companion.AddTrait(Traits.Herbivore));
        Assert.True(game.Board.CannotBeGrappled(dryosaurus));
        Assert.False(game.Board.ResolveGrappler(grappler, dryosaurus, game.GetTurnCount));

        Assert.True(companion.SendToTarpits());
        Assert.False(game.Board.CannotBeGrappled(dryosaurus));
        Assert.True(game.Board.ResolveGrappler(grappler, dryosaurus, game.GetTurnCount));
    }
    [Theory]
    [InlineData(null, null, 2, true)]
    [InlineData(null, null, 3, false)]
    [InlineData("kaprosuchus-effect", null, 3, true)]
    [InlineData("kaprosuchus-effect", null, 4, false)]
    [InlineData("titanoboa-effect", null, 4, true)]
    [InlineData("titanoboa-effect", null, 5, true)]
    [InlineData("titanoboa-effect", null, 6, false)]
    [InlineData("kaprosuchus-effect", "carbonemys-effect", 3, false)]
    [InlineData("titanoboa-effect", "diplocaulus-effect", 5, false)]
    public void GrapplerSizeLimitsAndImmunityApplyToValidationAndResolution(string? sourceAbility, string? targetAbility, int targetSize, bool canGrapple)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance grappler = AddDinosaur(game.Board, active, sourceAbility, size: 4, keywords: new[] { Keywords.Grappler });
        CardInstance target = AddDinosaur(game.Board, defender, targetAbility, size: targetSize);

        Assert.Equal(canGrapple, game.Board.CanGrapple(grappler, target));
        Assert.Equal(canGrapple, game.Board.ResolveGrappler(grappler, target, game.GetTurnCount));
        Assert.Equal(canGrapple, target.IsTapped());
        Assert.Equal(!canGrapple, target.CanActOnTurn(game.GetTurnCount));
        Assert.Equal(canGrapple, target.WasGrappledBy(grappler.GetInstanceID()));
        Assert.False(target.IsMigrationRestrictedByGrapple());
        Assert.False(target.IsHealingRestrictedByGrapple());
    }
    [Fact]
    public void GrappleRecordsEverySourceAndEndTurnClearsBothPlayersTargets()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attackingKronosaurus = AddDinosaur(game.Board, active, "kronosaurus-effect", size: 4, keywords: new[] { Keywords.Grappler });
        CardInstance otherGrappler = AddDinosaur(game.Board, active, size: 4, keywords: new[] { Keywords.Grappler });
        CardInstance defendingKronosaurus = AddDinosaur(game.Board, defender, "kronosaurus-effect", size: 4, keywords: new[] { Keywords.Grappler });
        CardInstance attackingTarget = AddDinosaur(game.Board, active);
        CardInstance defendingTarget = AddDinosaur(game.Board, defender);
        List<CardInstance> attackers = new List<CardInstance> { attackingKronosaurus, otherGrappler, attackingTarget };
        Dictionary<CardInstance, CardInstance> choices = new Dictionary<CardInstance, CardInstance> { [attackingKronosaurus] = defendingTarget, [otherGrappler] = defendingTarget };

        Assert.True(game.DeclareAttackers(active, attackers, grapplerTargets: choices));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.DeclareBlocker(defender, attackingTarget, defendingKronosaurus, attackingTarget));
        Assert.True(game.FinishBlockerDeclaration());
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ResolveCombat());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Cleanup, game.GetCurrentPhase);

        Assert.True(attackingTarget.WasGrappledBy(defendingKronosaurus.GetInstanceID()));
        Assert.True(defendingTarget.WasGrappledBy(attackingKronosaurus.GetInstanceID()));
        Assert.True(defendingTarget.WasGrappledBy(otherGrappler.GetInstanceID()));
        Assert.True(attackingTarget.IsMigrationRestrictedByGrapple());
        Assert.True(attackingTarget.IsHealingRestrictedByGrapple());
        Assert.True(defendingTarget.IsMigrationRestrictedByGrapple());
        Assert.True(defendingTarget.IsHealingRestrictedByGrapple());

        Assert.True(game.AdvancePhase());
        Assert.Same(defender, game.GetActivePlayer());
        Assert.Equal(GameInstance.GamePhases.Untap, game.GetCurrentPhase);
        Assert.False(attackingTarget.WasGrappledBy(defendingKronosaurus.GetInstanceID()));
        Assert.False(defendingTarget.WasGrappledBy(attackingKronosaurus.GetInstanceID()));
        Assert.False(defendingTarget.WasGrappledBy(otherGrappler.GetInstanceID()));
        Assert.False(attackingTarget.IsMigrationRestrictedByGrapple());
        Assert.False(attackingTarget.IsHealingRestrictedByGrapple());
        Assert.False(defendingTarget.IsMigrationRestrictedByGrapple());
        Assert.False(defendingTarget.IsHealingRestrictedByGrapple());
    }
    [Fact]
    public void KronosaurusGrappleBlocksEveryMigrationPathEvenAfterUntapping()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance kronosaurus = AddDinosaur(game.Board, active, "kronosaurus-effect", size: 4, keywords: new[] { Keywords.Grappler }, biome: BiomeType.Wetlands);
        CardInstance target = AddDinosaur(game.Board, defender, keywords: new[] { Keywords.Runner }, biome: BiomeType.Wetlands);
        Assert.True(target.AddTrait(Traits.Aquatic));
        Assert.True(game.Board.ResolveGrappler(kronosaurus, target, game.GetTurnCount));
        Assert.True(target.UntapCard());

        Assert.False(target.Migrate(BiomeType.Plains));
        Assert.False(target.MigrateWithWaterspout(BiomeType.Scorched_Earth));
        Assert.False(target.MigrateWithRunner(BiomeType.Plains));
        Assert.False(target.MigrateByEffect(BiomeType.Plains));
        Assert.Equal(BiomeType.Wetlands, target.GetCurrentBiome());
        Assert.False(target.HasUsedRunnerThisTurn());
        Assert.False(target.IsTapped());

        Assert.True(target.ClearGrappleState());
        Assert.True(target.MigrateWithRunner(BiomeType.Plains));
    }
    [Fact]
    public void KronosaurusGrapplePreventsHealingAndRegenerationButAllowsLethalDamage()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance kronosaurus = AddDinosaur(game.Board, active, "kronosaurus-effect", size: 4, keywords: new[] { Keywords.Grappler });
        CardInstance target = AddDinosaur(game.Board, defender, keywords: new[] { Keywords.Regeneration });
        Assert.True(game.Board.ResolveGrappler(kronosaurus, target, game.GetTurnCount));
        Assert.True(defender.AddBiomass(2));

        Assert.True(target.ModifyCurrentHealth(-2, false));
        Assert.True(target.ModifyCurrentHealth(1, false));
        Assert.True(target.ModifyCurrentHealthWithoutDeathResolution(1, true));
        Assert.Equal(3, target.GetCurrentHealth());

        Assert.True(target.ModifyCurrentHealthWithoutDeathResolution(-3, false));
        Assert.Equal(0, target.GetCurrentHealth());
        Assert.True(game.Board.ResolveLethalCard(target));
        Assert.False(target.HasUsedRegenerationThisTurn());
        Assert.Contains(target, defender.Tarpits.GetCards());
        Assert.Equal(2, defender.GetCurrentBiomass());
    }
    [Theory]
    [InlineData("carbonemys-effect", 2)]
    [InlineData(null, 3)]
    public void IllegalGrapplerTargetRejectsTheEntireAttackDeclaration(string? abilityKey, int targetSize)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance first = AddDinosaur(game.Board, active, size: 4, keywords: new[] { Keywords.Grappler });
        CardInstance second = AddDinosaur(game.Board, active, size: 4, keywords: new[] { Keywords.Grappler });
        CardInstance vulnerable = AddDinosaur(game.Board, defender);
        CardInstance illegalTarget = AddDinosaur(game.Board, defender, abilityKey, size: targetSize);
        Dictionary<CardInstance, CardInstance> choices = new Dictionary<CardInstance, CardInstance> { [first] = vulnerable, [second] = illegalTarget };

        Assert.False(game.DeclareAttackers(active, new List<CardInstance> { first, second }, grapplerTargets: choices));
        Assert.Equal(GameInstance.CombatStep.DeclareAttackers, game.CombatState.Step);
        Assert.Empty(game.CombatState.Attackers);
        Assert.Empty(game.CombatState.Blockers);
        Assert.False(first.IsTapped());
        Assert.False(second.IsTapped());
        Assert.False(vulnerable.IsTapped());
    }
    [Fact]
    public void AttackDeclarationRequiresEachGrapplerChoiceToComeFromASelectedGrappler()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game.Board, active, "titanoboa-effect", size: 4);
        CardInstance unselectedGrappler = AddDinosaur(game.Board, active, "kaprosuchus-effect", size: 4, keywords: new[] { Keywords.Grappler });
        CardInstance target = AddDinosaur(game.Board, defender);
        List<CardInstance> attackers = new List<CardInstance> { attacker };

        Assert.False(game.DeclareAttackers(active, attackers, grapplerTargets: new Dictionary<CardInstance, CardInstance> { [unselectedGrappler] = target }));
        Assert.False(game.DeclareAttackers(active, attackers, grapplerTargets: new Dictionary<CardInstance, CardInstance> { [attacker] = target }));
        Assert.Empty(game.CombatState.Attackers);
        Assert.False(attacker.IsTapped());
        Assert.False(target.IsTapped());
    }
    [Theory]
    [InlineData("gigantspinosaurus-effect", 2)]
    [InlineData(null, 3)]
    public void IllegalGrapplerTargetRejectsBlockBeforeCorrosiveSpit(string? abilityKey, int attackerSize)
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game.Board, active, abilityKey, size: attackerSize, keywords: new[] { Keywords.CorrosiveSpit });
        CardInstance blocker = AddDinosaur(game.Board, defender, size: 4, keywords: new[] { Keywords.Grappler });
        CardInstance adaptation = GameEngineCliHarness.InHand(defender, GameEngineCliHarness.Effect(CardType.Adaptation));
        Assert.True(game.Board.AttachAdaptation(defender, blocker, adaptation));
        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);

        Assert.False(game.DeclareBlocker(defender, attacker, blocker, attacker));
        Assert.Equal(GameInstance.CombatStep.DeclareBlockers, game.CombatState.Step);
        Assert.Empty(game.CombatState.Blockers[attacker]);
        Assert.False(blocker.IsTapped());
        Assert.Contains(adaptation, blocker.GetAttachedCards());
        Assert.True(attacker.CanActOnTurn(game.GetTurnCount));
    }
    [Fact]
    public void CommitRejectsGrapplerWithInvalidSourceInstanceId()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game.Board, active);
        CardInstance blocker = CreateDinosaur(size: 4, keywords: new[] { Keywords.Grappler }, instanceID: 0);
        Assert.True(game.Board.AddCardToBoard(defender, blocker, BiomeType.Tundra, game.GetTurnCount));
        Assert.False(blocker.IsTapped());

        Assert.True(game.DeclareAttackers(active, new List<CardInstance> { attacker }));
        GameTestSetup.CloseEmptyResponseWindow(game);
        Assert.True(game.ProposeBlock(defender, attacker, blocker, grapplerTarget: attacker));

        Assert.False(game.CommitProposedBlocks(defender));
        Assert.Empty(game.CombatState.Blockers[attacker]);
        Assert.False(blocker.IsTapped());
        Assert.Single(game.CombatState.ProposedBlocks);
        Assert.True(attacker.CanActOnTurn(game.GetTurnCount));
    }
    [Fact]
    public async Task CliRejectsProtectedGrapplerChoicesBeforeSubmittingDeclarations()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance attacker = AddDinosaur(game.Board, active, size: 4, keywords: new[] { Keywords.Grappler });
        CardInstance protectedAttacker = AddDinosaur(game.Board, active, "diplocaulus-effect");
        CardInstance blocker = AddDinosaur(game.Board, defender, size: 4, keywords: new[] { Keywords.Grappler });
        CardInstance protectedDefender = AddDinosaur(game.Board, defender, "carbonemys-effect");
        Queue<string> commands = new Queue<string>(new[]
        {
            $"attack {attacker.GetInstanceID()} grappler {attacker.GetInstanceID()} {protectedDefender.GetInstanceID()}",
            $"attack {attacker.GetInstanceID()} {protectedAttacker.GetInstanceID()}",
            "pass",
            "pass",
            $"block {protectedAttacker.GetInstanceID()} {blocker.GetInstanceID()} grappler {protectedAttacker.GetInstanceID()}",
            "quit"
        });
        List<string> feedback = new List<string>();
        DelegatePlayerCommandSource source = new DelegatePlayerCommandSource((_, _) => GameEngineCliHarness.ToCommandSourceResult(commands.Dequeue()), feedback.Add);
        GameCliRunner runner = new GameCliRunner(source, source);

        MatchRunResult result = await runner.RunAsync(game, active, defender);

        Assert.Equal(MatchRunOutcome.Interrupted, result.Outcome);
        Assert.Contains("Use your Dinosaur IDs first, followed by valid optional ability choices.", feedback);
        Assert.Contains(feedback, message => message.Contains("The target must be vulnerable to Grappler."));
        Assert.Empty(game.CombatState.Blockers[protectedAttacker]);
        Assert.False(blocker.IsTapped());
    }
    [Fact]
    public async Task CliAcceptsKaprosuchusAttackingAndTitanoboaBlockingAtTheirSizeLimits()
    {
        GameInstance game = BeachedTestFixtures.CombatGame(out PlayerState active, out PlayerState defender);
        CardInstance kaprosuchus = AddDinosaur(game.Board, active, "kaprosuchus-effect", size: 4, keywords: new[] { Keywords.Grappler });
        CardInstance titanoboa = AddDinosaur(game.Board, defender, "titanoboa-effect", size: 3, keywords: new[] { Keywords.Grappler });
        CardInstance target = AddDinosaur(game.Board, defender, size: 3);
        long attackerID = kaprosuchus.GetInstanceID();
        Queue<string> commands = new Queue<string>(new[]
        {
            $"attack {attackerID} grappler {attackerID} {target.GetInstanceID()}",
            "pass",
            "pass",
            $"block {attackerID} {titanoboa.GetInstanceID()} grappler {attackerID}",
            "block-done",
            "quit"
        });
        List<string> feedback = new List<string>();
        DelegatePlayerCommandSource source = new DelegatePlayerCommandSource((_, _) => GameEngineCliHarness.ToCommandSourceResult(commands.Dequeue()), feedback.Add);
        GameCliRunner runner = new GameCliRunner(source, source);

        MatchRunResult result = await runner.RunAsync(game, active, defender);

        Assert.Equal(MatchRunOutcome.Interrupted, result.Outcome);
        Assert.Empty(feedback);
        Assert.Equal(GameInstance.CombatStep.Damage, game.CombatState.Step);
        Assert.Same(titanoboa, Assert.Single(game.CombatState.Blockers[kaprosuchus]));
        Assert.False(target.CanActOnTurn(game.GetTurnCount));
        Assert.False(kaprosuchus.CanActOnTurn(game.GetTurnCount));
    }
    [Fact]
    public void DiplocaulusRejectsSwallowWholeBeforePaymentFromEveryZone()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState defender);
        CardInstance diplocaulus = AddDinosaur(game.Board, defender, "diplocaulus-effect");
        CardInstance sourceInPlay = AddDinosaur(game.Board, active, keywords: new[] { Keywords.SwallowWhole });
        CardInstance fromHand = GameEngineCliHarness.InHand(active, CreateDinosaur(keywords: new[] { Keywords.SwallowWhole }, cost: 2));
        CardInstance fromBiomass = GameEngineCliHarness.InHand(active, CreateDinosaur(keywords: new[] { Keywords.SwallowWhole, Keywords.DoubleBiomass }, cost: 2));
        CardInstance fromTarpits = CreateDinosaur(keywords: new[] { Keywords.SwallowWhole, Keywords.Unearthed }, cost: 2);
        Assert.True(active.AddCardToBiomass(fromBiomass));
        Assert.True(active.ResetTurnState());
        Assert.True(fromTarpits.SendToTarpits());
        Assert.True(active.AddCardToTarpits(fromTarpits));
        Assert.True(active.AddBiomass(10));
        Assert.True(active.CanPlayFromBiomass(fromBiomass));

        Assert.True(game.Board.CannotBeSwallowedWhole(diplocaulus));
        Assert.False(game.Board.ResolveSwallowWhole(sourceInPlay, diplocaulus));
        Assert.False(game.PlayCard(active, fromHand, BiomeType.Tundra, diplocaulus));
        Assert.False(game.PlayBiomassCard(active, fromBiomass, BiomeType.Tundra, diplocaulus));
        Assert.False(game.PlayUnearthed(active, fromTarpits, BiomeType.Tundra, diplocaulus));
        Assert.True(game.Board.IsCardInPlay(diplocaulus));
        Assert.True(active.Hand.Contains(fromHand));
        Assert.True(active.Biomass.Contains(fromBiomass));
        Assert.True(active.Tarpits.Contains(fromTarpits));
        Assert.Equal(10, active.GetCurrentBiomass());
        Assert.Equal(0, fromTarpits.GetUnearthedCounter());
    }
    private static void AddLandBridges(GameInstance game, PlayerState controller)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        EffectCardData data = new EffectCardData("Land Bridges", TestCardIDs.FromInt((int)id), 0, -1, CardType.Phenomenon)
        {
            AbilityKeys = new[] { BuiltInPhenomenonEffectRegistry.LandBridgesAbilityKey }
        };
        Assert.True(game.Board.AddPhenomenonToBoard(controller, new CardInstance(data, id)));
    }
    private static CardInstance AddDinosaur(BoardState board, PlayerState controller, string? abilityKey = null, int size = 2, int health = 5, int attack = 2, KeywordType[]? keywords = null, BiomeType biome = BiomeType.Tundra)
    {
        CardInstance card = CreateDinosaur(abilityKey, size, health, attack, keywords);
        Assert.True(board.AddCardToBoard(controller, card, biome, 1));
        Assert.False(card.IsTapped());
        return card;
    }
    private static CardInstance CreateDinosaur(string? abilityKey = null, int size = 2, int health = 5, int attack = 2, KeywordType[]? keywords = null, int cost = 0, long? instanceID = null)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        DinoCardData data = new DinoCardData("Combat rules test dinosaur", TestCardIDs.FromInt((int)id), cost, health, attack, 0, size, -1, "combat-rules-test-dinosaur", (int)TribeType.Tyrannosaurs, new List<string>(), keywords?.ToList() ?? new List<KeywordType>());
        if (abilityKey != null)
        {
            data = data with { AbilityKeys = new[] { abilityKey } };
        }
        return new CardInstance(data, instanceID ?? id);
    }
}
