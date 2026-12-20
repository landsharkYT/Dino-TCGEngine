using System.Reflection;
using Xunit;

public sealed class HistoricalSmokeTests
{
    [Fact(DisplayName = "AquaticAmbushActivationSmoke")]
    public void AquaticAmbushActivationSmoke() => Invoke("AquaticAmbushActivationSmoke");

    [Fact(DisplayName = "AquaticAmbushBlockThenAttackSmoke")]
    public void AquaticAmbushBlockThenAttackSmoke() => Invoke("AquaticAmbushBlockThenAttackSmoke");

    [Fact(DisplayName = "AquaticAmbushBlockingSmoke")]
    public void AquaticAmbushBlockingSmoke() => Invoke("AquaticAmbushBlockingSmoke");

    [Fact(DisplayName = "AquaticAmbushCombatRemovalSmoke")]
    public void AquaticAmbushCombatRemovalSmoke() => Invoke("AquaticAmbushCombatRemovalSmoke");

    [Fact(DisplayName = "AquaticAmbushCombatSmoke")]
    public void AquaticAmbushCombatSmoke() => Invoke("AquaticAmbushCombatSmoke");

    [Fact(DisplayName = "AquaticAmbushConsumptionBoundarySmoke")]
    public void AquaticAmbushConsumptionBoundarySmoke() => Invoke("AquaticAmbushConsumptionBoundarySmoke");

    [Fact(DisplayName = "AquaticAmbushDirectionalMigrationSmoke")]
    public void AquaticAmbushDirectionalMigrationSmoke() => Invoke("AquaticAmbushDirectionalMigrationSmoke");

    [Fact(DisplayName = "AquaticAmbushDoesNotStackSmoke")]
    public void AquaticAmbushDoesNotStackSmoke() => Invoke("AquaticAmbushDoesNotStackSmoke");

    [Fact(DisplayName = "AquaticAmbushDoubleStrikeSmoke")]
    public void AquaticAmbushDoubleStrikeSmoke() => Invoke("AquaticAmbushDoubleStrikeSmoke");

    [Fact(DisplayName = "AquaticAmbushDoubleStrikeStampedeSmoke")]
    public void AquaticAmbushDoubleStrikeStampedeSmoke() => Invoke("AquaticAmbushDoubleStrikeStampedeSmoke");

    [Fact(DisplayName = "AquaticAmbushEligibilitySmoke")]
    public void AquaticAmbushEligibilitySmoke() => Invoke("AquaticAmbushEligibilitySmoke");

    [Fact(DisplayName = "AquaticAmbushKeywordRemovalSmoke")]
    public void AquaticAmbushKeywordRemovalSmoke() => Invoke("AquaticAmbushKeywordRemovalSmoke");

    [Fact(DisplayName = "AquaticAmbushLifecycleSmoke")]
    public void AquaticAmbushLifecycleSmoke() => Invoke("AquaticAmbushLifecycleSmoke");

    [Fact(DisplayName = "AquaticAmbushMultiBlockerSmoke")]
    public void AquaticAmbushMultiBlockerSmoke() => Invoke("AquaticAmbushMultiBlockerSmoke");

    [Fact(DisplayName = "AquaticAmbushPrintedPunctureDamageSmoke")]
    public void AquaticAmbushPrintedPunctureDamageSmoke() => Invoke("AquaticAmbushPrintedPunctureDamageSmoke");

    [Fact(DisplayName = "AquaticAmbushPrintedPunctureSmoke")]
    public void AquaticAmbushPrintedPunctureSmoke() => Invoke("AquaticAmbushPrintedPunctureSmoke");

    [Fact(DisplayName = "AquaticAmbushReentrySmoke")]
    public void AquaticAmbushReentrySmoke() => Invoke("AquaticAmbushReentrySmoke");

    [Fact(DisplayName = "AquaticAmbushRunnerAfterMigrationSmoke")]
    public void AquaticAmbushRunnerAfterMigrationSmoke() => Invoke("AquaticAmbushRunnerAfterMigrationSmoke");

    [Fact(DisplayName = "AquaticAmbushRunnerSmoke")]
    public void AquaticAmbushRunnerSmoke() => Invoke("AquaticAmbushRunnerSmoke");

    [Fact(DisplayName = "AquaticAmbushWetlandsReentrySmoke")]
    public void AquaticAmbushWetlandsReentrySmoke() => Invoke("AquaticAmbushWetlandsReentrySmoke");

    [Fact(DisplayName = "AquaticEntryBiomeSmoke")]
    public void AquaticEntryBiomeSmoke() => Invoke("AquaticEntryBiomeSmoke");

    [Fact(DisplayName = "AquaticEntryMatrixSmoke")]
    public void AquaticEntryMatrixSmoke() => Invoke("AquaticEntryMatrixSmoke");

    [Fact(DisplayName = "AquaticMigrationEnvironmentSmoke")]
    public void AquaticMigrationEnvironmentSmoke() => Invoke("AquaticMigrationEnvironmentSmoke");

    [Fact(DisplayName = "AquaticPlayCardRefundSmoke")]
    public void AquaticPlayCardRefundSmoke() => Invoke("AquaticPlayCardRefundSmoke");

    [Fact(DisplayName = "AttachmentAndZoneSmoke")]
    public void AttachmentAndZoneSmoke() => Invoke("AttachmentAndZoneSmoke");

    [Fact(DisplayName = "AttachmentDestructionBoundariesSmoke")]
    public void AttachmentDestructionBoundariesSmoke() => Invoke("AttachmentDestructionBoundariesSmoke");

    [Fact(DisplayName = "AttachmentDestructionSmoke")]
    public void AttachmentDestructionSmoke() => Invoke("AttachmentDestructionSmoke");

    [Fact(DisplayName = "AttachmentMissingOwnerSmoke")]
    public void AttachmentMissingOwnerSmoke() => Invoke("AttachmentMissingOwnerSmoke");

    [Fact(DisplayName = "AttachmentFailureAtomicitySmoke")]
    public void AttachmentFailureAtomicitySmoke() => Invoke("AttachmentFailureAtomicitySmoke");

    [Fact(DisplayName = "AttachmentLifecycleTransitionSmoke")]
    public void AttachmentLifecycleTransitionSmoke() => Invoke("AttachmentLifecycleTransitionSmoke");

    [Fact(DisplayName = "AttachmentPreservationSmoke")]
    public void AttachmentPreservationSmoke() => Invoke("AttachmentPreservationSmoke");

    [Fact(DisplayName = "AttachmentDuplicateAndHostValidationSmoke")]
    public void AttachmentDuplicateAndHostValidationSmoke() => Invoke("AttachmentDuplicateAndHostValidationSmoke");

    [Fact(DisplayName = "AttachmentDirectRemovalCleanupSmoke")]
    public void AttachmentDirectRemovalCleanupSmoke() => Invoke("AttachmentDirectRemovalCleanupSmoke");

    [Fact(DisplayName = "AttachmentStateIsolationSmoke")]
    public void AttachmentStateIsolationSmoke() => Invoke("AttachmentStateIsolationSmoke");

    [Fact(DisplayName = "AttachmentSetupSmoke")]
    public void AttachmentSetupSmoke() => Invoke("AttachmentSetupSmoke");

    [Fact(DisplayName = "AttachmentSetupValidationSmoke")]
    public void AttachmentSetupValidationSmoke() => Invoke("AttachmentSetupValidationSmoke");

    [Fact(DisplayName = "DeckListSmoke")]
    public void DeckListSmoke() => Invoke("DeckListSmoke");

    [Fact(DisplayName = "DeckValidationSizeAndCopyLimitsSmoke")]
    public void DeckValidationSizeAndCopyLimitsSmoke() => Invoke("DeckValidationSizeAndCopyLimitsSmoke");

    [Fact(DisplayName = "DeckValidationNonDinosaurLimitsSmoke")]
    public void DeckValidationNonDinosaurLimitsSmoke() => Invoke("DeckValidationNonDinosaurLimitsSmoke");

    [Fact(DisplayName = "DeckValidationCatalogAndErrorsSmoke")]
    public void DeckValidationCatalogAndErrorsSmoke() => Invoke("DeckValidationCatalogAndErrorsSmoke");

    [Fact(DisplayName = "DeckBuilderBasicSmoke")]
    public void DeckBuilderBasicSmoke() => Invoke("DeckBuilderBasicSmoke");

    [Fact(DisplayName = "DeckBuilderFailureAndNullSafetySmoke")]
    public void DeckBuilderFailureAndNullSafetySmoke() => Invoke("DeckBuilderFailureAndNullSafetySmoke");

    [Fact(DisplayName = "DeckBuilderIdentityAndMetadataSmoke")]
    public void DeckBuilderIdentityAndMetadataSmoke() => Invoke("DeckBuilderIdentityAndMetadataSmoke");

    [Fact(DisplayName = "DeckBuilderIdentityIsolationSmoke")]
    public void DeckBuilderIdentityIsolationSmoke() => Invoke("DeckBuilderIdentityIsolationSmoke");

    [Fact(DisplayName = "DeckPipelineSmoke")]
    public void DeckPipelineSmoke() => Invoke("DeckPipelineSmoke");

