internal static partial class SmokeTests
{
    private static void AquaticAmbushWetlandsReentrySmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var card = AquaticAmbushCard(29000);
        Check(board.AddCardToBoard(player, card, BiomeType.Wetlands) &&
            card.Migrate(BiomeType.Plains) &&
            card.HasAquaticAmbush() &&
            card.ResetForTurn() &&
            card.Migrate(BiomeType.Wetlands) &&
            card.ResetForTurn() &&
            card.Migrate(BiomeType.Plains) &&
            card.HasAquaticAmbush(),
            "Returning to Wetlands and leaving again should create a fresh Aquatic Ambush.");
    }

    private static void AquaticAmbushDoesNotStackSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var card = AquaticAmbushCard(29001);
        Check(board.AddCardToBoard(player, card, BiomeType.Wetlands) &&
            card.Migrate(BiomeType.Plains) &&
            card.ResetForTurn() &&
            card.Migrate(BiomeType.Wetlands) &&
            card.ResetForTurn() &&
            card.Migrate(BiomeType.Plains) &&
            card.HasAquaticAmbush() &&
            card.ConsumeAquaticAmbush() &&
            !card.HasAquaticAmbush(),
            "Multiple Wetlands exits should still produce only one consumable Ambush benefit.");
    }

    private static void AquaticAmbushKeywordRemovalSmoke()
    {
        var board = new BoardState();
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        var attacker = AquaticAmbushCard(29002);
        var blocker = Instance(29003);
        Check(board.AddCardToBoard(attackerPlayer, attacker, BiomeType.Wetlands) &&
            attacker.Migrate(BiomeType.Plains) &&
            attacker.RemoveKeyword(Keywords.AquaticAmbush.Name, 1) &&
            board.AddCardToBoard(defenderPlayer, blocker, BiomeType.Plains) &&
            attacker.HasAquaticAmbush(),
            "Removing Aquatic Ambush after activation should not erase its pending benefit.");
        var resolver = new CombatResolver(board);
        var combat = CreateAquaticAmbushCombatState(attacker, blocker);
        var pending = resolver.ResolveFirstCombatHit(defenderPlayer, combat);
        resolver.ApplyPendingCombatDamage(pending, combat);
        Check(blocker.GetCurrentHealth() == 2 &&
            !attacker.HasAquaticAmbush(),
            "A pending Ambush should still grant Puncture after its keyword is removed.");
    }

    private static void AquaticAmbushBlockThenAttackSmoke()
    {
        var board = new BoardState();
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        var ambushDinosaur = AquaticAmbushCard(29004);
        var firstAttacker = Instance(29005);
        var secondBlocker = Instance(29006);
        Check(board.AddCardToBoard(attackerPlayer, ambushDinosaur, BiomeType.Wetlands) &&
            ambushDinosaur.Migrate(BiomeType.Plains) &&
            board.AddCardToBoard(defenderPlayer, firstAttacker, BiomeType.Plains) &&
            board.AddCardToBoard(defenderPlayer, secondBlocker, BiomeType.Plains),
            "The Ambush dinosaur should enter the opposing combat biome with a pending benefit.");

        var blockingCombat = CreateAquaticAmbushCombatState(firstAttacker, ambushDinosaur);
        var resolver = new CombatResolver(board);
        var blockingPending = new List<(CardInstance source, CardInstance target, int damage)>();
        resolver.ResolveBlockedAttack(attackerPlayer, firstAttacker, new List<CardInstance> { ambushDinosaur }, blockingPending, blockingCombat);
        resolver.ApplyPendingCombatDamage(blockingPending, blockingCombat);
        Check(ambushDinosaur.HasAquaticAmbush(),
            "Blocking should not consume an Ambush reserved for the dinosaur's next attack.");

        var attackingCombat = CreateAquaticAmbushCombatState(ambushDinosaur, secondBlocker);
        var attackingPending = resolver.ResolveFirstCombatHit(defenderPlayer, attackingCombat);
        Check(attackingPending.Any(eventData => eventData.source == ambushDinosaur &&
            eventData.target == secondBlocker &&
            eventData.damage == 3) &&
            !ambushDinosaur.HasAquaticAmbush(),
            "The later attack should consume the preserved Ambush and ignore DEF.");
    }

    private static void AquaticAmbushDoubleStrikeStampedeSmoke()
    {
        var board = new BoardState();
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        var attacker = AquaticAmbushCard(29007, doubleStrike: true);
        var blocker = Instance(29008);
        Check(attacker.AddKeyword(Keywords.Stampede.Name, 1) &&
            board.AddCardToBoard(attackerPlayer, attacker, BiomeType.Wetlands) &&
            attacker.Migrate(BiomeType.Plains) &&
            board.AddCardToBoard(defenderPlayer, blocker, BiomeType.Plains),
            "The Ambush Double Strike Stampede attacker should enter play legally.");
        var resolver = new CombatResolver(board);
        var combat = CreateAquaticAmbushCombatState(attacker, blocker);
        var firstHit = resolver.ResolveFirstCombatHit(defenderPlayer, combat);
        Check(firstHit.Any(eventData => eventData.source == attacker &&
            eventData.target == blocker &&
            eventData.damage == 2) &&
            !attacker.HasAquaticAmbush(),
            "Aquatic Ambush should provide Puncture for the first Double Strike hit and consume once.");
        resolver.ApplyPendingCombatDamage(firstHit, combat);
        var secondHit = resolver.ResolveSecondCombatHit(defenderPlayer, combat);
        Check(secondHit.Any(eventData => eventData.source == attacker &&
            eventData.target == blocker &&
            eventData.damage == 1),
            "The second Double Strike hit should retain the attack's Puncture calculation.");
    }

    private static void AquaticAmbushCombatRemovalSmoke()
    {
        var board = new BoardState();
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        var attacker = AquaticAmbushCard(29009);
        var blocker = Instance(29010);
        Check(board.AddCardToBoard(attackerPlayer, attacker, BiomeType.Wetlands) &&
            attacker.Migrate(BiomeType.Plains) &&
            board.AddCardToBoard(defenderPlayer, blocker, BiomeType.Plains),
            "The Ambush attacker should enter combat with a pending benefit.");
        var combat = CreateAquaticAmbushCombatState(attacker, blocker);
        Check(attacker.ResetForTurn() &&
            attacker.Migrate(BiomeType.Scorched_Earth),
            "Changing the attacker's biome should succeed before damage is resolved.");
        var resolver = new CombatResolver(board);
        var pending = resolver.ResolveFirstCombatHit(defenderPlayer, combat);
        Check(pending.Count == 0 &&
            blocker.GetCurrentHealth() == 5 &&
            attacker.HasAquaticAmbush(),
            "A dinosaur that changes biomes should leave combat without consuming or applying Ambush.");
    }

    private static void AquaticAmbushRunnerAfterMigrationSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var runner = AquaticAmbushCard(29011, runner: true);
        Check(board.AddCardToBoard(player, runner, BiomeType.Wetlands) &&
            runner.UntapCard() &&
            runner.Migrate(BiomeType.Plains) &&
            runner.ResetForTurn() &&
            board.MigrateWithRunner(player, runner, BiomeType.Scorched_Earth) &&
            runner.IsTapped() &&
            runner.HasAquaticAmbush(),
            "Runner should still migrate and preserve the Ambush state after normal migration was used.");
    }

    private static void AquaticAmbushPrintedPunctureDamageSmoke()
    {
        var board = new BoardState();
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        var attacker = AquaticAmbushCard(29012);
        var blocker = Instance(29013);
        Check(attacker.AddKeyword(Keywords.Puncture.Name, 1) &&
            board.AddCardToBoard(attackerPlayer, attacker, BiomeType.Wetlands) &&
            attacker.Migrate(BiomeType.Plains) &&
            board.AddCardToBoard(defenderPlayer, blocker, BiomeType.Plains),
            "The attacker should have both printed Puncture and pending Ambush.");
        var resolver = new CombatResolver(board);
        var pending = resolver.ResolveFirstCombatHit(defenderPlayer, CreateAquaticAmbushCombatState(attacker, blocker));
        resolver.ApplyPendingCombatDamage(pending, CreateAquaticAmbushCombatState(attacker, blocker));
        Check(blocker.GetCurrentHealth() == 2 &&
            !attacker.HasAquaticAmbush(),
            "Printed Puncture and Aquatic Ambush should not double the damage or leave a second pending effect.");
    }
}
