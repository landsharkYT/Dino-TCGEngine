internal static partial class SmokeTests
{
    private static CardInstance AquaticAmbushCard(long id, bool doubleStrike = false, bool runner = false)
    {
        var keywords = new List<KeywordType> { Keywords.AquaticAmbush };
        if (doubleStrike)
        {
            keywords.Add(Keywords.DoubleStrike);
        }
        if (runner)
        {
            keywords.Add(Keywords.Runner);
        }
        return Instance(id,
            traits: new List<string> { Traits.Aquatic },
            keywords: keywords);
    }

    private static void AquaticAmbushActivationSmoke()
    {
        var entryBoard = new BoardState();
        var entryPlayer = new PlayerState(new Deck());
        var entering = AquaticAmbushCard(950);
        Check(entryBoard.AddCardToBoard(entryPlayer, entering, BiomeType.Wetlands) &&
            !entering.HasAquaticAmbush(),
            "Aquatic Ambush should not activate when entering Wetlands.");

        var leavingBoard = new BoardState();
        var leavingPlayer = new PlayerState(new Deck());
        var leavingWetlands = AquaticAmbushCard(951);
        Check(leavingBoard.AddCardToBoard(leavingPlayer, leavingWetlands, BiomeType.Wetlands) &&
            leavingWetlands.Migrate(BiomeType.Plains) &&
            leavingWetlands.HasAquaticAmbush(),
            "Wetlands to Plains should activate Aquatic Ambush.");

        var hotBoard = new BoardState();
        var hotPlayer = new PlayerState(new Deck());
        var fromPlains = AquaticAmbushCard(952);
        Check(hotBoard.AddCardToBoard(hotPlayer, fromPlains, BiomeType.Wetlands) &&
            fromPlains.Migrate(BiomeType.Plains) &&
            fromPlains.ConsumeAquaticAmbush() &&
            fromPlains.ResetForTurn() &&
            fromPlains.Migrate(BiomeType.Scorched_Earth) &&
            !fromPlains.HasAquaticAmbush(),
            "Plains to Scorched Earth should not activate Aquatic Ambush.");

        var failedBoard = new BoardState();
        var failedPlayer = new PlayerState(new Deck());
        var failed = AquaticAmbushCard(953);
        Check(failedBoard.AddCardToBoard(failedPlayer, failed, BiomeType.Wetlands) &&
            !failed.Migrate(BiomeType.Scorched_Earth) &&
            !failed.HasAquaticAmbush(),
            "A failed migration should not activate Aquatic Ambush.");
    }

    private static void AquaticAmbushLifecycleSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var unused = AquaticAmbushCard(954);
        Check(board.AddCardToBoard(player, unused, BiomeType.Wetlands) &&
            unused.Migrate(BiomeType.Plains) &&
            unused.HasAquaticAmbush() &&
            unused.ResetForTurn() &&
            unused.HasAquaticAmbush(),
            "Unused Aquatic Ambush should survive ResetForTurn.");

        Check(unused.SendToTarpits() && !unused.HasAquaticAmbush(),
            "Leaving play should clear pending Aquatic Ambush.");
    }

    private static void AquaticAmbushCombatSmoke()
    {
        var board = new BoardState();
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        var attacker = AquaticAmbushCard(955);
        var firstBlocker = Instance(956);
        Check(board.AddCardToBoard(attackerPlayer, attacker, BiomeType.Wetlands) &&
            attacker.Migrate(BiomeType.Plains) &&
            board.AddCardToBoard(defenderPlayer, firstBlocker, BiomeType.Plains),
            "The Aquatic Ambush combatants should enter legal biomes.");

        var resolver = new CombatResolver(board);
        var firstCombat = CreateAquaticAmbushCombatState(attacker, firstBlocker);
        var firstDamage = resolver.ResolveFirstCombatHit(defenderPlayer, firstCombat);
        Check(firstDamage.Any(eventData => eventData.source == attacker &&
            eventData.target == firstBlocker && eventData.damage == 3),
            "The next combat should ignore DEF through Aquatic Ambush.");
        resolver.ApplyPendingCombatDamage(firstDamage, firstCombat);
        Check(!attacker.HasAquaticAmbush(),
            "Aquatic Ambush should be consumed after that combat.");

        var secondBlocker = Instance(957);
        Check(board.AddCardToBoard(defenderPlayer, secondBlocker, BiomeType.Plains),
            "The following combat blocker should enter play.");
        var secondCombat = CreateAquaticAmbushCombatState(attacker, secondBlocker);
        var secondDamage = resolver.ResolveFirstCombatHit(defenderPlayer, secondCombat);
        Check(secondDamage.Any(eventData => eventData.source == attacker &&
            eventData.target == secondBlocker && eventData.damage == 1),
            "The following combat should use DEF normally.");
    }

    private static void AquaticAmbushDoubleStrikeSmoke()
    {
        var board = new BoardState();
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        var attacker = AquaticAmbushCard(958, doubleStrike: true);
        var blocker = Instance(959);
        Check(board.AddCardToBoard(attackerPlayer, attacker, BiomeType.Wetlands) &&
            attacker.Migrate(BiomeType.Plains) &&
            board.AddCardToBoard(defenderPlayer, blocker, BiomeType.Plains),
            "The Aquatic Ambush Double Strike combatants should enter legal biomes.");

        var resolver = new CombatResolver(board);
        var combat = CreateAquaticAmbushCombatState(attacker, blocker);
        var firstHit = resolver.ResolveFirstCombatHit(defenderPlayer, combat);
        Check(firstHit.Any(eventData => eventData.source == attacker &&
            eventData.target == blocker && eventData.damage == 2),
            "Aquatic Ambush Double Strike should use Puncture for the first hit.");
        resolver.ApplyPendingCombatDamage(firstHit, combat);

        var secondHit = resolver.ResolveSecondCombatHit(defenderPlayer, combat);
        Check(secondHit.Any(eventData => eventData.source == attacker &&
            eventData.target == blocker && eventData.damage == 1),
            "Aquatic Ambush Double Strike should use Puncture for the second hit.");
        resolver.ApplyPendingCombatDamage(secondHit, combat);
        Check(!attacker.HasAquaticAmbush(),
            "Double Strike should consume Aquatic Ambush only once.");
    }

    private static void AquaticAmbushRunnerSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var runner = AquaticAmbushCard(960, runner: true);
        Check(board.AddCardToBoard(player, runner, BiomeType.Wetlands) &&
            runner.UntapCard() &&
            board.MigrateWithRunner(player, runner, BiomeType.Plains) &&
            runner.HasAquaticAmbush() &&
            runner.IsTapped(),
            "Runner movement from Wetlands to Plains should activate Aquatic Ambush and tap the Runner.");

        var failedRunner = AquaticAmbushCard(961, runner: true);
        Check(board.AddCardToBoard(player, failedRunner, BiomeType.Wetlands) &&
            failedRunner.UntapCard() &&
            !board.MigrateWithRunner(player, failedRunner, BiomeType.Scorched_Earth) &&
            !failedRunner.HasAquaticAmbush() &&
            failedRunner.GetCurrentBiome() == BiomeType.Wetlands &&
            !failedRunner.IsTapped(),
            "A failed Runner migration should not activate Ambush or tap the Runner.");

        var secondMoveRunner = AquaticAmbushCard(962, runner: true);
        Check(board.AddCardToBoard(player, secondMoveRunner, BiomeType.Wetlands) &&
            secondMoveRunner.UntapCard() &&
            board.MigrateWithRunner(player, secondMoveRunner, BiomeType.Plains) &&
            secondMoveRunner.ConsumeAquaticAmbush() &&
            secondMoveRunner.ResetForTurn() &&
            board.MigrateWithRunner(player, secondMoveRunner, BiomeType.Scorched_Earth) &&
            !secondMoveRunner.HasAquaticAmbush(),
            "Runner movement from Plains to Scorched Earth should not activate a second Ambush.");
    }

    private static void AquaticAmbushEligibilitySmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var removed = AquaticAmbushCard(964);
        Check(board.AddCardToBoard(player, removed, BiomeType.Wetlands) &&
            removed.RemoveKeyword(Keywords.AquaticAmbush.Name, 1) &&
            removed.Migrate(BiomeType.Plains) &&
            !removed.HasAquaticAmbush(),
            "Removing Aquatic Ambush before migration should prevent activation.");

        var added = Instance(965, traits: new List<string> { Traits.Aquatic });
        Check(board.AddCardToBoard(player, added, BiomeType.Wetlands) &&
            added.AddKeyword(Keywords.AquaticAmbush.Name, 1) &&
            added.Migrate(BiomeType.Plains) &&
            added.HasAquaticAmbush(),
            "Adding Aquatic Ambush while in Wetlands should allow later activation.");
    }

    private static void AquaticAmbushDirectionalMigrationSmoke()
    {
        var tundraBoard = new BoardState();
        var tundraPlayer = new PlayerState(new Deck());
        var toTundra = AquaticAmbushCard(966);
        Check(tundraBoard.AddCardToBoard(tundraPlayer, toTundra, BiomeType.Wetlands) &&
            toTundra.Migrate(BiomeType.Tundra) &&
            toTundra.HasAquaticAmbush(),
            "Wetlands to Tundra should activate Aquatic Ambush.");

        var returnBoard = new BoardState();
        var returnPlayer = new PlayerState(new Deck());
        var toWetlands = AquaticAmbushCard(967);
        Check(returnBoard.AddCardToBoard(returnPlayer, toWetlands, BiomeType.Plains) == false,
            "An Aquatic Ambush dinosaur should not enter Plains directly.");
        Check(returnBoard.AddCardToBoard(returnPlayer, toWetlands, BiomeType.Wetlands) &&
            toWetlands.Migrate(BiomeType.Plains) &&
            toWetlands.ConsumeAquaticAmbush() &&
            toWetlands.ResetForTurn() &&
            toWetlands.Migrate(BiomeType.Wetlands) &&
            !toWetlands.HasAquaticAmbush(),
            "Plains to Wetlands should not activate Aquatic Ambush.");
    }

    private static void AquaticAmbushBlockingSmoke()
    {
        var board = new BoardState();
        var attackerPlayer = new PlayerState(new Deck());
        var blockerPlayer = new PlayerState(new Deck());
        var attacker = Instance(968);
        var ambushBlocker = AquaticAmbushCard(969);
        Check(board.AddCardToBoard(attackerPlayer, attacker, BiomeType.Plains) &&
            board.AddCardToBoard(blockerPlayer, ambushBlocker, BiomeType.Wetlands) &&
            ambushBlocker.Migrate(BiomeType.Plains) &&
            ambushBlocker.HasAquaticAmbush(),
            "The Ambush blocker should be activated before blocking.");

        var combat = new CombatState();
        combat.BeginCombat();
        combat.Attackers.Add(attacker);
        combat.Blockers[attacker] = new List<CardInstance> { ambushBlocker };
        combat.BeginDamageStep();
        var pending = new List<(CardInstance source, CardInstance target, int damage)>();
        var resolver = new CombatResolver(board);
        resolver.ResolveBlockedAttack(attackerPlayer, attacker, new List<CardInstance> { ambushBlocker }, pending, combat);
        resolver.ApplyPendingCombatDamage(pending, combat);
        Check(ambushBlocker.HasAquaticAmbush(),
            "Aquatic Ambush should not be consumed when the dinosaur is blocking.");
    }

    private static void AquaticAmbushConsumptionBoundarySmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var defender = new PlayerState(new Deck());
        var unblocked = AquaticAmbushCard(970);
        Check(board.AddCardToBoard(player, unblocked, BiomeType.Wetlands) &&
            unblocked.Migrate(BiomeType.Plains),
            "The unblocked Ambush attacker should activate.");
        var unblockedCombat = new CombatState();
        unblockedCombat.BeginCombat();
        unblockedCombat.Attackers.Add(unblocked);
        unblockedCombat.Blockers[unblocked] = new List<CardInstance>();
        unblockedCombat.BeginDamageStep();
        var resolver = new CombatResolver(board);
        resolver.ResolveFirstCombatHit(defender, unblockedCombat);
        Check(!unblocked.HasAquaticAmbush(),
            "An unblocked attack should consume Aquatic Ambush.");

        var zeroDamage = AquaticAmbushCard(971);
        Check(board.AddCardToBoard(player, zeroDamage, BiomeType.Wetlands) &&
            zeroDamage.Migrate(BiomeType.Plains) &&
            zeroDamage.ModifyCurrentAttack(-3),
            "The zero-damage Ambush attacker should activate with zero ATK.");
        var zeroBlocker = Instance(972);
        Check(board.AddCardToBoard(defender, zeroBlocker, BiomeType.Plains),
            "The zero-damage test blocker should enter play.");
        var zeroCombat = CreateAquaticAmbushCombatState(zeroDamage, zeroBlocker);
        var zeroPending = resolver.ResolveFirstCombatHit(defender, zeroCombat);
        resolver.ApplyPendingCombatDamage(zeroPending, zeroCombat);
        Check(!zeroDamage.HasAquaticAmbush(),
            "An attack that deals zero damage should still consume its next-combat Ambush.");
    }

    private static void AquaticAmbushMultiBlockerSmoke()
    {
        var board = new BoardState();
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        var attacker = AquaticAmbushCard(973);
        var firstBlocker = Instance(974);
        var secondBlocker = Instance(975);
        Check(board.AddCardToBoard(attackerPlayer, attacker, BiomeType.Wetlands) &&
            attacker.Migrate(BiomeType.Plains) &&
            attacker.ModifyCurrentAttack(7) &&
            board.AddCardToBoard(defenderPlayer, firstBlocker, BiomeType.Plains) &&
            board.AddCardToBoard(defenderPlayer, secondBlocker, BiomeType.Plains),
            "The multi-blocker Ambush combatants should enter play.");
        var combat = new CombatState();
        combat.BeginCombat();
        combat.Attackers.Add(attacker);
        combat.Blockers[attacker] = new List<CardInstance> { firstBlocker, secondBlocker };
        combat.BeginDamageStep();
        var pending = new List<(CardInstance source, CardInstance target, int damage)>();
        var resolver = new CombatResolver(board);
        resolver.ResolveBlockedAttack(defenderPlayer, attacker, combat.Blockers[attacker], pending, combat);
        Check(pending.Count(eventData => eventData.source == attacker && eventData.damage == 5) == 2,
            "Aquatic Ambush should apply Puncture to each blocker's assigned damage.");
        resolver.ApplyPendingCombatDamage(pending, combat);
        Check(!attacker.HasAquaticAmbush(),
            "A multi-blocker attack should consume Aquatic Ambush once.");
    }

    private static void AquaticAmbushPrintedPunctureSmoke()
    {
        var board = new BoardState();
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        var attacker = AquaticAmbushCard(976);
        var blocker = Instance(977);
        Check(attacker.AddKeyword(Keywords.Puncture.Name, 1) &&
            board.AddCardToBoard(attackerPlayer, attacker, BiomeType.Wetlands) &&
            attacker.Migrate(BiomeType.Plains) &&
            board.AddCardToBoard(defenderPlayer, blocker, BiomeType.Plains),
            "The attacker should have both printed Puncture and pending Aquatic Ambush.");
        var resolver = new CombatResolver(board);
        var combat = CreateAquaticAmbushCombatState(attacker, blocker);
        var pending = resolver.ResolveFirstCombatHit(defenderPlayer, combat);
        resolver.ApplyPendingCombatDamage(pending, combat);
        Check(!attacker.HasAquaticAmbush() && attacker.HasKeyword(Keywords.Puncture.Name),
            "Consuming Aquatic Ambush should not remove printed Puncture.");
    }

    private static void AquaticAmbushReentrySmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var card = AquaticAmbushCard(978);
        Check(board.AddCardToBoard(player, card, BiomeType.Wetlands) &&
            card.Migrate(BiomeType.Plains) &&
            card.HasAquaticAmbush() &&
            card.SendToTarpits() &&
            card.DinoEnterPlay(BiomeType.Wetlands) &&
            !card.HasAquaticAmbush(),
            "Leaving and re-entering play should clear the previous Aquatic Ambush state.");
    }

    private static CombatState CreateAquaticAmbushCombatState(CardInstance attacker, CardInstance blocker)
    {
        var combat = new CombatState();
        combat.BeginCombat();
        combat.Attackers.Add(attacker);
        combat.Blockers[attacker] = new List<CardInstance> { blocker };
        combat.BeginDamageStep();
        return combat;
    }
}