    [Fact(DisplayName = "DeckPipelineDeckOperationsSmoke")]
    public void DeckPipelineDeckOperationsSmoke() => Invoke("DeckPipelineDeckOperationsSmoke");

    [Fact(DisplayName = "DeckPipelineInvalidDefinitionsSmoke")]
    public void DeckPipelineInvalidDefinitionsSmoke() => Invoke("DeckPipelineInvalidDefinitionsSmoke");

    [Fact(DisplayName = "CardFactoryCreatesDinosaurSmoke")]
    public void CardFactoryCreatesDinosaurSmoke() => Invoke("CardFactoryCreatesDinosaurSmoke");

    [Fact(DisplayName = "CardFactoryCreatesEffectCardsSmoke")]
    public void CardFactoryCreatesEffectCardsSmoke() => Invoke("CardFactoryCreatesEffectCardsSmoke");

    [Fact(DisplayName = "CardFactoryValidationSmoke")]
    public void CardFactoryValidationSmoke() => Invoke("CardFactoryValidationSmoke");

    [Fact(DisplayName = "CardFactoryFeatureMappingSmoke")]
    public void CardFactoryFeatureMappingSmoke() => Invoke("CardFactoryFeatureMappingSmoke");

    [Fact(DisplayName = "CardFactoryAllowsNonDinosaurWithoutDinoDataSmoke")]
    public void CardFactoryAllowsNonDinosaurWithoutDinoDataSmoke() => Invoke("CardFactoryAllowsNonDinosaurWithoutDinoDataSmoke");

    [Fact(DisplayName = "CardFactoryCreatesIndependentInstancesSmoke")]
    public void CardFactoryCreatesIndependentInstancesSmoke() => Invoke("CardFactoryCreatesIndependentInstancesSmoke");

    [Fact(DisplayName = "CardFactoryGameplayCompatibilitySmoke")]
    public void CardFactoryGameplayCompatibilitySmoke() => Invoke("CardFactoryGameplayCompatibilitySmoke");

    [Fact(DisplayName = "BaseBiomeEnvironmentSmoke")]
    public void BaseBiomeEnvironmentSmoke() => Invoke("BaseBiomeEnvironmentSmoke");

    [Fact(DisplayName = "BiomassEffectPlacementSmoke")]
    public void BiomassEffectPlacementSmoke() => Invoke("BiomassEffectPlacementSmoke");

    [Fact(DisplayName = "BiomassKeywordMutationSmoke")]
    public void BiomassKeywordMutationSmoke() => Invoke("BiomassKeywordMutationSmoke");

    [Fact(DisplayName = "BiomassLeavingRowSmoke")]
    public void BiomassLeavingRowSmoke() => Invoke("BiomassLeavingRowSmoke");

    [Fact(DisplayName = "BiomassMixedPaymentSmoke")]
    public void BiomassMixedPaymentSmoke() => Invoke("BiomassMixedPaymentSmoke");

    [Fact(DisplayName = "BiomassPlacementSmoke")]
    public void BiomassPlacementSmoke() => Invoke("BiomassPlacementSmoke");

    [Fact(DisplayName = "BiomassProductionSmoke")]
    public void BiomassProductionSmoke() => Invoke("BiomassProductionSmoke");

    [Fact(DisplayName = "BiomassReplayCostAndFailureSmoke")]
    public void BiomassReplayCostAndFailureSmoke() => Invoke("BiomassReplayCostAndFailureSmoke");

    [Fact(DisplayName = "BiomassReplayDuplicateStateSmoke")]
    public void BiomassReplayDuplicateStateSmoke() => Invoke("BiomassReplayDuplicateStateSmoke");

    [Fact(DisplayName = "BiomassReplayEntryRulesSmoke")]
    public void BiomassReplayEntryRulesSmoke() => Invoke("BiomassReplayEntryRulesSmoke");

    [Fact(DisplayName = "BiomassReplayPhaseOwnershipAndGameStateSmoke")]
    public void BiomassReplayPhaseOwnershipAndGameStateSmoke() => Invoke("BiomassReplayPhaseOwnershipAndGameStateSmoke");

    [Fact(DisplayName = "BiomassReplayRestrictionsSmoke")]
    public void BiomassReplayRestrictionsSmoke() => Invoke("BiomassReplayRestrictionsSmoke");

    [Fact(DisplayName = "BiomassReplayStateRestrictionsSmoke")]
    public void BiomassReplayStateRestrictionsSmoke() => Invoke("BiomassReplayStateRestrictionsSmoke");

    [Fact(DisplayName = "BiomassTurnBoundarySmoke")]
    public void BiomassTurnBoundarySmoke() => Invoke("BiomassTurnBoundarySmoke");

    [Fact(DisplayName = "BiomassUntapOwnershipSmoke")]
    public void BiomassUntapOwnershipSmoke() => Invoke("BiomassUntapOwnershipSmoke");

    [Fact(DisplayName = "BiomassZeroCostReplaySmoke")]
    public void BiomassZeroCostReplaySmoke() => Invoke("BiomassZeroCostReplaySmoke");

    [Fact(DisplayName = "BiomeSmoke")]
    public void BiomeSmoke() => Invoke("BiomeSmoke");

    [Fact(DisplayName = "BleedUpkeepIgnoresDefenseSmoke")]
    public void BleedUpkeepIgnoresDefenseSmoke() => Invoke("BleedUpkeepIgnoresDefenseSmoke");

    [Fact(DisplayName = "BlockedCombatSmoke")]
    public void BlockedCombatSmoke() => Invoke("BlockedCombatSmoke");

    [Fact(DisplayName = "BoardCombatLifecycleSmoke")]
    public void BoardCombatLifecycleSmoke() => Invoke("BoardCombatLifecycleSmoke");

    [Fact(DisplayName = "BoardRegenerationFromBleedSmoke")]
    public void BoardRegenerationFromBleedSmoke() => Invoke("BoardRegenerationFromBleedSmoke");

    [Fact(DisplayName = "BoardRegenerationOverkillSmoke")]
    public void BoardRegenerationOverkillSmoke() => Invoke("BoardRegenerationOverkillSmoke");

    [Fact(DisplayName = "BoardRegenerationSmoke")]
    public void BoardRegenerationSmoke() => Invoke("BoardRegenerationSmoke");

    [Fact(DisplayName = "BoardRejectionSmoke")]
    public void BoardRejectionSmoke() => Invoke("BoardRejectionSmoke");

    [Fact(DisplayName = "BoardSmoke")]
    public void BoardSmoke() => Invoke("BoardSmoke");

    [Fact(DisplayName = "BoneCollectorArmorAndLifecycleSmoke")]
    public void BoneCollectorArmorAndLifecycleSmoke() => Invoke("BoneCollectorArmorAndLifecycleSmoke");

    [Fact(DisplayName = "BoneCollectorCombatDefenseSmoke")]
    public void BoneCollectorCombatDefenseSmoke() => Invoke("BoneCollectorCombatDefenseSmoke");

    [Fact(DisplayName = "BoneCollectorCountsCardsSmoke")]
    public void BoneCollectorCountsCardsSmoke() => Invoke("BoneCollectorCountsCardsSmoke");

    [Fact(DisplayName = "BoneCollectorDynamicDefenseSmoke")]
    public void BoneCollectorDynamicDefenseSmoke() => Invoke("BoneCollectorDynamicDefenseSmoke");

    [Fact(DisplayName = "BoneCollectorMultipleCollectorsSmoke")]
    public void BoneCollectorMultipleCollectorsSmoke() => Invoke("BoneCollectorMultipleCollectorsSmoke");

    [Fact(DisplayName = "BoneCollectorOwnershipAndRawDefenseSmoke")]
    public void BoneCollectorOwnershipAndRawDefenseSmoke() => Invoke("BoneCollectorOwnershipAndRawDefenseSmoke");

    [Fact(DisplayName = "BoneCollectorTarpitRemovalAndKeywordSmoke")]
    public void BoneCollectorTarpitRemovalAndKeywordSmoke() => Invoke("BoneCollectorTarpitRemovalAndKeywordSmoke");

    [Fact(DisplayName = "BoneCollectorThresholdSmoke")]
    public void BoneCollectorThresholdSmoke() => Invoke("BoneCollectorThresholdSmoke");

    [Fact(DisplayName = "CamoAttackDeclarationSmoke")]
    public void CamoAttackDeclarationSmoke() => Invoke("CamoAttackDeclarationSmoke");

    [Fact(DisplayName = "CamoAttackFailureSmoke")]
    public void CamoAttackFailureSmoke() => Invoke("CamoAttackFailureSmoke");

    [Fact(DisplayName = "CamoBlockDeclarationSmoke")]
    public void CamoBlockDeclarationSmoke() => Invoke("CamoBlockDeclarationSmoke");

    [Fact(DisplayName = "CamoBlockFailureSmoke")]
    public void CamoBlockFailureSmoke() => Invoke("CamoBlockFailureSmoke");

    [Fact(DisplayName = "CamoBlockRestrictionFailuresSmoke")]
    public void CamoBlockRestrictionFailuresSmoke() => Invoke("CamoBlockRestrictionFailuresSmoke");

    [Fact(DisplayName = "CamoFearsomeAndMultipleCombatantsSmoke")]
    public void CamoFearsomeAndMultipleCombatantsSmoke() => Invoke("CamoFearsomeAndMultipleCombatantsSmoke");

