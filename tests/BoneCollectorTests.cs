internal static partial class SmokeTests
{
    private static void AddTarpitCards(PlayerState player, int count, long firstID)
    {
        for (var index = 0; index < count; index++)
        {
            var card = Instance(firstID + index);
            Check(card.SendToTarpits() && player.AddCardToTarpits(card),
                "The test card should be added to its controller's tarpits.");
        }
    }

    private static CardInstance AddBoneCollector(BoardState board, PlayerState player, long id)
    {
        var collector = Instance(id, keywords: new List<KeywordType> { Keywords.BoneCollector });
        Check(board.AddCardToBoard(player, collector, BiomeType.Tundra),
            "The Bone Collector should enter play.");
        return collector;
    }

    private static void BoneCollectorThresholdSmoke()
    {
        var thresholds = new[] { (0, 0), (1, 0), (2, 1), (3, 1), (4, 2), (5, 2), (6, 3), (8, 3) };
        foreach (var (tarpitCount, expectedBonus) in thresholds)
        {
            var board = new BoardState();
            var player = new PlayerState(new Deck());
            var collector = AddBoneCollector(board, player, 1000 + tarpitCount);
            AddTarpitCards(player, tarpitCount, 1100 + tarpitCount * 10);
            Check(board.GetBoneCollectorBonus(collector) == expectedBonus &&
                board.GetEffectiveDefense(collector) == 2 + expectedBonus,
                $"Bone Collector should grant +{expectedBonus} DEF with {tarpitCount} controller tarpits cards.");
        }
    }

    private static void BoneCollectorOwnershipAndRawDefenseSmoke()
    {
        var board = new BoardState();
        var controller = new PlayerState(new Deck());
        var opponent = new PlayerState(new Deck());
        var collector = AddBoneCollector(board, controller, 1200);
        AddTarpitCards(opponent, 8, 1210);
        Check(board.GetBoneCollectorBonus(collector) == 0 &&
            board.GetEffectiveDefense(collector) == collector.GetCurrentDefense() &&
            collector.GetCurrentDefense() == 2,
            "The opponent's tarpits should not affect Bone Collector or raw DEF.");

        AddTarpitCards(controller, 6, 1300);
        Check(collector.GetCurrentDefense() == 2 &&
            board.GetEffectiveDefense(collector) == 5,
            "Bone Collector should add effective DEF without mutating raw current DEF.");

        var ordinary = Instance(1400);
        Check(board.AddCardToBoard(controller, ordinary, BiomeType.Tundra) &&
            board.GetBoneCollectorBonus(ordinary) == 0 &&
            board.GetEffectiveDefense(ordinary) == ordinary.GetCurrentDefense(),
            "A dinosaur without Bone Collector should receive no bonus.");
    }

    private static void BoneCollectorDynamicDefenseSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var collector = AddBoneCollector(board, player, 1500);
        Check(board.GetEffectiveDefense(collector) == 2,
            "Bone Collector should begin with no bonus.");
        AddTarpitCards(player, 2, 1510);
        Check(board.GetEffectiveDefense(collector) == 3,
            "Adding two tarpits cards should dynamically add one effective DEF.");
        AddTarpitCards(player, 4, 1520);
        Check(board.GetEffectiveDefense(collector) == 5,
            "Adding six total tarpits cards should dynamically add three effective DEF.");
        AddTarpitCards(player, 4, 1530);
        Check(board.GetEffectiveDefense(collector) == 5,
            "Bone Collector should cap its bonus at +3 DEF.");
    }

    private static void BoneCollectorArmorAndLifecycleSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var collector = AddBoneCollector(board, player, 1600);
        AddTarpitCards(player, 4, 1610);
        Check(collector.ApplyArmorDamage(1) &&
            collector.GetCurrentDefense() == 1 &&
            board.GetEffectiveDefense(collector) == 3,
            "Bone Collector should add its bonus to current DEF after armor damage.");
        Check(board.RemoveCardFromBoard(collector) &&
            board.GetBoneCollectorBonus(collector) == 0 &&
            board.GetEffectiveDefense(collector) == collector.GetCurrentDefense(),
            "A Bone Collector outside the board should receive no board-based bonus.");
    }

    private static void BoneCollectorTarpitRemovalAndKeywordSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var collector = AddBoneCollector(board, player, 1700);
        AddTarpitCards(player, 6, 1710);
        Check(board.GetEffectiveDefense(collector) == 5,
            "Six tarpits cards should provide the maximum Bone Collector DEF.");
        Check(player.Tarpits.Pop() != null &&
            player.Tarpits.Pop() != null &&
            board.GetEffectiveDefense(collector) == 4,
            "Removing tarpits cards should dynamically reduce the Bone Collector bonus.");
        Check(collector.RemoveKeyword(Keywords.BoneCollector.Name, 1) &&
            board.GetBoneCollectorBonus(collector) == 0 &&
            board.GetEffectiveDefense(collector) == collector.GetCurrentDefense(),
            "Removing Bone Collector should immediately remove its effective DEF bonus.");
    }

    private static void BoneCollectorCountsCardsSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var collector = AddBoneCollector(board, player, 1800);
        var effect = new CardInstance(new EffectCardData("Tarpit Effect", TestCardIDs.FromInt(1), 0, 1, CardType.Instant), 1801);
        Check(effect.SendToTarpits() && player.AddCardToTarpits(effect),
            "A non-dinosaur card should be placed in the controller's tarpits.");
        AddTarpitCards(player, 1, 1810);
        Check(board.GetBoneCollectorBonus(collector) == 1,
            "Bone Collector should count ordinary tarpits cards regardless of card type.");
    }

    private static void BoneCollectorMultipleCollectorsSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var first = AddBoneCollector(board, player, 1900);
        var second = AddBoneCollector(board, player, 1901);
        AddTarpitCards(player, 4, 1910);
        Check(board.GetEffectiveDefense(first) == 4 &&
            board.GetEffectiveDefense(second) == 4,
            "Multiple Bone Collectors should independently receive the same controller-tarpits bonus.");
    }

    private static void BoneCollectorCombatDefenseSmoke()
    {
        var board = new BoardState();
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        var attacker = Instance(2000);
        var blocker = AddBoneCollector(board, defenderPlayer, 2001);
        AddTarpitCards(defenderPlayer, 2, 2010);
        Check(board.AddCardToBoard(attackerPlayer, attacker, BiomeType.Tundra) &&
            attacker.ModifyCurrentAttack(1),
            "The attacker should be prepared with 4 ATK.");

        var combat = new CombatState();
        combat.BeginCombat();
        combat.Attackers.Add(attacker);
        combat.Blockers[attacker] = new List<CardInstance> { blocker };
        combat.BeginDamageStep();
        var pending = new List<(CardInstance source, CardInstance target, int damage)>();
        var resolver = new CombatResolver(board);
        resolver.ResolveBlockedAttack(defenderPlayer, attacker, combat.Blockers[attacker], pending, combat);
        Check(pending.Any(eventData => eventData.source == attacker &&
            eventData.target == blocker && eventData.damage == 1),
            "Combat damage should use Bone Collector's effective DEF rather than raw DEF.");
    }
}
