internal static partial class SmokeTests
{
    private static int _failures;
    private static readonly List<string> _failedTests = new();

    private static void Main()
    {
        Run("Card data and card types", CardDataSmoke);
        Run("Card instance ID generation", CardInstanceIDSmoke);
        Run("Keyword validation and levels", KeywordSmoke);
        Run("Keyword level lookup", KeywordLevelSmoke);
        Run("Trait and Zone validation", TraitAndZoneSmoke);
        Run("Counter validation", CounterSmoke);
        Run("biome adjacency", BiomeSmoke);
        Run("deck operations", DeckSmoke);
        Run("deck search and ordering utilities", DeckUtilitySmoke);
        Run("Card instance state", CardInstanceSmoke);
        Run("Hatchling factory", HatchlingFactorySmoke);
        Run("Hatchling factory validation", HatchlingFactoryValidationSmoke);
        Run("Hatchling zones and lifecycle", HatchlingZoneAndLifecycleSmoke);
        Run("Hatchling counting interactions", HatchlingCountingSmoke);
        Run("Hatchling Nesting", HatchlingNestingSmoke);
        Run("Hatchling Nesting timing", HatchlingNestingTimingSmoke);
        Run("Hatchling biome snapshot", HatchlingBiomeSnapshotSmoke);
        Run("Hatchling counting boundaries", HatchlingCountingBoundarySmoke);
        Run("Hatchling combat boundaries", HatchlingCombatAndTriggerBoundarySmoke);
        Run("Hatchling Nesting reset", HatchlingPartialNestingAndResetSmoke);
        Run("Swallow Whole hand play", SwallowWholeHandPlaySmoke);
        Run("Swallow Whole Biomass replay", SwallowWholeBiomassReplaySmoke);
        Run("Swallow Whole target validation", SwallowWholeTargetValidationSmoke);
        Run("Swallow Whole missing and self target", SwallowWholeMissingAndSelfTargetSmoke);
        Run("Swallow Whole invalid target", SwallowWholeInvalidTargetSmoke);
        Run("Swallow Whole Decompose", SwallowWholeDecomposeSmoke);
        Run("Swallow Whole Hatchling", SwallowWholeHatchlingSmoke);
        Run("Swallow Whole trigger exclusions", SwallowWholeTriggerExclusionsSmoke);
        Run("Swallow Whole repeat and state", SwallowWholeRepeatAndStateClearSmoke);
        Run("Intimidate valid target", IntimidateValidTargetSmoke);
        Run("Intimidate combat boundary", IntimidateCombatBoundarySmoke);
        Run("Intimidate target validation", IntimidateTargetValidationSmoke);
        Run("Intimidate missing target", IntimidateMissingTargetSmoke);
        Run("Intimidate Biomass replay", IntimidateBiomassReplaySmoke);
        Run("Intimidate restriction scope", IntimidateRestrictionScopeSmoke);
        Run("Intimidate existing restriction", IntimidateExistingRestrictionSmoke);
        Run("Intimidate leaving play", IntimidateLeavingPlaySmoke);
        Run("Intimidate interactions", IntimidateInteractionSmoke);
        Run("Attachment setup", AttachmentSetupSmoke);
        Run("Attachment setup validation", AttachmentSetupValidationSmoke);
        Run("Attachment destruction", AttachmentDestructionSmoke);
        Run("Attachment destruction boundaries", AttachmentDestructionBoundariesSmoke);
        Run("Attachment missing owner", AttachmentMissingOwnerSmoke);
        Run("Corrosive Spit attacker", CorrosiveSpitAttackerSmoke);
        Run("Corrosive Spit blocker", CorrosiveSpitBlockerSmoke);
        Run("Corrosive Spit both sides", CorrosiveSpitBothSidesSmoke);
        Run("Corrosive Spit multiple attachments", CorrosiveSpitMultipleAndNonAdaptationSmoke);
        Run("Corrosive Spit no keyword", CorrosiveSpitNoKeywordSmoke);
        Run("Corrosive Spit no Adaptation", CorrosiveSpitNoAdaptationSmoke);
        Run("Corrosive Spit before damage", CorrosiveSpitBeforeDamageSmoke);
        Run("Corrosive Spit invalid block", CorrosiveSpitInvalidBlockSmoke);
        Run("Corrosive Spit Double Strike", CorrosiveSpitDoubleStrikeSmoke);
        Run("Corrosive Spit missing owner", CorrosiveSpitMissingOwnerSmoke);
        Run("Corrosive Spit atomic missing owner", CorrosiveSpitAtomicMissingOwnerSmoke);
        Run("Corrosive Spit repeated cleanup", CorrosiveSpitRepeatedCleanupSmoke);
        Run("Camo state", CamoStateSmoke);
        Run("Camo leaving play", CamoLeavingPlaySmoke);
        Run("Camo attack declaration", CamoAttackDeclarationSmoke);
        Run("Camo attack failures", CamoAttackFailureSmoke);
        Run("Camo block declaration", CamoBlockDeclarationSmoke);
        Run("Camo block failures", CamoBlockFailureSmoke);
        Run("Camo restriction failures", CamoBlockRestrictionFailuresSmoke);
        Run("Camo Fearsome and multiple combatants", CamoFearsomeAndMultipleCombatantsSmoke);
        Run("Camo leaving combat", CamoLeavingCombatSmoke);
        Run("Camo replay", CamoReplaySmoke);
        Run("Card counters", CounterStateSmoke);
        Run("Card attachments and zones", AttachmentAndZoneSmoke);
        Run("Feeder eligibility", FeederEligibilitySmoke);
        Run("Feeder board resolution", FeederBoardResolutionSmoke);
        Run("Feeder timing and lifecycle", FeederTimingAndLifecycleSmoke);
        Run("Runner migration", RunnerMigrationSmoke);
        Run("Runner GameInstance actions", RunnerGameInstanceSmoke);
        Run("Runner boardState actions", RunnerBoardStateSmoke);
        Run("Regeneration", RegenerationSmoke);
        Run("Repair restores armor", RepairRestoresArmorSmoke);
        Run("Repair caps at maximum DEF", RepairCapsAtMaximumDefenseSmoke);
        Run("Repair rejects invalid amounts", RepairRejectsInvalidAmountsSmoke);
        Run("Repair rejects non-dinosaurs", RepairRejectsNonDinosaurSmoke);
        Run("Repair preserves DEF penalties", RepairDoesNotRemoveDefensePenaltySmoke);
        Run("Repair resets after leaving play", RepairResetsAfterLeavingPlaySmoke);
        Run("Repair friendly same biome", RepairFriendlySameBiomeSmoke);
        Run("Repair opposing same biome", RepairOpposingSameBiomeSmoke);
        Run("Repair rejects other biome", RepairRejectsOtherBiomeSmoke);
        Run("Repair rejects source without keyword", RepairRejectsSourceWithoutKeywordSmoke);
        Run("Repair rejects opponent source", RepairRejectsOpponentSourceSmoke);
        Run("Repair rejects outside Main", RepairRejectsOutsideMainSmoke);
        Run("Repair level two", RepairLevelTwoSmoke);
        Run("board state", BoardSmoke);
        Run("board rejection paths", BoardRejectionSmoke);
        Run("Aquatic entry biome", AquaticEntryBiomeSmoke);
        Run("Base biome environments", BaseBiomeEnvironmentSmoke);
        Run("Aquatic entry matrix", AquaticEntryMatrixSmoke);
        Run("Aquatic migration environment", AquaticMigrationEnvironmentSmoke);
        Run("board combat lifecycle", BoardCombatLifecycleSmoke);
        Run("board regeneration resolution", BoardRegenerationSmoke);
        Run("board regeneration from Bleed", BoardRegenerationFromBleedSmoke);
        Run("board regeneration overkill", BoardRegenerationOverkillSmoke);
        Run("Player state", PlayerSmoke);
        Run("Player draw and turn state", PlayerTurnSmoke);
        Run("Game instance lifecycle", GameInstanceSmoke);
        Run("Game card play and migration", GameCardActionSmoke);
        Run("Aquatic PlayCard refund", AquaticPlayCardRefundSmoke);
        Run("Aquatic Ambush activation", AquaticAmbushActivationSmoke);
        Run("Aquatic Ambush lifecycle", AquaticAmbushLifecycleSmoke);
        Run("Aquatic Ambush combat", AquaticAmbushCombatSmoke);
        Run("Aquatic Ambush Double Strike", AquaticAmbushDoubleStrikeSmoke);
        Run("Aquatic Ambush Runner", AquaticAmbushRunnerSmoke);
        Run("Aquatic Ambush eligibility", AquaticAmbushEligibilitySmoke);
        Run("Aquatic Ambush directional migration", AquaticAmbushDirectionalMigrationSmoke);
        Run("Aquatic Ambush blocking", AquaticAmbushBlockingSmoke);
        Run("Aquatic Ambush consumption boundaries", AquaticAmbushConsumptionBoundarySmoke);
        Run("Aquatic Ambush multi-blocker", AquaticAmbushMultiBlockerSmoke);
        Run("Aquatic Ambush printed Puncture", AquaticAmbushPrintedPunctureSmoke);
        Run("Aquatic Ambush re-entry", AquaticAmbushReentrySmoke);
        Run("Aquatic Ambush Wetlands re-entry", AquaticAmbushWetlandsReentrySmoke);
        Run("Aquatic Ambush no stacking", AquaticAmbushDoesNotStackSmoke);
        Run("Aquatic Ambush keyword removal", AquaticAmbushKeywordRemovalSmoke);
        Run("Aquatic Ambush block then attack", AquaticAmbushBlockThenAttackSmoke);
        Run("Aquatic Ambush Double Strike Stampede", AquaticAmbushDoubleStrikeStampedeSmoke);
        Run("Aquatic Ambush combat removal", AquaticAmbushCombatRemovalSmoke);
        Run("Aquatic Ambush Runner after migration", AquaticAmbushRunnerAfterMigrationSmoke);
        Run("Aquatic Ambush printed Puncture damage", AquaticAmbushPrintedPunctureDamageSmoke);
        Run("Bone Collector thresholds", BoneCollectorThresholdSmoke);
        Run("Bone Collector ownership and raw DEF", BoneCollectorOwnershipAndRawDefenseSmoke);
        Run("Bone Collector dynamic DEF", BoneCollectorDynamicDefenseSmoke);
        Run("Bone Collector armor and lifecycle", BoneCollectorArmorAndLifecycleSmoke);
        Run("Bone Collector Tarpit removal and keyword", BoneCollectorTarpitRemovalAndKeywordSmoke);
        Run("Bone Collector card types", BoneCollectorCountsCardsSmoke);
        Run("Bone Collector multiple collectors", BoneCollectorMultipleCollectorsSmoke);
        Run("Bone Collector combat DEF", BoneCollectorCombatDefenseSmoke);
        Run("Herd bonus thresholds", HerdBonusThresholdSmoke);
        Run("Herd ownership and biome", HerdOwnershipAndBiomeSmoke);
        Run("Herd dynamic lifecycle", HerdDynamicLifecycleSmoke);
        Run("Herd combat calculation", HerdCombatCalculationSmoke);
        Run("Herd no cap and raw DEF", HerdNoCapAndRawDefenseSmoke);
        Run("Herd keyword lifecycle", HerdKeywordLifecycleSmoke);
        Run("Herd re-entry and zones", HerdReentryAndZoneSmoke);
        Run("Herd combat keyword composition", HerdCombatKeywordCompositionSmoke);
        Run("Herd dynamic damage timing", HerdDynamicDamageTimingSmoke);
        Run("Herd stat composition", HerdStatCompositionSmoke);
        Run("Pack Animal bonus", PackAnimalBonusSmoke);
        Run("Pack Animal scope", PackAnimalScopeSmoke);
        Run("Pack Animal migration and lifecycle", PackAnimalMigrationAndLifecycleSmoke);
        Run("Pack Animal combat", PackAnimalCombatSmoke);
        Run("Pack Animal no cap and raw ATK", PackAnimalNoCapAndRawAttackSmoke);
        Run("Pack Animal keyword lifecycle", PackAnimalKeywordLifecycleSmoke);
        Run("Pack Animal re-entry and zones", PackAnimalReentryAndZonesSmoke);
        Run("Pack Animal stat composition", PackAnimalStatCompositionSmoke);
        Run("Pack Animal attack floor", PackAnimalAttackFloorSmoke);
        Run("Pack Animal dynamic damage timing", PackAnimalDynamicDamageTimingSmoke);
        Run("Pack Animal combat keyword composition", PackAnimalCombatKeywordCompositionSmoke);
        Run("Territorial lone bonus", TerritorialLoneBonusSmoke);
        Run("Territorial same-biome controller", TerritorialSameBiomeControllerSmoke);
        Run("Territorial opponent and biome", TerritorialOpponentAndBiomeSmoke);
        Run("Territorial migration restoration", TerritorialMigrationRestoresBonusSmoke);
        Run("Territorial combat calculations", TerritorialCombatCalculationsSmoke);
        Run("Territorial multiple cards", TerritorialMultipleCardsSmoke);
        Run("Territorial keyword lifecycle", TerritorialKeywordLifecycleSmoke);
        Run("Territorial re-entry", TerritorialReentrySmoke);
        Run("Territorial stat composition", TerritorialStatCompositionSmoke);
        Run("Territorial damage timing", TerritorialDamageTimingSmoke);
        Run("Territorial combined combat", TerritorialCombinedCombatSmoke);
        Run("Scavenge healing and exile", ScavengeHealsAndExilesSmoke);
        Run("Scavenge restrictions", ScavengeRestrictionsSmoke);
        Run("Scavenge controller and turn limits", ScavengeControllerAndTurnSmoke);
        Run("Scavenge cap and reset", ScavengeCapAndResetSmoke);
        Run("Biomass placement", BiomassPlacementSmoke);
        Run("Biomass production", BiomassProductionSmoke);
        Run("Biomass untap and ownership", BiomassUntapOwnershipSmoke);
        Run("Biomass replay restrictions", BiomassReplayRestrictionsSmoke);
        Run("Biomass replay state restrictions", BiomassReplayStateRestrictionsSmoke);
        Run("Biomass replay cost and failure", BiomassReplayCostAndFailureSmoke);
        Run("Biomass replay entry rules", BiomassReplayEntryRulesSmoke);
        Run("Biomass replay phase and ownership", BiomassReplayPhaseOwnershipAndGameStateSmoke);
        Run("Biomass replay duplicate state", BiomassReplayDuplicateStateSmoke);
        Run("Biomass effect placement", BiomassEffectPlacementSmoke);
        Run("Biomass keyword mutation", BiomassKeywordMutationSmoke);
        Run("Biomass mixed payment", BiomassMixedPaymentSmoke);
        Run("Biomass leaving row", BiomassLeavingRowSmoke);
        Run("Biomass turn boundary", BiomassTurnBoundarySmoke);
        Run("Biomass zero-cost replay", BiomassZeroCostReplaySmoke);
        Run("Decompose boardState transfer", DecomposeBoardTransferSmoke);
        Run("Decompose collected transfer", DecomposeCollectedTransferSmoke);
        Run("Decompose keyword and ownership", DecomposeKeywordAndOwnershipSmoke);
        Run("Decompose combat lethal", DecomposeCombatLethalSmoke);
        Run("Decompose Poison threshold", DecomposePoisonThresholdSmoke);
        Run("Decompose Upkeep death", DecomposeUpkeepDeathSmoke);
        Run("Decompose single transfer", DecomposeSingleTransferSmoke);
        Run("Death Throes blocker combat", DeathThroesBlockerCombatSmoke);
        Run("Death Throes printed attack", DeathThroesUsesPrintedAttackSmoke);
        Run("Death Throes attacker combat", DeathThroesAttackerCombatSmoke);
        Run("Death Throes contributor", DeathThroesOnlyDamagesContributorSmoke);
        Run("Death Throes non-combat exclusions", DeathThroesNonCombatExclusionsSmoke);
        Run("Death Throes secondary chain", DeathThroesSecondaryChainSmoke);
        Run("Death Throes Regeneration", DeathThroesRegenerationSmoke);
        Run("Death Throes friendly source", DeathThroesRejectsFriendlySourceSmoke);
        Run("Death Throes duplicate resolution", DeathThroesDoesNotResolveTwiceSmoke);
        Run("Death Throes unavailable source", DeathThroesUnavailableSourceSmoke);
        Run("Death Throes Double Strike", DeathThroesDoubleStrikeSmoke);
        Run("Death Throes zero printed attack", DeathThroesZeroPrintedAttackSmoke);
        Run("Death Throes Thick Hide", DeathThroesThickHideSmoke);
        Run("Death Throes Decompose", DeathThroesDecomposeSmoke);
        Run("Death Throes Gorge ordering", DeathThroesGorgeOrderingSmoke);
        Run("Death Throes Stampede", DeathThroesStampedeSmoke);
        Run("Death Throes combat modifiers", DeathThroesCombatModifierSmoke);
        Run("Death Throes source triggers", DeathThroesSourceDamageTriggerSmoke);
        Run("Death Throes Fearsome choice", DeathThroesFearsomeChoiceSmoke);
        Run("Constructor validation", ConstructorValidationSmoke);
        Run("Combat resolver validation", CombatResolverValidationSmoke);
        Run("Finish blocker declaration lifecycle", FinishBlockerDeclarationLifecycleSmoke);
        Run("Finish blocker declaration ended game", FinishBlockerDeclarationEndedGameSmoke);
        Run("Null attacker rejection", NullAttackerRejectionSmoke);
        Run("Card Zone constants", CardZoneConstantsSmoke);
        Run("Unblocked combat", UnblockedCombatSmoke);
        Run("Blocked combat", BlockedCombatSmoke);
        Run("Combat rejection paths", CombatRejectionSmoke);
        Run("Combat damage and lethal cleanup", CombatDamageSmoke);
        Run("Combat attack legality", CombatAttackLegalitySmoke);
        Run("Combat Ectotherm hot biome", CombatEctothermHotSmoke);
        Run("Combat Ectotherm migration temperature", CombatEctothermMigrationTemperatureSmoke);
        Run("Combat temperature edge cases", CombatTemperatureEdgeCasesSmoke);
        Run("Combat hot-biome effective damage", CombatHotBiomeEffectiveDamageSmoke);
        Run("Combat hot-biome Double Strike", CombatHotBiomeDoubleStrikeSmoke);
        Run("Combat hot-biome Stampede", CombatHotBiomeStampedeSmoke);
        Run("Combat hot-biome Puncture", CombatHotBiomePunctureSmoke);
        Run("Combat Ectotherm neutral biomes", CombatEctothermNeutralBiomesSmoke);
        Run("Combat Endotherm", CombatEndothermSmoke);
        Run("Combat Puncture damage", CombatPunctureSmoke);
        Run("Combat Stampede damage", CombatStampedeSmoke);
        Run("Combat Fearsome blocking", CombatFearsomeSmoke);
        Run("Fearsome multi-blocker damage assignment", FearsomeMultiBlockerDamageSmoke);
        Run("Combat Crush 1 armor damage", CombatCrushOneSmoke);
        Run("Combat Crush 5 armor damage", CombatCrushFiveSmoke);
        Run("Combat Flying restriction", CombatFlyingRestrictionSmoke);
        Run("Combat Reach blocking", CombatReachSmoke);
        Run("Combat Flying blocker", CombatFlyingBlockerSmoke);
        Run("Combat Reach biome boundary", CombatReachBiomeBoundarySmoke);
        Run("Combat Aquatic blocking restriction", CombatAquaticBlockingSmoke);
        Run("Combat Aquatic outside Wetlands", CombatAquaticOutsideWetlandsSmoke);
        Run("Combat Amphibious override", CombatAmphibiousOverrideSmoke);
        Run("Combat Spiked declaration damage", CombatSpikedDeclarationDamageSmoke);
        Run("Combat Spiked lethal timing", CombatSpikedKillsBeforeCombatDamageSmoke);
        Run("Combat Bleed trigger", CombatBleedTriggerSmoke);
        Run("Combat Bleed DEF absorption", CombatBleedDefenseAbsorptionSmoke);
        Run("Combat Bleed non-stacking", CombatBleedDoesNotStackSmoke);
        Run("Combat Bleed lethal target cleanup", CombatBleedLethalTargetCleanupSmoke);
        Run("Combat Bleed blocker direction", CombatBleedBlockerDirectionSmoke);
        Run("Bleed Upkeep ignores DEF", BleedUpkeepIgnoresDefenseSmoke);
        Run("Combat Venomous trigger", CombatVenomousTriggerSmoke);
        Run("Combat Venomous DEF absorption", CombatVenomousDefenseAbsorptionSmoke);
        Run("Combat Venomous levels", CombatVenomousLevelSmoke);
        Run("Combat Poisonous trait gate", CombatPoisonousTraitGateSmoke);
        Run("Combat Poisonous non-Carnivore gate", CombatPoisonousNonCarnivoreSmoke);
        Run("Combat Poisonous levels", CombatPoisonousLevelSmoke);
        Run("Combat Poison Immune", CombatPoisonImmuneSmoke);
        Run("Combat Poison threshold", CombatPoisonThresholdSmoke);
        Run("Combat Thick Hide prevents Bleed", CombatThickHideBleedSmoke);
        Run("Combat Thick Hide prevents Venomous", CombatThickHideVenomousTargetSmoke);
        Run("Combat Thick Hide attacker Venomous", CombatThickHideVenomousAttackerSmoke);
        Run("Combat Gorge attacker", CombatGorgeAttackerSmoke);
        Run("Combat Gorge blocker", CombatGorgeBlockerSmoke);
        Run("Combat Gorge maximum health", CombatGorgeMaximumHealthSmoke);
        Run("Combat Gorge nonlethal boundary", CombatGorgeNonlethalSmoke);
        Run("Combat Gorge unblocked boundary", CombatGorgeUnblockedSmoke);
        Run("Combat Gorge multiple kills", CombatGorgeMultipleKillsSmoke);
        Run("Combat Gorge Thick Hide", CombatGorgeThickHideSmoke);
        Run("Combat Gorge mutual lethal", CombatGorgeMutualLethalSmoke);
        Run("Combat Double Strike attacker", CombatDoubleStrikeAttackerSmoke);
        Run("Combat normal attacker once", CombatDoubleStrikeNormalAttackerOnceSmoke);
        Run("Combat Double Strike attacker first-hit death", CombatDoubleStrikeAttackerDiesAfterFirstHitSmoke);
        Run("Combat Double Strike blocker", CombatDoubleStrikeBlockerSmoke);
        Run("Combat Double Strike rounding", CombatDoubleStrikeRoundingSmoke);
        Run("Combat Double Strike damage triggers", CombatDoubleStrikeDamageTriggersSmoke);
        Run("Combat Double Strike locked assignments", CombatDoubleStrikeLockedAssignmentsSmoke);
        Run("Combat Double Strike zero second hit", CombatDoubleStrikeZeroSecondHitSmoke);
        Run("Combat Double Strike dead blocker reassignment", CombatDoubleStrikeDeadBlockerNotReassignedSmoke);
        Run("Combat Double Strike dead attacker second hit", CombatDoubleStrikeDeadAttackerSecondHitSmoke);
        Run("Combat Double Strike second-hit idempotence", CombatDoubleStrikeSecondHitIdempotenceSmoke);
        Run("Combat Double Strike Puncture", CombatDoubleStrikePunctureSmoke);
        Run("Combat Double Strike Crush", CombatDoubleStrikeCrushSmoke);
        Run("Combat Double Strike Spiked", CombatDoubleStrikeSpikedSmoke);
        Run("Combat Double Strike versus Double Strike", CombatDoubleStrikeVsDoubleStrikeSmoke);
        Run("Combat Double Strike Thick Hide", CombatDoubleStrikeThickHideSmoke);
        Run("Combat tapped blocker restriction", CombatTappedBlockerSmoke);
        Run("Combat Apex blocking restriction", CombatApexBlockingSmoke);
        Run("Combat rules boundaries", CombatRulesBoundarySmoke);

        Console.WriteLine();
        if (_failures == 0)
        {
            WriteStatus("[PASS]", ConsoleColor.Green, "all smoke tests passed");
        }
        else
        {
            WriteStatus("[FAIL]", ConsoleColor.Red, $"{_failures} smoke test group(s) failed");
            Console.WriteLine();
            Console.WriteLine("Failed tests:");
            foreach (var failedTest in _failedTests)
            {
                WriteStatus("[FAIL]", ConsoleColor.Red, failedTest);
            }
        }
        Environment.ExitCode = _failures == 0 ? 0 : 1;
    }

    private static void Run(string name, Action test)
    {
        try
        {
            test();
            WriteStatus("[PASS]", ConsoleColor.Green, name);
        }
        catch (Exception exception)
        {
            _failures++;
            _failedTests.Add($"{name}: {exception.Message}");
            WriteStatus("[FAIL]", ConsoleColor.Red, $"{name}: {exception.Message}");
        }
    }

    private static void WriteStatus(string status, ConsoleColor color, string message)
    {
        Console.ForegroundColor = color;
        Console.Write(status);
        Console.ResetColor();
        Console.WriteLine($" {message}");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