    [Fact(DisplayName = "CamoLeavingCombatSmoke")]
    public void CamoLeavingCombatSmoke() => Invoke("CamoLeavingCombatSmoke");

    [Fact(DisplayName = "CamoLeavingPlaySmoke")]
    public void CamoLeavingPlaySmoke() => Invoke("CamoLeavingPlaySmoke");

    [Fact(DisplayName = "CamoReplaySmoke")]
    public void CamoReplaySmoke() => Invoke("CamoReplaySmoke");

    [Fact(DisplayName = "CamoStateSmoke")]
    public void CamoStateSmoke() => Invoke("CamoStateSmoke");

    [Fact(DisplayName = "CardDataSmoke")]
    public void CardDataSmoke() => Invoke("CardDataSmoke");

    [Fact(DisplayName = "CardInstanceIDSmoke")]
    public void CardInstanceIDSmoke() => Invoke("CardInstanceIDSmoke");

    [Fact(DisplayName = "CardInstanceSmoke")]
    public void CardInstanceSmoke() => Invoke("CardInstanceSmoke");

    [Fact(DisplayName = "CardZoneConstantsSmoke")]
    public void CardZoneConstantsSmoke() => Invoke("CardZoneConstantsSmoke");

    [Fact(DisplayName = "CombatAmphibiousOverrideSmoke")]
    public void CombatAmphibiousOverrideSmoke() => Invoke("CombatAmphibiousOverrideSmoke");

    [Fact(DisplayName = "CombatApexBlockingSmoke")]
    public void CombatApexBlockingSmoke() => Invoke("CombatApexBlockingSmoke");

    [Fact(DisplayName = "CombatAquaticBlockingSmoke")]
    public void CombatAquaticBlockingSmoke() => Invoke("CombatAquaticBlockingSmoke");

    [Fact(DisplayName = "CombatAquaticOutsideWetlandsSmoke")]
    public void CombatAquaticOutsideWetlandsSmoke() => Invoke("CombatAquaticOutsideWetlandsSmoke");

    [Fact(DisplayName = "CombatAttackLegalitySmoke")]
    public void CombatAttackLegalitySmoke() => Invoke("CombatAttackLegalitySmoke");

    [Fact(DisplayName = "CombatBleedBlockerDirectionSmoke")]
    public void CombatBleedBlockerDirectionSmoke() => Invoke("CombatBleedBlockerDirectionSmoke");

    [Fact(DisplayName = "CombatBleedDefenseAbsorptionSmoke")]
    public void CombatBleedDefenseAbsorptionSmoke() => Invoke("CombatBleedDefenseAbsorptionSmoke");

    [Fact(DisplayName = "CombatBleedDoesNotStackSmoke")]
    public void CombatBleedDoesNotStackSmoke() => Invoke("CombatBleedDoesNotStackSmoke");

    [Fact(DisplayName = "CombatBleedLethalTargetCleanupSmoke")]
    public void CombatBleedLethalTargetCleanupSmoke() => Invoke("CombatBleedLethalTargetCleanupSmoke");

    [Fact(DisplayName = "CombatBleedTriggerSmoke")]
    public void CombatBleedTriggerSmoke() => Invoke("CombatBleedTriggerSmoke");

    [Fact(DisplayName = "CombatCrushFiveSmoke")]
    public void CombatCrushFiveSmoke() => Invoke("CombatCrushFiveSmoke");

    [Fact(DisplayName = "CombatCrushOneSmoke")]
    public void CombatCrushOneSmoke() => Invoke("CombatCrushOneSmoke");

    [Fact(DisplayName = "CombatDamageSmoke")]
    public void CombatDamageSmoke() => Invoke("CombatDamageSmoke");

    [Fact(DisplayName = "CombatDoubleStrikeAttackerDiesAfterFirstHitSmoke")]
    public void CombatDoubleStrikeAttackerDiesAfterFirstHitSmoke() => Invoke("CombatDoubleStrikeAttackerDiesAfterFirstHitSmoke");

    [Fact(DisplayName = "CombatDoubleStrikeAttackerSmoke")]
    public void CombatDoubleStrikeAttackerSmoke() => Invoke("CombatDoubleStrikeAttackerSmoke");

    [Fact(DisplayName = "CombatDoubleStrikeBlockerSmoke")]
    public void CombatDoubleStrikeBlockerSmoke() => Invoke("CombatDoubleStrikeBlockerSmoke");

    [Fact(DisplayName = "CombatDoubleStrikeCrushSmoke")]
    public void CombatDoubleStrikeCrushSmoke() => Invoke("CombatDoubleStrikeCrushSmoke");

    [Fact(DisplayName = "CombatDoubleStrikeDamageTriggersSmoke")]
    public void CombatDoubleStrikeDamageTriggersSmoke() => Invoke("CombatDoubleStrikeDamageTriggersSmoke");

    [Fact(DisplayName = "CombatDoubleStrikeDeadAttackerSecondHitSmoke")]
    public void CombatDoubleStrikeDeadAttackerSecondHitSmoke() => Invoke("CombatDoubleStrikeDeadAttackerSecondHitSmoke");

    [Fact(DisplayName = "CombatDoubleStrikeDeadBlockerNotReassignedSmoke")]
    public void CombatDoubleStrikeDeadBlockerNotReassignedSmoke() => Invoke("CombatDoubleStrikeDeadBlockerNotReassignedSmoke");

    [Fact(DisplayName = "CombatDoubleStrikeLockedAssignmentsSmoke")]
    public void CombatDoubleStrikeLockedAssignmentsSmoke() => Invoke("CombatDoubleStrikeLockedAssignmentsSmoke");

    [Fact(DisplayName = "CombatDoubleStrikeNormalAttackerOnceSmoke")]
    public void CombatDoubleStrikeNormalAttackerOnceSmoke() => Invoke("CombatDoubleStrikeNormalAttackerOnceSmoke");

    [Fact(DisplayName = "CombatDoubleStrikePunctureSmoke")]
    public void CombatDoubleStrikePunctureSmoke() => Invoke("CombatDoubleStrikePunctureSmoke");

    [Fact(DisplayName = "CombatDoubleStrikeRoundingSmoke")]
    public void CombatDoubleStrikeRoundingSmoke() => Invoke("CombatDoubleStrikeRoundingSmoke");

    [Fact(DisplayName = "CombatDoubleStrikeSecondHitIdempotenceSmoke")]
    public void CombatDoubleStrikeSecondHitIdempotenceSmoke() => Invoke("CombatDoubleStrikeSecondHitIdempotenceSmoke");

    [Fact(DisplayName = "CombatDoubleStrikeSpikedSmoke")]
    public void CombatDoubleStrikeSpikedSmoke() => Invoke("CombatDoubleStrikeSpikedSmoke");

    [Fact(DisplayName = "CombatDoubleStrikeThickHideSmoke")]
    public void CombatDoubleStrikeThickHideSmoke() => Invoke("CombatDoubleStrikeThickHideSmoke");

    [Fact(DisplayName = "CombatDoubleStrikeVsDoubleStrikeSmoke")]
    public void CombatDoubleStrikeVsDoubleStrikeSmoke() => Invoke("CombatDoubleStrikeVsDoubleStrikeSmoke");

    [Fact(DisplayName = "CombatDoubleStrikeZeroSecondHitSmoke")]
    public void CombatDoubleStrikeZeroSecondHitSmoke() => Invoke("CombatDoubleStrikeZeroSecondHitSmoke");

    [Fact(DisplayName = "CombatEctothermHotSmoke")]
    public void CombatEctothermHotSmoke() => Invoke("CombatEctothermHotSmoke");

    [Fact(DisplayName = "CombatEctothermMigrationTemperatureSmoke")]
    public void CombatEctothermMigrationTemperatureSmoke() => Invoke("CombatEctothermMigrationTemperatureSmoke");

    [Fact(DisplayName = "CombatEctothermNeutralBiomesSmoke")]
    public void CombatEctothermNeutralBiomesSmoke() => Invoke("CombatEctothermNeutralBiomesSmoke");

    [Fact(DisplayName = "CombatEndothermSmoke")]
    public void CombatEndothermSmoke() => Invoke("CombatEndothermSmoke");

    [Fact(DisplayName = "CombatFearsomeSmoke")]
    public void CombatFearsomeSmoke() => Invoke("CombatFearsomeSmoke");

    [Fact(DisplayName = "CombatFlyingBlockerSmoke")]
    public void CombatFlyingBlockerSmoke() => Invoke("CombatFlyingBlockerSmoke");

    [Fact(DisplayName = "CombatFlyingRestrictionSmoke")]
    public void CombatFlyingRestrictionSmoke() => Invoke("CombatFlyingRestrictionSmoke");

    [Fact(DisplayName = "CombatGorgeAttackerSmoke")]
    public void CombatGorgeAttackerSmoke() => Invoke("CombatGorgeAttackerSmoke");

    [Fact(DisplayName = "CombatGorgeBlockerSmoke")]
    public void CombatGorgeBlockerSmoke() => Invoke("CombatGorgeBlockerSmoke");

    [Fact(DisplayName = "CombatGorgeMaximumHealthSmoke")]
    public void CombatGorgeMaximumHealthSmoke() => Invoke("CombatGorgeMaximumHealthSmoke");

