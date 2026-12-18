internal static partial class SmokeTests
{
    private static CardInstance HerdCard(long id)
    {
        return Instance(id, keywords: new List<KeywordType> { Keywords.Herd });
    }

    private static void HerdBonusThresholdSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var first = HerdCard(30000);
        var second = HerdCard(30001);
        var third = HerdCard(30002);
        Check(board.AddCardToBoard(player, first, BiomeType.Tundra) &&
            board.GetHerdBonus(first) == 0 &&
            board.GetEffectiveDefense(first) == 2,
            "One Herd dinosaur should receive no Herd bonus.");
        Check(board.AddCardToBoard(player, second, BiomeType.Tundra) &&
            board.GetHerdBonus(first) == 1 &&
            board.GetHerdBonus(second) == 1 &&
            board.GetEffectiveDefense(first) == 3 &&
            board.GetEffectiveDefense(second) == 3,
            "Two friendly Herd dinosaurs should each receive +1 DEF.");
        Check(board.AddCardToBoard(player, third, BiomeType.Tundra) &&
            board.GetHerdBonus(first) == 2 &&
            board.GetHerdBonus(second) == 2 &&
            board.GetHerdBonus(third) == 2 &&
            board.GetEffectiveDefense(first) == 4 &&
            board.GetEffectiveDefense(second) == 4 &&
            board.GetEffectiveDefense(third) == 4,
            "Three friendly Herd dinosaurs should each receive +2 DEF.");
    }

    private static void HerdOwnershipAndBiomeSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var opponent = new PlayerState(new Deck());
        var herd = HerdCard(30003);
        var friendlyOrdinary = Instance(30004);
        var opposingHerd = HerdCard(30005);
        var otherBiomeHerd = HerdCard(30006);
        Check(board.AddCardToBoard(player, herd, BiomeType.Tundra) &&
            board.AddCardToBoard(player, friendlyOrdinary, BiomeType.Tundra) &&
            board.AddCardToBoard(opponent, opposingHerd, BiomeType.Tundra) &&
            board.AddCardToBoard(player, otherBiomeHerd, BiomeType.Wetlands) &&
            board.GetHerdBonus(herd) == 0 &&
            board.GetHerdBonus(opposingHerd) == 0,
            "Only friendly Herd dinosaurs in the same biome should count toward Herd.");
        Check(friendlyOrdinary.Migrate(BiomeType.Wetlands) &&
            board.GetHerdBonus(herd) == 0,
            "A friendly non-Herd dinosaur should never count toward Herd.");
        Check(otherBiomeHerd.Migrate(BiomeType.Plains) &&
            board.GetHerdBonus(herd) == 0,
            "A Herd dinosaur in another biome should not count toward Herd.");
    }

    private static void HerdDynamicLifecycleSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var herd = HerdCard(30007);
        var companion = HerdCard(30008);
        Check(board.AddCardToBoard(player, herd, BiomeType.Tundra) &&
            board.AddCardToBoard(player, companion, BiomeType.Wetlands) &&
            board.GetEffectiveDefense(herd) == 2,
            "A Herd companion in another biome should not provide a bonus.");
        Check(companion.Migrate(BiomeType.Tundra) &&
            board.GetEffectiveDefense(herd) == 3,
            "Migrating a friendly Herd dinosaur into the biome should immediately add +1 DEF.");
        Check(board.SendCardToTarpits(companion) &&
            board.GetEffectiveDefense(herd) == 2,
            "Leaving play should immediately remove the Herd bonus.");
    }

    private static void HerdCombatCalculationSmoke()
    {
        var board = new BoardState();
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        var attacker = Instance(30009);
        var firstHerd = HerdCard(30010);
        var secondHerd = HerdCard(30011);
        Check(board.AddCardToBoard(attackerPlayer, attacker, BiomeType.Tundra) &&
            board.AddCardToBoard(defenderPlayer, firstHerd, BiomeType.Tundra) &&
            board.AddCardToBoard(defenderPlayer, secondHerd, BiomeType.Tundra),
            "The ordinary attacker and Herd blockers should enter the same biome.");
        var combat = new CombatState();
        combat.BeginCombat();
        combat.Attackers.Add(attacker);
        combat.Blockers[attacker] = new List<CardInstance> { firstHerd };
        combat.BeginDamageStep();
        var pendingDamage = new List<(CardInstance source, CardInstance target, int damage)>();
        var resolver = new CombatResolver(board);
        resolver.ResolveBlockedAttack(defenderPlayer, attacker, combat.Blockers[attacker], pendingDamage, combat);
        resolver.ApplyPendingCombatDamage(pendingDamage, combat);
        Check(firstHerd.GetCurrentHealth() == 5 &&
            attacker.GetCurrentHealth() == 4,
            "Herd's effective DEF should affect incoming combat damage while its bonus DEF affects outgoing damage normally.");
    }

    private static void HerdNoCapAndRawDefenseSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var herdCards = new[] { HerdCard(30012), HerdCard(30013), HerdCard(30014), HerdCard(30015) };
        foreach (var herd in herdCards)
        {
            Check(board.AddCardToBoard(player, herd, BiomeType.Tundra),
                "Each Herd dinosaur should enter the shared biome.");
        }
        Check(herdCards.All(herd => herd.GetCurrentDefense() == 2) &&
            herdCards.All(herd => board.GetHerdBonus(herd) == 3) &&
            herdCards.All(herd => board.GetEffectiveDefense(herd) == 5),
            "Herd should grant one DEF per other Herd dinosaur without a cap or raw-stat mutation.");
        Check(herdCards[0].ApplyArmorDamage(1) &&
            herdCards[0].GetCurrentDefense() == 1 &&
            board.GetEffectiveDefense(herdCards[0]) == 4,
            "Armor damage should reduce current DEF before the uncapped Herd bonus is applied.");
    }

    private static void HerdKeywordLifecycleSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var herd = HerdCard(30016);
        var companion = Instance(30017);
        Check(board.AddCardToBoard(player, herd, BiomeType.Tundra) &&
            board.AddCardToBoard(player, companion, BiomeType.Tundra) &&
            board.GetHerdBonus(herd) == 0,
            "A non-Herd companion should not provide a bonus.");
        Check(companion.AddKeyword(Keywords.Herd.Name, 1) &&
            board.GetHerdBonus(herd) == 1 &&
            board.GetHerdBonus(companion) == 1,
            "Adding Herd should immediately update both Herd dinosaurs.");
        Check(companion.RemoveKeyword(Keywords.Herd.Name, 1) &&
            board.GetHerdBonus(herd) == 0,
            "Removing Herd should immediately remove its contribution from the other dinosaur.");
    }

    private static void HerdReentryAndZoneSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var herd = HerdCard(30018);
        var companion = HerdCard(30019);
        Check(board.AddCardToBoard(player, herd, BiomeType.Tundra) &&
            board.AddCardToBoard(player, companion, BiomeType.Tundra) &&
            board.GetHerdBonus(herd) == 1 &&
            board.SendCardToTarpits(companion) &&
            board.GetHerdBonus(herd) == 0 &&
            board.AddCardToBoard(player, companion, BiomeType.Wetlands) &&
            board.GetHerdBonus(herd) == 0,
            "Tarpits and re-entry should remove stale Herd counting and use the new biome.");
        Check(companion.Migrate(BiomeType.Tundra) &&
            board.GetHerdBonus(herd) == 1,
            "A re-entered Herd dinosaur should count immediately after migrating into the biome.");

        var handHerd = HerdCard(30020);
        Check(handHerd.GetCurrentZoneName() != CardZones.InPlay &&
            board.GetHerdBonus(herd) == 1,
            "A Herd dinosaur outside play should never count toward the board bonus.");
    }

    private static void HerdCombatKeywordCompositionSmoke()
    {
        var board = new BoardState();
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        var attacker = Instance(30021);
        var blocker = HerdCard(30022);
        var herdCompanion = HerdCard(30023);
        Check(attacker.AddKeyword(Keywords.Crush.Name, 1) &&
            attacker.ModifyCurrentAttack(3) &&
            board.AddCardToBoard(attackerPlayer, attacker, BiomeType.Tundra) &&
            board.AddCardToBoard(defenderPlayer, blocker, BiomeType.Tundra) &&
            board.AddCardToBoard(defenderPlayer, herdCompanion, BiomeType.Tundra),
            "The Crush attacker and Herd blockers should enter play.");
        var crushCombat = new CombatState();
        crushCombat.BeginCombat();
        crushCombat.Attackers.Add(attacker);
        crushCombat.Blockers[attacker] = new List<CardInstance> { blocker };
        crushCombat.BeginDamageStep();
        var crushPending = new List<(CardInstance source, CardInstance target, int damage)>();
        var resolver = new CombatResolver(board);
        resolver.ResolveBlockedAttack(defenderPlayer, attacker, crushCombat.Blockers[attacker], crushPending, crushCombat);
        Check(crushPending.Any(eventData => eventData.source == attacker &&
            eventData.target == blocker &&
            eventData.damage == 4),
            "Crush should calculate damage using the Herd-adjusted DEF after armor damage.");

        var doubleStrike = Instance(30024, keywords: new List<KeywordType> { Keywords.DoubleStrike });
        var doubleStrikeBlocker = HerdCard(30025);
        var doubleStrikeCompanion = HerdCard(30026);
        var doubleBoard = new BoardState();
        var doubleAttackerPlayer = new PlayerState(new Deck());
        var doubleDefenderPlayer = new PlayerState(new Deck());
        Check(doubleBoard.AddCardToBoard(doubleAttackerPlayer, doubleStrike, BiomeType.Tundra) &&
            doubleBoard.AddCardToBoard(doubleDefenderPlayer, doubleStrikeBlocker, BiomeType.Tundra) &&
            doubleBoard.AddCardToBoard(doubleDefenderPlayer, doubleStrikeCompanion, BiomeType.Tundra) &&
            doubleStrike.ModifyCurrentAttack(4),
            "The Double Strike attacker and two Herd blockers should enter play.");
        var doubleCombat = new CombatState();
        doubleCombat.BeginCombat();
        doubleCombat.Attackers.Add(doubleStrike);
        doubleCombat.Blockers[doubleStrike] = new List<CardInstance> { doubleStrikeBlocker };
        doubleCombat.BeginDamageStep();
        var doubleResolver = new CombatResolver(doubleBoard);
        var firstHit = doubleResolver.ResolveFirstCombatHit(doubleDefenderPlayer, doubleCombat);
        var secondHit = doubleResolver.ResolveSecondCombatHit(doubleDefenderPlayer, doubleCombat);
        Check(firstHit.Any(eventData => eventData.source == doubleStrike && eventData.damage == 2) &&
            secondHit.Any(eventData => eventData.source == doubleStrike && eventData.damage == 2),
            "Double Strike should split damage after applying Herd-adjusted DEF.");
    }

    private static void HerdDynamicDamageTimingSmoke()
    {
        var board = new BoardState();
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        var attacker = Instance(30027);
        var blocker = HerdCard(30028);
        var companion = HerdCard(30029);
        Check(board.AddCardToBoard(attackerPlayer, attacker, BiomeType.Tundra) &&
            board.AddCardToBoard(defenderPlayer, blocker, BiomeType.Tundra) &&
            board.AddCardToBoard(defenderPlayer, companion, BiomeType.Tundra),
            "The Herd combatants should enter play.");
        var combat = new CombatState();
        combat.BeginCombat();
        combat.Attackers.Add(attacker);
        combat.Blockers[attacker] = new List<CardInstance> { blocker };
        combat.BeginDamageStep();
        Check(board.SendCardToTarpits(companion),
            "The Herd companion should leave before damage calculation.");
        var pendingDamage = new List<(CardInstance source, CardInstance target, int damage)>();
        var resolver = new CombatResolver(board);
        resolver.ResolveBlockedAttack(defenderPlayer, attacker, combat.Blockers[attacker], pendingDamage, combat);
        Check(pendingDamage.Any(eventData => eventData.source == attacker &&
            eventData.target == blocker &&
            eventData.damage == 1),
            "Combat damage should use the Herd bonus state at damage calculation time.");
    }

    private static void HerdStatCompositionSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var herd = HerdCard(30030);
        var territorial = Instance(30031, keywords: new List<KeywordType> { Keywords.Territorial, Keywords.BoneCollector });
        Check(board.AddCardToBoard(player, herd, BiomeType.Tundra) &&
            board.AddCardToBoard(player, territorial, BiomeType.Wetlands) &&
            AddTarpitCardForTerritorial(player, 30032) &&
            AddTarpitCardForTerritorial(player, 30033),
            "The Herd and separately scoped DEF modifiers should enter their test state.");
        Check(board.GetEffectiveDefense(herd) == 2 &&
            board.GetEffectiveDefense(territorial) == 4,
            "Herd and Territorial/Bone Collector-style effective DEF calculations should remain independently scoped.");
    }
}
