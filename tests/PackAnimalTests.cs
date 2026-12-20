internal static partial class SmokeTests
{
    private static CardInstance PackAnimalCard(
        long id,
        string speciesKey = "species-12")
    {
        var data = new DinoCardData(
            "Packosaurus",
            TestCardIDs.FromInt(1),
            2,
            5,
            3,
            2,
            2,
            7,
            speciesKey,
            (int)TribeType.Tyrannosaurs,
            new List<string>(),
            new List<KeywordType> { Keywords.PackAnimal });
        return new CardInstance(data, id);
    }

    private static void PackAnimalBonusSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var first = PackAnimalCard(31000);
        var second = PackAnimalCard(31001);
        Check(board.AddCardToBoard(player, first, BiomeType.Tundra) &&
            board.GetPackAnimalBonus(first) == 0 &&
            board.GetEffectiveAttack(first) == 3,
            "One Pack Animal should receive no Pack Animal bonus.");
        Check(board.AddCardToBoard(player, second, BiomeType.Tundra) &&
            board.GetPackAnimalBonus(first) == 1 &&
            board.GetPackAnimalBonus(second) == 1 &&
            board.GetEffectiveAttack(first) == 4 &&
            board.GetEffectiveAttack(second) == 4,
            "Two same-species friendly Pack Animals should each receive +1 ATK.");
    }

    private static void PackAnimalScopeSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var opponent = new PlayerState(new Deck());
        var packAnimal = PackAnimalCard(31002, "species-12");
        var differentSpecies =
            PackAnimalCard(31003, "species-13");
        var ordinary = Instance(31004);
        var opposing = PackAnimalCard(31005, "species-12");
        var otherBiome = PackAnimalCard(31006, "species-12");
        Check(board.AddCardToBoard(player, packAnimal, BiomeType.Tundra) &&
            board.AddCardToBoard(player, differentSpecies, BiomeType.Tundra) &&
            board.AddCardToBoard(player, ordinary, BiomeType.Tundra) &&
            board.AddCardToBoard(opponent, opposing, BiomeType.Tundra) &&
            board.AddCardToBoard(player, otherBiome, BiomeType.Wetlands) &&
            board.GetPackAnimalBonus(packAnimal) == 0,
            "Only same-species friendly Pack Animals in the same biome should count.");
        Check(differentSpecies.GetSpeciesKey() != packAnimal.GetSpeciesKey() &&
            board.GetPackAnimalBonus(differentSpecies) == 0 &&
            board.GetPackAnimalBonus(opposing) == 0 &&
            board.GetPackAnimalBonus(otherBiome) == 0,
            "Different species, non-Pack Animals, opposing dinosaurs, and other-biome dinosaurs should not count.");
    }

    private static void PackAnimalMigrationAndLifecycleSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var first = PackAnimalCard(31007);
        var companion = PackAnimalCard(31008);
        Check(board.AddCardToBoard(player, first, BiomeType.Tundra) &&
            board.AddCardToBoard(player, companion, BiomeType.Wetlands) &&
            board.GetPackAnimalBonus(first) == 0,
            "A same-species Pack Animal in another biome should not count initially.");
        Check(companion.Migrate(BiomeType.Tundra) &&
            board.GetPackAnimalBonus(first) == 1 &&
            board.GetPackAnimalBonus(companion) == 1,
            "Migration into the biome should immediately update the Pack Animal bonus.");
        Check(board.SendCardToTarpits(companion) &&
            board.GetPackAnimalBonus(first) == 0,
            "Leaving play should immediately remove the Pack Animal bonus.");
    }

    private static void PackAnimalCombatSmoke()
    {
        var board = new BoardState();
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        var attacker = PackAnimalCard(31009);
        var companion = PackAnimalCard(31010);
        Check(board.AddCardToBoard(attackerPlayer, attacker, BiomeType.Tundra) &&
            board.AddCardToBoard(attackerPlayer, companion, BiomeType.Tundra),
            "The Pack Animal attacker and same-species companion should enter play.");
        var resolver = new CombatResolver(board);
        resolver.ResolveUnblockedAttack(defenderPlayer, attacker);
        Check(defenderPlayer.GetHealth() == 36,
            "Unblocked combat should use Pack Animal's +1 effective ATK.");
    }

    private static void PackAnimalNoCapAndRawAttackSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var pack = new[] { PackAnimalCard(31011), PackAnimalCard(31012), PackAnimalCard(31013), PackAnimalCard(31014) };
        foreach (var card in pack)
        {
            Check(board.AddCardToBoard(player, card, BiomeType.Tundra),
                "Each same-species Pack Animal should enter the shared biome.");
        }
        Check(pack.All(card => card.GetCurrentAttack() == 3) &&
            pack.All(card => board.GetPackAnimalBonus(card) == 3) &&
            pack.All(card => board.GetEffectiveAttack(card) == 6),
            "Pack Animal should grant one ATK per other same-species packmate without mutating raw ATK or capping.");
    }

    private static void PackAnimalKeywordLifecycleSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var first = PackAnimalCard(31015);
        var companion = Instance(31016);
        Check(board.AddCardToBoard(player, first, BiomeType.Tundra) &&
            board.AddCardToBoard(player, companion, BiomeType.Tundra) &&
            board.GetPackAnimalBonus(first) == 0,
            "A non-Pack companion should not provide a Pack Animal bonus.");
        Check(companion.AddKeyword(Keywords.PackAnimal.Name, 1) &&
            board.GetPackAnimalBonus(first) == 1 &&
            board.GetPackAnimalBonus(companion) == 1,
            "Adding Pack Animal should immediately update both same-species dinosaurs.");
        Check(companion.RemoveKeyword(Keywords.PackAnimal.Name, 1) &&
            board.GetPackAnimalBonus(first) == 0,
            "Removing Pack Animal should immediately remove its contribution.");
    }

    private static void PackAnimalReentryAndZonesSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var first = PackAnimalCard(31017);
        var companion = PackAnimalCard(31018);
        Check(board.AddCardToBoard(player, first, BiomeType.Tundra) &&
            board.AddCardToBoard(player, companion, BiomeType.Tundra) &&
            board.GetPackAnimalBonus(first) == 1 &&
            board.SendCardToTarpits(companion) &&
            board.GetPackAnimalBonus(first) == 0 &&
            board.AddCardToBoard(player, companion, BiomeType.Wetlands) &&
            board.GetPackAnimalBonus(first) == 0,
            "Tarpits and re-entry should clear stale Pack Animal counting and use the new biome.");
        Check(companion.Migrate(BiomeType.Tundra) &&
            board.GetPackAnimalBonus(first) == 1,
            "A re-entered Pack Animal should count after migrating into the pack's biome.");

        var handCard = PackAnimalCard(31019);
        Check(handCard.GetCurrentZoneName() != CardZones.InPlay &&
            board.GetPackAnimalBonus(first) == 1,
            "A Pack Animal outside play should never count toward a bonus.");
    }

    private static void PackAnimalStatCompositionSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var ectotherm = Instance(31020,
            traits: new List<string> { Traits.Ectotherm },
            keywords: new List<KeywordType> { Keywords.PackAnimal });
        var companion = PackAnimalCard(31021);
        Check(board.AddCardToBoard(player, ectotherm, BiomeType.Scorched_Earth) &&
            board.AddCardToBoard(player, companion, BiomeType.Scorched_Earth) &&
            ectotherm.ModifyCurrentAttack(2) &&
            ectotherm.GetCurrentAttack() == 5 &&
            board.GetEffectiveAttack(ectotherm) == 8,
            "Pack Animal should stack with explicit ATK and hot-biome Ectotherm bonuses without changing raw ATK.");
    }

    private static void PackAnimalAttackFloorSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var first = PackAnimalCard(31022);
        var companion = PackAnimalCard(31023);
        Check(board.AddCardToBoard(player, first, BiomeType.Tundra) &&
            board.AddCardToBoard(player, companion, BiomeType.Tundra) &&
            first.ModifyCurrentAttack(-3) &&
            first.GetCurrentAttack() == 0 &&
            board.GetEffectiveAttack(first) == 1,
            "Pack Animal should raise effective ATK above a zero raw ATK floor when a packmate qualifies.");
    }

    private static void PackAnimalDynamicDamageTimingSmoke()
    {
        var board = new BoardState();
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        var attacker = PackAnimalCard(31024);
        var companion = PackAnimalCard(31025);
        var blocker = Instance(31026);
        Check(board.AddCardToBoard(attackerPlayer, attacker, BiomeType.Tundra) &&
            board.AddCardToBoard(attackerPlayer, companion, BiomeType.Tundra) &&
            board.AddCardToBoard(defenderPlayer, blocker, BiomeType.Tundra),
            "The Pack Animal combatants should enter play.");
        var combat = new CombatState();
        combat.BeginCombat();
        combat.Attackers.Add(attacker);
        combat.Blockers[attacker] = new List<CardInstance> { blocker };
        combat.BeginDamageStep();
        Check(board.SendCardToTarpits(companion),
            "The packmate should leave before damage is calculated.");
        var resolver = new CombatResolver(board);
        var pendingDamage = new List<(CardInstance source, CardInstance target, int damage)>();
        resolver.ResolveBlockedAttack(defenderPlayer, attacker, combat.Blockers[attacker], pendingDamage, combat);
        Check(pendingDamage.Any(eventData => eventData.source == attacker &&
            eventData.target == blocker &&
            eventData.damage == 1),
            "Combat damage should use the Pack Animal bonus state at damage calculation time.");
    }

    private static void PackAnimalCombatKeywordCompositionSmoke()
    {
        var punctureBoard = new BoardState();
        var punctureAttackerPlayer = new PlayerState(new Deck());
        var punctureDefenderPlayer = new PlayerState(new Deck());
        var punctureAttacker = PackAnimalCard(31027);
        var punctureCompanion = PackAnimalCard(31028);
        var punctureBlocker = Instance(31029);
        Check(punctureAttacker.AddKeyword(Keywords.Puncture.Name, 1) &&
            punctureBoard.AddCardToBoard(punctureAttackerPlayer, punctureAttacker, BiomeType.Tundra) &&
            punctureBoard.AddCardToBoard(punctureAttackerPlayer, punctureCompanion, BiomeType.Tundra) &&
            punctureBoard.AddCardToBoard(punctureDefenderPlayer, punctureBlocker, BiomeType.Tundra),
            "The Puncture Pack Animal attacker should enter with a same-species packmate.");
        var punctureCombat = CreateAquaticAmbushCombatState(punctureAttacker, punctureBlocker);
        var punctureResolver = new CombatResolver(punctureBoard);
        var puncturePending = punctureResolver.ResolveFirstCombatHit(punctureDefenderPlayer, punctureCombat);
        Check(puncturePending.Any(eventData => eventData.source == punctureAttacker && eventData.damage == 4),
            "Puncture should use Pack Animal's effective ATK while ignoring DEF.");

        var doubleBoard = new BoardState();
        var doubleAttackerPlayer = new PlayerState(new Deck());
        var doubleDefenderPlayer = new PlayerState(new Deck());
        var doubleAttacker = PackAnimalCard(31030);
        var doubleCompanion = PackAnimalCard(31031);
        var doubleBlocker = Instance(31032);
        Check(doubleAttacker.AddKeyword(Keywords.DoubleStrike.Name, 1) &&
            doubleBoard.AddCardToBoard(doubleAttackerPlayer, doubleAttacker, BiomeType.Tundra) &&
            doubleBoard.AddCardToBoard(doubleAttackerPlayer, doubleCompanion, BiomeType.Tundra) &&
            doubleBoard.AddCardToBoard(doubleDefenderPlayer, doubleBlocker, BiomeType.Tundra),
            "The Double Strike Pack Animal attacker should enter with a same-species packmate.");
        var doubleCombat = CreateAquaticAmbushCombatState(doubleAttacker, doubleBlocker);
        var doubleResolver = new CombatResolver(doubleBoard);
        var firstHit = doubleResolver.ResolveFirstCombatHit(doubleDefenderPlayer, doubleCombat);
        var secondHit = doubleResolver.ResolveSecondCombatHit(doubleDefenderPlayer, doubleCombat);
        Check(firstHit.Any(eventData => eventData.source == doubleAttacker && eventData.damage == 1) &&
            secondHit.Any(eventData => eventData.source == doubleAttacker && eventData.damage == 1),
            "Double Strike should split Pack Animal's effective ATK after DEF calculation.");

        var stampedeBoard = new BoardState();
        var stampedeAttackerPlayer = new PlayerState(new Deck());
        var stampedeDefenderPlayer = new PlayerState(new Deck());
        var stampedeAttacker = PackAnimalCard(31033);
        var stampedeCompanion = PackAnimalCard(31034);
        var stampedeBlocker = Instance(31035);
        Check(stampedeAttacker.AddKeyword(Keywords.Stampede.Name, 1) &&
            stampedeAttacker.ModifyCurrentAttack(4) &&
            stampedeBoard.AddCardToBoard(stampedeAttackerPlayer, stampedeAttacker, BiomeType.Tundra) &&
            stampedeBoard.AddCardToBoard(stampedeAttackerPlayer, stampedeCompanion, BiomeType.Tundra) &&
            stampedeBoard.AddCardToBoard(stampedeDefenderPlayer, stampedeBlocker, BiomeType.Tundra),
            "The Stampede Pack Animal attacker should enter with seven raw ATK and a same-species packmate.");
        var stampedeCombat = CreateAquaticAmbushCombatState(stampedeAttacker, stampedeBlocker);
        var stampedeResolver = new CombatResolver(stampedeBoard);
        var stampedePending = new List<(CardInstance source, CardInstance target, int damage)>();
        stampedeResolver.ResolveBlockedAttack(stampedeDefenderPlayer, stampedeAttacker, stampedeCombat.Blockers[stampedeAttacker], stampedePending, stampedeCombat);
        Check(stampedeDefenderPlayer.GetHealth() == 39,
            "Stampede should use Pack Animal's effective ATK when assigning excess damage.");
    }
}