    [Fact(DisplayName = "CombatGorgeMultipleKillsSmoke")]
    public void CombatGorgeMultipleKillsSmoke() => Invoke("CombatGorgeMultipleKillsSmoke");

    [Fact(DisplayName = "CombatGorgeMutualLethalSmoke")]
    public void CombatGorgeMutualLethalSmoke() => Invoke("CombatGorgeMutualLethalSmoke");

    [Fact(DisplayName = "CombatGorgeNonlethalSmoke")]
    public void CombatGorgeNonlethalSmoke() => Invoke("CombatGorgeNonlethalSmoke");

    [Fact(DisplayName = "CombatGorgeThickHideSmoke")]
    public void CombatGorgeThickHideSmoke() => Invoke("CombatGorgeThickHideSmoke");

    [Fact(DisplayName = "CombatGorgeUnblockedSmoke")]
    public void CombatGorgeUnblockedSmoke() => Invoke("CombatGorgeUnblockedSmoke");

    [Fact(DisplayName = "CombatHotBiomeDoubleStrikeSmoke")]
    public void CombatHotBiomeDoubleStrikeSmoke() => Invoke("CombatHotBiomeDoubleStrikeSmoke");

    [Fact(DisplayName = "CombatHotBiomeEffectiveDamageSmoke")]
    public void CombatHotBiomeEffectiveDamageSmoke() => Invoke("CombatHotBiomeEffectiveDamageSmoke");

    [Fact(DisplayName = "CombatHotBiomePunctureSmoke")]
    public void CombatHotBiomePunctureSmoke() => Invoke("CombatHotBiomePunctureSmoke");

    [Fact(DisplayName = "CombatHotBiomeStampedeSmoke")]
    public void CombatHotBiomeStampedeSmoke() => Invoke("CombatHotBiomeStampedeSmoke");

    [Fact(DisplayName = "CombatPoisonImmuneSmoke")]
    public void CombatPoisonImmuneSmoke() => Invoke("CombatPoisonImmuneSmoke");

    [Fact(DisplayName = "CombatPoisonThresholdSmoke")]
    public void CombatPoisonThresholdSmoke() => Invoke("CombatPoisonThresholdSmoke");

    [Fact(DisplayName = "CombatPoisonousLevelSmoke")]
    public void CombatPoisonousLevelSmoke() => Invoke("CombatPoisonousLevelSmoke");

    [Fact(DisplayName = "CombatPoisonousNonCarnivoreSmoke")]
    public void CombatPoisonousNonCarnivoreSmoke() => Invoke("CombatPoisonousNonCarnivoreSmoke");

    [Fact(DisplayName = "CombatPoisonousTraitGateSmoke")]
    public void CombatPoisonousTraitGateSmoke() => Invoke("CombatPoisonousTraitGateSmoke");

    [Fact(DisplayName = "CombatPunctureSmoke")]
    public void CombatPunctureSmoke() => Invoke("CombatPunctureSmoke");

    [Fact(DisplayName = "CombatReachBiomeBoundarySmoke")]
    public void CombatReachBiomeBoundarySmoke() => Invoke("CombatReachBiomeBoundarySmoke");

    [Fact(DisplayName = "CombatReachSmoke")]
    public void CombatReachSmoke() => Invoke("CombatReachSmoke");

    [Fact(DisplayName = "CombatRejectionSmoke")]
    public void CombatRejectionSmoke() => Invoke("CombatRejectionSmoke");

    [Fact(DisplayName = "CombatResolverValidationSmoke")]
    public void CombatResolverValidationSmoke() => Invoke("CombatResolverValidationSmoke");

    [Fact(DisplayName = "CombatRulesBoundarySmoke")]
    public void CombatRulesBoundarySmoke() => Invoke("CombatRulesBoundarySmoke");

    [Fact(DisplayName = "CombatSpikedDeclarationDamageSmoke")]
    public void CombatSpikedDeclarationDamageSmoke() => Invoke("CombatSpikedDeclarationDamageSmoke");

    [Fact(DisplayName = "CombatSpikedKillsBeforeCombatDamageSmoke")]
    public void CombatSpikedKillsBeforeCombatDamageSmoke() => Invoke("CombatSpikedKillsBeforeCombatDamageSmoke");

    [Fact(DisplayName = "CombatStampedeSmoke")]
    public void CombatStampedeSmoke() => Invoke("CombatStampedeSmoke");

    [Fact(DisplayName = "CombatTappedBlockerSmoke")]
    public void CombatTappedBlockerSmoke() => Invoke("CombatTappedBlockerSmoke");

    [Fact(DisplayName = "CombatTemperatureEdgeCasesSmoke")]
    public void CombatTemperatureEdgeCasesSmoke() => Invoke("CombatTemperatureEdgeCasesSmoke");

    [Fact(DisplayName = "CombatThickHideBleedSmoke")]
    public void CombatThickHideBleedSmoke() => Invoke("CombatThickHideBleedSmoke");

    [Fact(DisplayName = "CombatThickHideVenomousAttackerSmoke")]
    public void CombatThickHideVenomousAttackerSmoke() => Invoke("CombatThickHideVenomousAttackerSmoke");

    [Fact(DisplayName = "CombatThickHideVenomousTargetSmoke")]
    public void CombatThickHideVenomousTargetSmoke() => Invoke("CombatThickHideVenomousTargetSmoke");

    [Fact(DisplayName = "CombatVenomousDefenseAbsorptionSmoke")]
    public void CombatVenomousDefenseAbsorptionSmoke() => Invoke("CombatVenomousDefenseAbsorptionSmoke");

    [Fact(DisplayName = "CombatVenomousLevelSmoke")]
    public void CombatVenomousLevelSmoke() => Invoke("CombatVenomousLevelSmoke");

    [Fact(DisplayName = "CombatVenomousTriggerSmoke")]
    public void CombatVenomousTriggerSmoke() => Invoke("CombatVenomousTriggerSmoke");

    [Fact(DisplayName = "ConstructorValidationSmoke")]
    public void ConstructorValidationSmoke() => Invoke("ConstructorValidationSmoke");

    [Fact(DisplayName = "CorrosiveSpitAtomicMissingOwnerSmoke")]
    public void CorrosiveSpitAtomicMissingOwnerSmoke() => Invoke("CorrosiveSpitAtomicMissingOwnerSmoke");

    [Fact(DisplayName = "CorrosiveSpitAttackerSmoke")]
    public void CorrosiveSpitAttackerSmoke() => Invoke("CorrosiveSpitAttackerSmoke");

    [Fact(DisplayName = "CorrosiveSpitBeforeDamageSmoke")]
    public void CorrosiveSpitBeforeDamageSmoke() => Invoke("CorrosiveSpitBeforeDamageSmoke");

    [Fact(DisplayName = "CorrosiveSpitBlockerSmoke")]
    public void CorrosiveSpitBlockerSmoke() => Invoke("CorrosiveSpitBlockerSmoke");

    [Fact(DisplayName = "CorrosiveSpitBothSidesSmoke")]
    public void CorrosiveSpitBothSidesSmoke() => Invoke("CorrosiveSpitBothSidesSmoke");

    [Fact(DisplayName = "CorrosiveSpitDoubleStrikeSmoke")]
    public void CorrosiveSpitDoubleStrikeSmoke() => Invoke("CorrosiveSpitDoubleStrikeSmoke");

    [Fact(DisplayName = "CorrosiveSpitInvalidBlockSmoke")]
    public void CorrosiveSpitInvalidBlockSmoke() => Invoke("CorrosiveSpitInvalidBlockSmoke");

    [Fact(DisplayName = "CorrosiveSpitMissingOwnerSmoke")]
    public void CorrosiveSpitMissingOwnerSmoke() => Invoke("CorrosiveSpitMissingOwnerSmoke");

    [Fact(DisplayName = "CorrosiveSpitMultipleAndNonAdaptationSmoke")]
    public void CorrosiveSpitMultipleAndNonAdaptationSmoke() => Invoke("CorrosiveSpitMultipleAndNonAdaptationSmoke");

    [Fact(DisplayName = "CorrosiveSpitNoAdaptationSmoke")]
    public void CorrosiveSpitNoAdaptationSmoke() => Invoke("CorrosiveSpitNoAdaptationSmoke");

    [Fact(DisplayName = "CorrosiveSpitNoKeywordSmoke")]
    public void CorrosiveSpitNoKeywordSmoke() => Invoke("CorrosiveSpitNoKeywordSmoke");

    [Fact(DisplayName = "CorrosiveSpitRepeatedCleanupSmoke")]
    public void CorrosiveSpitRepeatedCleanupSmoke() => Invoke("CorrosiveSpitRepeatedCleanupSmoke");

    [Fact(DisplayName = "CounterSmoke")]
    public void CounterSmoke() => Invoke("CounterSmoke");

    [Fact(DisplayName = "CounterStateSmoke")]
    public void CounterStateSmoke() => Invoke("CounterStateSmoke");

    [Fact(DisplayName = "DeathThroesAttackerCombatSmoke")]
    public void DeathThroesAttackerCombatSmoke() => Invoke("DeathThroesAttackerCombatSmoke");

