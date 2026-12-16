internal static partial class SmokeTests
{
    private static int failures;

    private static void Main()
    {
        Run("Card data and card types", CardDataSmoke);
        Run("Card instance ID generation", CardInstanceIDSmoke);
        Run("Keyword validation and levels", KeywordSmoke);
        Run("Keyword level lookup", KeywordLevelSmoke);
        Run("Trait and zone validation", TraitAndZoneSmoke);
        Run("Counter validation", CounterSmoke);
        Run("Biome adjacency", BiomeSmoke);
        Run("Deck operations", DeckSmoke);
        Run("Deck search and ordering utilities", DeckUtilitySmoke);
        Run("Card instance state", CardInstanceSmoke);
        Run("Card counters", CounterStateSmoke);
        Run("Card attachments and zones", AttachmentAndZoneSmoke);
        Run("Feeder eligibility", FeederEligibilitySmoke);
        Run("Feeder board resolution", FeederBoardResolutionSmoke);
        Run("Feeder timing and lifecycle", FeederTimingAndLifecycleSmoke);
        Run("Runner migration", RunnerMigrationSmoke);
        Run("Runner GameInstance actions", RunnerGameInstanceSmoke);
        Run("Runner BoardState actions", RunnerBoardStateSmoke);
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
        Run("Board state", BoardSmoke);
        Run("Board rejection paths", BoardRejectionSmoke);
        Run("Board combat lifecycle", BoardCombatLifecycleSmoke);
        Run("Player state", PlayerSmoke);
        Run("Player draw and turn state", PlayerTurnSmoke);
        Run("Game instance lifecycle", GameInstanceSmoke);
        Run("Game card play and migration", GameCardActionSmoke);
        Run("Constructor validation", ConstructorValidationSmoke);
        Run("Combat resolver validation", CombatResolverValidationSmoke);
        Run("Finish blocker declaration lifecycle", FinishBlockerDeclarationLifecycleSmoke);
        Run("Finish blocker declaration ended game", FinishBlockerDeclarationEndedGameSmoke);
        Run("Null attacker rejection", NullAttackerRejectionSmoke);
        Run("Card zone constants", CardZoneConstantsSmoke);
        Run("Unblocked combat", UnblockedCombatSmoke);
        Run("Blocked combat", BlockedCombatSmoke);
        Run("Combat rejection paths", CombatRejectionSmoke);
        Run("Combat damage and lethal cleanup", CombatDamageSmoke);
        Run("Combat attack legality", CombatAttackLegalitySmoke);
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
        if (failures == 0)
        {
            WriteStatus("[PASS]", ConsoleColor.Green, "all smoke tests passed");
        }
        else
        {
            WriteStatus("[FAIL]", ConsoleColor.Red, $"{failures} smoke test group(s) failed");
        }
        Environment.ExitCode = failures == 0 ? 0 : 1;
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
            failures++;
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