    [Fact(DisplayName = "DeathThroesBlockerCombatSmoke")]
    public void DeathThroesBlockerCombatSmoke() => Invoke("DeathThroesBlockerCombatSmoke");

    [Fact(DisplayName = "DeathThroesCombatModifierSmoke")]
    public void DeathThroesCombatModifierSmoke() => Invoke("DeathThroesCombatModifierSmoke");

    [Fact(DisplayName = "DeathThroesDecomposeSmoke")]
    public void DeathThroesDecomposeSmoke() => Invoke("DeathThroesDecomposeSmoke");

    [Fact(DisplayName = "DeathThroesDoesNotResolveTwiceSmoke")]
    public void DeathThroesDoesNotResolveTwiceSmoke() => Invoke("DeathThroesDoesNotResolveTwiceSmoke");

    [Fact(DisplayName = "DeathThroesDoubleStrikeSmoke")]
    public void DeathThroesDoubleStrikeSmoke() => Invoke("DeathThroesDoubleStrikeSmoke");

    [Fact(DisplayName = "DeathThroesFearsomeChoiceSmoke")]
    public void DeathThroesFearsomeChoiceSmoke() => Invoke("DeathThroesFearsomeChoiceSmoke");

    [Fact(DisplayName = "DeathThroesGorgeOrderingSmoke")]
    public void DeathThroesGorgeOrderingSmoke() => Invoke("DeathThroesGorgeOrderingSmoke");

    [Fact(DisplayName = "DeathThroesNonCombatExclusionsSmoke")]
    public void DeathThroesNonCombatExclusionsSmoke() => Invoke("DeathThroesNonCombatExclusionsSmoke");

    [Fact(DisplayName = "DeathThroesOnlyDamagesContributorSmoke")]
    public void DeathThroesOnlyDamagesContributorSmoke() => Invoke("DeathThroesOnlyDamagesContributorSmoke");

    [Fact(DisplayName = "DeathThroesRegenerationSmoke")]
    public void DeathThroesRegenerationSmoke() => Invoke("DeathThroesRegenerationSmoke");

    [Fact(DisplayName = "DeathThroesRejectsFriendlySourceSmoke")]
    public void DeathThroesRejectsFriendlySourceSmoke() => Invoke("DeathThroesRejectsFriendlySourceSmoke");

    [Fact(DisplayName = "DeathThroesSecondaryChainSmoke")]
    public void DeathThroesSecondaryChainSmoke() => Invoke("DeathThroesSecondaryChainSmoke");

    [Fact(DisplayName = "DeathThroesSourceDamageTriggerSmoke")]
    public void DeathThroesSourceDamageTriggerSmoke() => Invoke("DeathThroesSourceDamageTriggerSmoke");

    [Fact(DisplayName = "DeathThroesStampedeSmoke")]
    public void DeathThroesStampedeSmoke() => Invoke("DeathThroesStampedeSmoke");

    [Fact(DisplayName = "DeathThroesThickHideSmoke")]
    public void DeathThroesThickHideSmoke() => Invoke("DeathThroesThickHideSmoke");

    [Fact(DisplayName = "DeathThroesUnavailableSourceSmoke")]
    public void DeathThroesUnavailableSourceSmoke() => Invoke("DeathThroesUnavailableSourceSmoke");

    [Fact(DisplayName = "DeathThroesUsesPrintedAttackSmoke")]
    public void DeathThroesUsesPrintedAttackSmoke() => Invoke("DeathThroesUsesPrintedAttackSmoke");

    [Fact(DisplayName = "DeathThroesZeroPrintedAttackSmoke")]
    public void DeathThroesZeroPrintedAttackSmoke() => Invoke("DeathThroesZeroPrintedAttackSmoke");

    [Fact(DisplayName = "DeckSmoke")]
    public void DeckSmoke() => Invoke("DeckSmoke");

    [Fact(DisplayName = "DeckUtilitySmoke")]
    public void DeckUtilitySmoke() => Invoke("DeckUtilitySmoke");

    [Fact(DisplayName = "DecomposeBoardTransferSmoke")]
    public void DecomposeBoardTransferSmoke() => Invoke("DecomposeBoardTransferSmoke");

    [Fact(DisplayName = "DecomposeCollectedTransferSmoke")]
    public void DecomposeCollectedTransferSmoke() => Invoke("DecomposeCollectedTransferSmoke");

    [Fact(DisplayName = "DecomposeCombatLethalSmoke")]
    public void DecomposeCombatLethalSmoke() => Invoke("DecomposeCombatLethalSmoke");

    [Fact(DisplayName = "DecomposeKeywordAndOwnershipSmoke")]
    public void DecomposeKeywordAndOwnershipSmoke() => Invoke("DecomposeKeywordAndOwnershipSmoke");

    [Fact(DisplayName = "DecomposePoisonThresholdSmoke")]
    public void DecomposePoisonThresholdSmoke() => Invoke("DecomposePoisonThresholdSmoke");

    [Fact(DisplayName = "DecomposeSingleTransferSmoke")]
    public void DecomposeSingleTransferSmoke() => Invoke("DecomposeSingleTransferSmoke");

    [Fact(DisplayName = "DecomposeUpkeepDeathSmoke")]
    public void DecomposeUpkeepDeathSmoke() => Invoke("DecomposeUpkeepDeathSmoke");

    [Fact(DisplayName = "FearsomeMultiBlockerDamageSmoke")]
    public void FearsomeMultiBlockerDamageSmoke() => Invoke("FearsomeMultiBlockerDamageSmoke");

    [Fact(DisplayName = "FeederBoardResolutionSmoke")]
    public void FeederBoardResolutionSmoke() => Invoke("FeederBoardResolutionSmoke");

    [Fact(DisplayName = "FeederEligibilitySmoke")]
    public void FeederEligibilitySmoke() => Invoke("FeederEligibilitySmoke");

    [Fact(DisplayName = "FeederTimingAndLifecycleSmoke")]
    public void FeederTimingAndLifecycleSmoke() => Invoke("FeederTimingAndLifecycleSmoke");

    [Fact(DisplayName = "FinishBlockerDeclarationEndedGameSmoke")]
    public void FinishBlockerDeclarationEndedGameSmoke() => Invoke("FinishBlockerDeclarationEndedGameSmoke");

    [Fact(DisplayName = "FinishBlockerDeclarationLifecycleSmoke")]
    public void FinishBlockerDeclarationLifecycleSmoke() => Invoke("FinishBlockerDeclarationLifecycleSmoke");

    [Fact(DisplayName = "GameCardActionSmoke")]
    public void GameCardActionSmoke() => Invoke("GameCardActionSmoke");

    [Fact(DisplayName = "GameInstanceSmoke")]
    public void GameInstanceSmoke() => Invoke("GameInstanceSmoke");

    [Fact(DisplayName = "HatchlingBiomeSnapshotSmoke")]
    public void HatchlingBiomeSnapshotSmoke() => Invoke("HatchlingBiomeSnapshotSmoke");

    [Fact(DisplayName = "HatchlingCombatAndTriggerBoundarySmoke")]
    public void HatchlingCombatAndTriggerBoundarySmoke() => Invoke("HatchlingCombatAndTriggerBoundarySmoke");

    [Fact(DisplayName = "HatchlingCountingBoundarySmoke")]
    public void HatchlingCountingBoundarySmoke() => Invoke("HatchlingCountingBoundarySmoke");

    [Fact(DisplayName = "HatchlingCountingSmoke")]
    public void HatchlingCountingSmoke() => Invoke("HatchlingCountingSmoke");

    [Fact(DisplayName = "HatchlingFactorySmoke")]
    public void HatchlingFactorySmoke() => Invoke("HatchlingFactorySmoke");

    [Fact(DisplayName = "HatchlingFactoryValidationSmoke")]
    public void HatchlingFactoryValidationSmoke() => Invoke("HatchlingFactoryValidationSmoke");

    [Fact(DisplayName = "HatchlingNestingSmoke")]
    public void HatchlingNestingSmoke() => Invoke("HatchlingNestingSmoke");

    [Fact(DisplayName = "HatchlingNestingTimingSmoke")]
    public void HatchlingNestingTimingSmoke() => Invoke("HatchlingNestingTimingSmoke");

    [Fact(DisplayName = "HatchlingPartialNestingAndResetSmoke")]
    public void HatchlingPartialNestingAndResetSmoke() => Invoke("HatchlingPartialNestingAndResetSmoke");

    [Fact(DisplayName = "HatchlingZoneAndLifecycleSmoke")]
    public void HatchlingZoneAndLifecycleSmoke() => Invoke("HatchlingZoneAndLifecycleSmoke");

    [Fact(DisplayName = "HerdBonusThresholdSmoke")]
    public void HerdBonusThresholdSmoke() => Invoke("HerdBonusThresholdSmoke");

    [Fact(DisplayName = "HerdCombatCalculationSmoke")]
    public void HerdCombatCalculationSmoke() => Invoke("HerdCombatCalculationSmoke");

    [Fact(DisplayName = "HerdCombatKeywordCompositionSmoke")]
    public void HerdCombatKeywordCompositionSmoke() => Invoke("HerdCombatKeywordCompositionSmoke");

    [Fact(DisplayName = "HerdDynamicDamageTimingSmoke")]
    public void HerdDynamicDamageTimingSmoke() => Invoke("HerdDynamicDamageTimingSmoke");

    [Fact(DisplayName = "HerdDynamicLifecycleSmoke")]
    public void HerdDynamicLifecycleSmoke() => Invoke("HerdDynamicLifecycleSmoke");

    [Fact(DisplayName = "HerdKeywordLifecycleSmoke")]
    public void HerdKeywordLifecycleSmoke() => Invoke("HerdKeywordLifecycleSmoke");

    [Fact(DisplayName = "HerdNoCapAndRawDefenseSmoke")]
    public void HerdNoCapAndRawDefenseSmoke() => Invoke("HerdNoCapAndRawDefenseSmoke");

    [Fact(DisplayName = "HerdOwnershipAndBiomeSmoke")]
    public void HerdOwnershipAndBiomeSmoke() => Invoke("HerdOwnershipAndBiomeSmoke");

    [Fact(DisplayName = "HerdReentryAndZoneSmoke")]
    public void HerdReentryAndZoneSmoke() => Invoke("HerdReentryAndZoneSmoke");

    [Fact(DisplayName = "HerdStatCompositionSmoke")]
    public void HerdStatCompositionSmoke() => Invoke("HerdStatCompositionSmoke");

    [Fact(DisplayName = "IntimidateBiomassReplaySmoke")]
    public void IntimidateBiomassReplaySmoke() => Invoke("IntimidateBiomassReplaySmoke");

    [Fact(DisplayName = "IntimidateCombatBoundarySmoke")]
    public void IntimidateCombatBoundarySmoke() => Invoke("IntimidateCombatBoundarySmoke");

    [Fact(DisplayName = "IntimidateExistingRestrictionSmoke")]
    public void IntimidateExistingRestrictionSmoke() => Invoke("IntimidateExistingRestrictionSmoke");

    [Fact(DisplayName = "IntimidateInteractionSmoke")]
    public void IntimidateInteractionSmoke() => Invoke("IntimidateInteractionSmoke");

    [Fact(DisplayName = "IntimidateLeavingPlaySmoke")]
    public void IntimidateLeavingPlaySmoke() => Invoke("IntimidateLeavingPlaySmoke");

    [Fact(DisplayName = "IntimidateMissingTargetSmoke")]
    public void IntimidateMissingTargetSmoke() => Invoke("IntimidateMissingTargetSmoke");

    [Fact(DisplayName = "IntimidateRestrictionScopeSmoke")]
    public void IntimidateRestrictionScopeSmoke() => Invoke("IntimidateRestrictionScopeSmoke");

    [Fact(DisplayName = "IntimidateTargetValidationSmoke")]
    public void IntimidateTargetValidationSmoke() => Invoke("IntimidateTargetValidationSmoke");

    [Fact(DisplayName = "IntimidateValidTargetSmoke")]
    public void IntimidateValidTargetSmoke() => Invoke("IntimidateValidTargetSmoke");

    [Fact(DisplayName = "GrapplerBasicValidationSmoke")]
    public void GrapplerBasicValidationSmoke() => Invoke("GrapplerBasicValidationSmoke");

    [Fact(DisplayName = "GrapplerSizeRulesSmoke")]
    public void GrapplerSizeRulesSmoke() => Invoke("GrapplerSizeRulesSmoke");

    [Fact(DisplayName = "GrapplerRestrictionSmoke")]
    public void GrapplerRestrictionSmoke() => Invoke("GrapplerRestrictionSmoke");

    [Fact(DisplayName = "GrapplerCombatIntegrationSmoke")]
    public void GrapplerCombatIntegrationSmoke() => Invoke("GrapplerCombatIntegrationSmoke");

    [Fact(DisplayName = "GrapplerAbilityInteractionSmoke")]
    public void GrapplerAbilityInteractionSmoke() => Invoke("GrapplerAbilityInteractionSmoke");

    [Fact(DisplayName = "KeywordLevelSmoke")]
    public void KeywordLevelSmoke() => Invoke("KeywordLevelSmoke");

    [Fact(DisplayName = "KeywordSmoke")]
    public void KeywordSmoke() => Invoke("KeywordSmoke");

    [Fact(DisplayName = "NullAttackerRejectionSmoke")]
    public void NullAttackerRejectionSmoke() => Invoke("NullAttackerRejectionSmoke");

    [Fact(DisplayName = "PackAnimalAttackFloorSmoke")]
    public void PackAnimalAttackFloorSmoke() => Invoke("PackAnimalAttackFloorSmoke");

    [Fact(DisplayName = "PackAnimalBonusSmoke")]
    public void PackAnimalBonusSmoke() => Invoke("PackAnimalBonusSmoke");

    [Fact(DisplayName = "PackAnimalCombatKeywordCompositionSmoke")]
    public void PackAnimalCombatKeywordCompositionSmoke() => Invoke("PackAnimalCombatKeywordCompositionSmoke");

    [Fact(DisplayName = "PackAnimalCombatSmoke")]
    public void PackAnimalCombatSmoke() => Invoke("PackAnimalCombatSmoke");

    [Fact(DisplayName = "PackAnimalDynamicDamageTimingSmoke")]
    public void PackAnimalDynamicDamageTimingSmoke() => Invoke("PackAnimalDynamicDamageTimingSmoke");

    [Fact(DisplayName = "PackAnimalKeywordLifecycleSmoke")]
    public void PackAnimalKeywordLifecycleSmoke() => Invoke("PackAnimalKeywordLifecycleSmoke");

    [Fact(DisplayName = "PackAnimalMigrationAndLifecycleSmoke")]
    public void PackAnimalMigrationAndLifecycleSmoke() => Invoke("PackAnimalMigrationAndLifecycleSmoke");

    [Fact(DisplayName = "PackAnimalNoCapAndRawAttackSmoke")]
    public void PackAnimalNoCapAndRawAttackSmoke() => Invoke("PackAnimalNoCapAndRawAttackSmoke");

    [Fact(DisplayName = "PackAnimalReentryAndZonesSmoke")]
    public void PackAnimalReentryAndZonesSmoke() => Invoke("PackAnimalReentryAndZonesSmoke");

    [Fact(DisplayName = "PackAnimalScopeSmoke")]
    public void PackAnimalScopeSmoke() => Invoke("PackAnimalScopeSmoke");

    [Fact(DisplayName = "PackAnimalStatCompositionSmoke")]
    public void PackAnimalStatCompositionSmoke() => Invoke("PackAnimalStatCompositionSmoke");

    [Fact(DisplayName = "PlayerSmoke")]
    public void PlayerSmoke() => Invoke("PlayerSmoke");

    [Fact(DisplayName = "PlayerTurnSmoke")]
    public void PlayerTurnSmoke() => Invoke("PlayerTurnSmoke");

    [Fact(DisplayName = "RegenerationSmoke")]
    public void RegenerationSmoke() => Invoke("RegenerationSmoke");

    [Fact(DisplayName = "RepairCapsAtMaximumDefenseSmoke")]
    public void RepairCapsAtMaximumDefenseSmoke() => Invoke("RepairCapsAtMaximumDefenseSmoke");

    [Fact(DisplayName = "RepairDoesNotRemoveDefensePenaltySmoke")]
    public void RepairDoesNotRemoveDefensePenaltySmoke() => Invoke("RepairDoesNotRemoveDefensePenaltySmoke");

    [Fact(DisplayName = "RepairFriendlySameBiomeSmoke")]
    public void RepairFriendlySameBiomeSmoke() => Invoke("RepairFriendlySameBiomeSmoke");

    [Fact(DisplayName = "RepairLevelTwoSmoke")]
    public void RepairLevelTwoSmoke() => Invoke("RepairLevelTwoSmoke");

    [Fact(DisplayName = "RepairOpposingSameBiomeSmoke")]
    public void RepairOpposingSameBiomeSmoke() => Invoke("RepairOpposingSameBiomeSmoke");

    [Fact(DisplayName = "RepairRejectsInvalidAmountsSmoke")]
    public void RepairRejectsInvalidAmountsSmoke() => Invoke("RepairRejectsInvalidAmountsSmoke");

    [Fact(DisplayName = "RepairRejectsNonDinosaurSmoke")]
    public void RepairRejectsNonDinosaurSmoke() => Invoke("RepairRejectsNonDinosaurSmoke");

    [Fact(DisplayName = "RepairRejectsOpponentSourceSmoke")]
    public void RepairRejectsOpponentSourceSmoke() => Invoke("RepairRejectsOpponentSourceSmoke");

    [Fact(DisplayName = "RepairRejectsOtherBiomeSmoke")]
    public void RepairRejectsOtherBiomeSmoke() => Invoke("RepairRejectsOtherBiomeSmoke");

    [Fact(DisplayName = "RepairRejectsOutsideMainSmoke")]
    public void RepairRejectsOutsideMainSmoke() => Invoke("RepairRejectsOutsideMainSmoke");

    [Fact(DisplayName = "RepairRejectsSourceWithoutKeywordSmoke")]
    public void RepairRejectsSourceWithoutKeywordSmoke() => Invoke("RepairRejectsSourceWithoutKeywordSmoke");

    [Fact(DisplayName = "RepairResetsAfterLeavingPlaySmoke")]
    public void RepairResetsAfterLeavingPlaySmoke() => Invoke("RepairResetsAfterLeavingPlaySmoke");

    [Fact(DisplayName = "RepairRestoresArmorSmoke")]
    public void RepairRestoresArmorSmoke() => Invoke("RepairRestoresArmorSmoke");

    [Fact(DisplayName = "RunnerBoardStateSmoke")]
    public void RunnerBoardStateSmoke() => Invoke("RunnerBoardStateSmoke");

    [Fact(DisplayName = "RunnerGameInstanceSmoke")]
    public void RunnerGameInstanceSmoke() => Invoke("RunnerGameInstanceSmoke");

    [Fact(DisplayName = "RunnerMigrationSmoke")]
    public void RunnerMigrationSmoke() => Invoke("RunnerMigrationSmoke");

    [Fact(DisplayName = "ScavengeCapAndResetSmoke")]
    public void ScavengeCapAndResetSmoke() => Invoke("ScavengeCapAndResetSmoke");

    [Fact(DisplayName = "ScavengeControllerAndTurnSmoke")]
    public void ScavengeControllerAndTurnSmoke() => Invoke("ScavengeControllerAndTurnSmoke");

    [Fact(DisplayName = "ScavengeHealsAndExilesSmoke")]
    public void ScavengeHealsAndExilesSmoke() => Invoke("ScavengeHealsAndExilesSmoke");

    [Fact(DisplayName = "ScavengeRestrictionsSmoke")]
    public void ScavengeRestrictionsSmoke() => Invoke("ScavengeRestrictionsSmoke");

    [Fact(DisplayName = "SwallowWholeBiomassReplaySmoke")]
    public void SwallowWholeBiomassReplaySmoke() => Invoke("SwallowWholeBiomassReplaySmoke");

    [Fact(DisplayName = "SwallowWholeDecomposeSmoke")]
    public void SwallowWholeDecomposeSmoke() => Invoke("SwallowWholeDecomposeSmoke");

    [Fact(DisplayName = "SwallowWholeHandPlaySmoke")]
    public void SwallowWholeHandPlaySmoke() => Invoke("SwallowWholeHandPlaySmoke");

    [Fact(DisplayName = "SwallowWholeHatchlingSmoke")]
    public void SwallowWholeHatchlingSmoke() => Invoke("SwallowWholeHatchlingSmoke");

    [Fact(DisplayName = "SwallowWholeInvalidTargetSmoke")]
    public void SwallowWholeInvalidTargetSmoke() => Invoke("SwallowWholeInvalidTargetSmoke");

    [Fact(DisplayName = "SwallowWholeMissingAndSelfTargetSmoke")]
    public void SwallowWholeMissingAndSelfTargetSmoke() => Invoke("SwallowWholeMissingAndSelfTargetSmoke");

    [Fact(DisplayName = "SwallowWholeRepeatAndStateClearSmoke")]
    public void SwallowWholeRepeatAndStateClearSmoke() => Invoke("SwallowWholeRepeatAndStateClearSmoke");

    [Fact(DisplayName = "SwallowWholeTargetValidationSmoke")]
    public void SwallowWholeTargetValidationSmoke() => Invoke("SwallowWholeTargetValidationSmoke");

    [Fact(DisplayName = "SwallowWholeTriggerExclusionsSmoke")]
    public void SwallowWholeTriggerExclusionsSmoke() => Invoke("SwallowWholeTriggerExclusionsSmoke");

    [Fact(DisplayName = "TerritorialCombatCalculationsSmoke")]
    public void TerritorialCombatCalculationsSmoke() => Invoke("TerritorialCombatCalculationsSmoke");

    [Fact(DisplayName = "TerritorialCombinedCombatSmoke")]
    public void TerritorialCombinedCombatSmoke() => Invoke("TerritorialCombinedCombatSmoke");

    [Fact(DisplayName = "TerritorialDamageTimingSmoke")]
    public void TerritorialDamageTimingSmoke() => Invoke("TerritorialDamageTimingSmoke");

    [Fact(DisplayName = "TerritorialKeywordLifecycleSmoke")]
    public void TerritorialKeywordLifecycleSmoke() => Invoke("TerritorialKeywordLifecycleSmoke");

    [Fact(DisplayName = "TerritorialLoneBonusSmoke")]
    public void TerritorialLoneBonusSmoke() => Invoke("TerritorialLoneBonusSmoke");

    [Fact(DisplayName = "TerritorialMigrationRestoresBonusSmoke")]
    public void TerritorialMigrationRestoresBonusSmoke() => Invoke("TerritorialMigrationRestoresBonusSmoke");

    [Fact(DisplayName = "TerritorialMultipleCardsSmoke")]
    public void TerritorialMultipleCardsSmoke() => Invoke("TerritorialMultipleCardsSmoke");

    [Fact(DisplayName = "TerritorialOpponentAndBiomeSmoke")]
    public void TerritorialOpponentAndBiomeSmoke() => Invoke("TerritorialOpponentAndBiomeSmoke");

    [Fact(DisplayName = "TerritorialReentrySmoke")]
    public void TerritorialReentrySmoke() => Invoke("TerritorialReentrySmoke");

    [Fact(DisplayName = "TerritorialSameBiomeControllerSmoke")]
    public void TerritorialSameBiomeControllerSmoke() => Invoke("TerritorialSameBiomeControllerSmoke");

    [Fact(DisplayName = "TerritorialStatCompositionSmoke")]
    public void TerritorialStatCompositionSmoke() => Invoke("TerritorialStatCompositionSmoke");

    [Fact(DisplayName = "TraitAndZoneSmoke")]
    public void TraitAndZoneSmoke() => Invoke("TraitAndZoneSmoke");

    [Fact(DisplayName = "UnblockedCombatSmoke")]
    public void UnblockedCombatSmoke() => Invoke("UnblockedCombatSmoke");

    [Fact(DisplayName = "DevastateBasicSmoke")]
    public void DevastateBasicSmoke() => Invoke("DevastateBasicSmoke");

    [Fact(DisplayName = "DevastateTargetValidationSmoke")]
    public void DevastateTargetValidationSmoke() => Invoke("DevastateTargetValidationSmoke");

    [Fact(DisplayName = "DevastateFailedTargetSmoke")]
    public void DevastateFailedTargetSmoke() => Invoke("DevastateFailedTargetSmoke");

    [Fact(DisplayName = "DevastateMultipleAttackersSmoke")]
    public void DevastateMultipleAttackersSmoke() => Invoke("DevastateMultipleAttackersSmoke");

    [Fact(DisplayName = "DevastateTimingSmoke")]
    public void DevastateTimingSmoke() => Invoke("DevastateTimingSmoke");

    [Fact(DisplayName = "DevastateCombatContinuationSmoke")]
    public void DevastateCombatContinuationSmoke() => Invoke("DevastateCombatContinuationSmoke");

    [Fact(DisplayName = "FrenziedRequiredDeclarationSmoke")]
    public void FrenziedRequiredDeclarationSmoke() => Invoke("FrenziedRequiredDeclarationSmoke");

    [Fact(DisplayName = "FrenziedIfAbleSmoke")]
    public void FrenziedIfAbleSmoke() => Invoke("FrenziedIfAbleSmoke");

    [Fact(DisplayName = "FrenziedMultipleAndOptionalSmoke")]
    public void FrenziedMultipleAndOptionalSmoke() => Invoke("FrenziedMultipleAndOptionalSmoke");

    [Fact(DisplayName = "FrenziedFailedDeclarationAtomicSmoke")]
    public void FrenziedFailedDeclarationAtomicSmoke() => Invoke("FrenziedFailedDeclarationAtomicSmoke");

    [Fact(DisplayName = "FrenziedHasteBoundarySmoke")]
    public void FrenziedHasteBoundarySmoke() => Invoke("FrenziedHasteBoundarySmoke");

    [Fact(DisplayName = "FrenziedInteractionBoundariesSmoke")]
    public void FrenziedInteractionBoundariesSmoke() => Invoke("FrenziedInteractionBoundariesSmoke");

    [Fact(DisplayName = "UnearthedBasicPlaySmoke")]
    public void UnearthedBasicPlaySmoke() => Invoke("UnearthedBasicPlaySmoke");

    [Fact(DisplayName = "UnearthedValidationSmoke")]
    public void UnearthedValidationSmoke() => Invoke("UnearthedValidationSmoke");

    [Fact(DisplayName = "UnearthedTimingAndInactiveSmoke")]
    public void UnearthedTimingAndInactiveSmoke() => Invoke("UnearthedTimingAndInactiveSmoke");

    [Fact(DisplayName = "UnearthedIncreasingCostSmoke")]
    public void UnearthedIncreasingCostSmoke() => Invoke("UnearthedIncreasingCostSmoke");

    [Fact(DisplayName = "UnearthedPersistenceSmoke")]
    public void UnearthedPersistenceSmoke() => Invoke("UnearthedPersistenceSmoke");

    [Fact(DisplayName = "UnearthedNormalHandPlaySmoke")]
    public void UnearthedNormalHandPlaySmoke() => Invoke("UnearthedNormalHandPlaySmoke");

    [Fact(DisplayName = "UnearthedEntryBehaviorSmoke")]
    public void UnearthedEntryBehaviorSmoke() => Invoke("UnearthedEntryBehaviorSmoke");

    [Fact(DisplayName = "PhenomenonInitialStateSmoke")]
    public void PhenomenonInitialStateSmoke() => Invoke("PhenomenonInitialStateSmoke");

    [Fact(DisplayName = "PhenomenonPlayAndStateSmoke")]
    public void PhenomenonPlayAndStateSmoke() => Invoke("PhenomenonPlayAndStateSmoke");

    [Fact(DisplayName = "PhenomenonPlayValidationSmoke")]
    public void PhenomenonPlayValidationSmoke() => Invoke("PhenomenonPlayValidationSmoke");

    [Fact(DisplayName = "PhenomenonReplacementSmoke")]
    public void PhenomenonReplacementSmoke() => Invoke("PhenomenonReplacementSmoke");

    [Fact(DisplayName = "PhenomenonDestructionSmoke")]
    public void PhenomenonDestructionSmoke() => Invoke("PhenomenonDestructionSmoke");

    [Fact(DisplayName = "DinosaurBoardInteractionAfterPhenomenonSmoke")]
    public void DinosaurBoardInteractionAfterPhenomenonSmoke() => Invoke("DinosaurBoardInteractionAfterPhenomenonSmoke");

    [Fact(DisplayName = "PhenomenonTimingAndZoneBoundariesSmoke")]
    public void PhenomenonTimingAndZoneBoundariesSmoke() => Invoke("PhenomenonTimingAndZoneBoundariesSmoke");

    [Fact(DisplayName = "PhenomenonReplacementRollbackSmoke")]
    public void PhenomenonReplacementRollbackSmoke() => Invoke("PhenomenonReplacementRollbackSmoke");

    [Fact(DisplayName = "PhenomenonBiomassReplacementSmoke")]
    public void PhenomenonBiomassReplacementSmoke() => Invoke("PhenomenonBiomassReplacementSmoke");

    [Fact(DisplayName = "ProwlerMainAndEntrySmoke")]
    public void ProwlerMainAndEntrySmoke() => Invoke("ProwlerMainAndEntrySmoke");

    [Fact(DisplayName = "ProwlerNonMainPhaseSmoke")]
    public void ProwlerNonMainPhaseSmoke() => Invoke("ProwlerNonMainPhaseSmoke");

    [Fact(DisplayName = "ProwlerFailedPlayRollbackSmoke")]
    public void ProwlerFailedPlayRollbackSmoke() => Invoke("ProwlerFailedPlayRollbackSmoke");

    [Fact(DisplayName = "HunterSelectionValidationSmoke")]
    public void HunterSelectionValidationSmoke() => Invoke("HunterSelectionValidationSmoke");

    [Fact(DisplayName = "HunterForcedBlockingSmoke")]
    public void HunterForcedBlockingSmoke() => Invoke("HunterForcedBlockingSmoke");

    [Fact(DisplayName = "HunterFearsomeSmoke")]
    public void HunterFearsomeSmoke() => Invoke("HunterFearsomeSmoke");

    [Fact(DisplayName = "HunterCombatSafetySmoke")]
    public void HunterCombatSafetySmoke() => Invoke("HunterCombatSafetySmoke");

    [Fact(DisplayName = "KeenEyesTargetingSmoke")]
    public void KeenEyesTargetingSmoke() => Invoke("KeenEyesTargetingSmoke");

    [Fact(DisplayName = "KeenEyesValidationSmoke")]
    public void KeenEyesValidationSmoke() => Invoke("KeenEyesValidationSmoke");

    [Fact(DisplayName = "SymbiosisEntrySelectionSmoke")]
    public void SymbiosisEntrySelectionSmoke() => Invoke("SymbiosisEntrySelectionSmoke");

    [Fact(DisplayName = "SymbiosisEntryHealingSmoke")]
    public void SymbiosisEntryHealingSmoke() => Invoke("SymbiosisEntryHealingSmoke");

    [Fact(DisplayName = "SymbiosisGamePlaySmoke")]
    public void SymbiosisGamePlaySmoke() => Invoke("SymbiosisGamePlaySmoke");

    [Fact(DisplayName = "SymbiosisBiomassReplaySmoke")]
    public void SymbiosisBiomassReplaySmoke() => Invoke("SymbiosisBiomassReplaySmoke");

    [Fact(DisplayName = "SymbiosisUpkeepHealingSmoke")]
    public void SymbiosisUpkeepHealingSmoke() => Invoke("SymbiosisUpkeepHealingSmoke");

    [Fact(DisplayName = "SymbiosisHostReplacementSmoke")]
    public void SymbiosisHostReplacementSmoke() => Invoke("SymbiosisHostReplacementSmoke");

    [Fact(DisplayName = "SymbiosisMovementAndSeparationSmoke")]
    public void SymbiosisMovementAndSeparationSmoke() => Invoke("SymbiosisMovementAndSeparationSmoke");

    [Fact(DisplayName = "SymbiosisCleanupAndMultiplicitySmoke")]
    public void SymbiosisCleanupAndMultiplicitySmoke() => Invoke("SymbiosisCleanupAndMultiplicitySmoke");

    [Fact(DisplayName = "SymbiosisHostExileAndHandReplacementSmoke")]
    public void SymbiosisHostExileAndHandReplacementSmoke() => Invoke("SymbiosisHostExileAndHandReplacementSmoke");

    [Fact(DisplayName = "SymbiosisHostlessAndReentrySmoke")]
    public void SymbiosisHostlessAndReentrySmoke() => Invoke("SymbiosisHostlessAndReentrySmoke");

    [Fact(DisplayName = "EffectStackSmoke")]
    public void EffectStackSmoke() => Invoke("EffectStackSmoke");

    [Fact(DisplayName = "ResponseWindowLifecycleSmoke")]
    public void ResponseWindowLifecycleSmoke() => Invoke("ResponseWindowLifecycleSmoke");

    [Fact(DisplayName = "ResponseWindowResolutionOrderSmoke")]
    public void ResponseWindowResolutionOrderSmoke() => Invoke("ResponseWindowResolutionOrderSmoke");

    [Fact(DisplayName = "ResponseWindowValidationSmoke")]
    public void ResponseWindowValidationSmoke() => Invoke("ResponseWindowValidationSmoke");

    [Fact(DisplayName = "ResponseWindowOpeningBoundariesSmoke")]
    public void ResponseWindowOpeningBoundariesSmoke() => Invoke("ResponseWindowOpeningBoundariesSmoke");

    [Fact(DisplayName = "InstantPlayValidationSmoke")]
    public void InstantPlayValidationSmoke() => Invoke("InstantPlayValidationSmoke");

    [Fact(DisplayName = "InstantPlayAndResolutionSmoke")]
    public void InstantPlayAndResolutionSmoke() => Invoke("InstantPlayAndResolutionSmoke");

    [Fact(DisplayName = "InstantResolutionOrderSmoke")]
    public void InstantResolutionOrderSmoke() => Invoke("InstantResolutionOrderSmoke");

    [Fact(DisplayName = "InstantRollbackAndRejectionSmoke")]
    public void InstantRollbackAndRejectionSmoke() => Invoke("InstantRollbackAndRejectionSmoke");

    [Fact(DisplayName = "InstantTimingBoundariesSmoke")]
    public void InstantTimingBoundariesSmoke() => Invoke("InstantTimingBoundariesSmoke");

    [Fact(DisplayName = "InstantCostAndMovementBoundariesSmoke")]
    public void InstantCostAndMovementBoundariesSmoke() => Invoke("InstantCostAndMovementBoundariesSmoke");

    [Fact(DisplayName = "InstantStackAndFailureBoundariesSmoke")]
    public void InstantStackAndFailureBoundariesSmoke() => Invoke("InstantStackAndFailureBoundariesSmoke");

    [Fact(DisplayName = "InstantTargetingBoundariesSmoke")]
    public void InstantTargetingBoundariesSmoke() => Invoke("InstantTargetingBoundariesSmoke");

    [Fact(DisplayName = "ProwlerResponseWindowPlaySmoke")]
    public void ProwlerResponseWindowPlaySmoke() => Invoke("ProwlerResponseWindowPlaySmoke");

    [Fact(DisplayName = "ProwlerAndHasteAbilityTimingSmoke")]
    public void ProwlerAndHasteAbilityTimingSmoke() => Invoke("ProwlerAndHasteAbilityTimingSmoke");

    [Fact(DisplayName = "InstantTargetPolicySmoke")]
    public void InstantTargetPolicySmoke() => Invoke("InstantTargetPolicySmoke");

    [Fact(DisplayName = "InstantControllerAndRetrySmoke")]
    public void InstantControllerAndRetrySmoke() => Invoke("InstantControllerAndRetrySmoke");

    [Fact(DisplayName = "InstantFailedResolutionRetrySmoke")]
    public void InstantFailedResolutionRetrySmoke() => Invoke("InstantFailedResolutionRetrySmoke");

    private static void Invoke(string methodName)
    {
        var method = typeof(SmokeTests).GetMethod(
            methodName,
            BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(method);

        try
        {
            method!.Invoke(null, null);
        }
        catch (TargetInvocationException exception) when (exception.InnerException != null)
        {
            throw exception.InnerException;
        }
    }
}

