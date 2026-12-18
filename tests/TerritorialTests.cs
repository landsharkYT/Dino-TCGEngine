internal static partial class SmokeTests
{
    private static CardInstance TerritorialCard(long id)
    {
        return Instance(id, keywords: new List<KeywordType> { Keywords.Territorial });
    }

    private static void TerritorialLoneBonusSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var territorial = TerritorialCard(28000);
        Check(board.AddCardToBoard(player, territorial, BiomeType.Tundra),
            "The Territorial dinosaur should enter play.");
        Check(territorial.GetCurrentAttack() == 3 &&
            territorial.GetCurrentDefense() == 2 &&
            board.GetEffectiveAttack(territorial) == 5 &&
            board.GetEffectiveDefense(territorial) == 3,
            "A lone Territorial dinosaur should gain +2 effective ATK and +1 effective DEF without mutating raw stats.");
    }

    private static void TerritorialSameBiomeControllerSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var territorial = TerritorialCard(28001);
        var friendly = Instance(28002);
        Check(board.AddCardToBoard(player, territorial, BiomeType.Tundra) &&
            board.AddCardToBoard(player, friendly, BiomeType.Tundra) &&
            board.GetEffectiveAttack(territorial) == 3 &&
            board.GetEffectiveDefense(territorial) == 2,
            "A friendly dinosaur in the same biome should remove Territorial's bonus.");
        Check(board.SendCardToTarpits(friendly) &&
            board.GetEffectiveAttack(territorial) == 5 &&
            board.GetEffectiveDefense(territorial) == 3,
            "Removing the same-biome friendly dinosaur should restore Territorial's bonus.");
    }

    private static void TerritorialOpponentAndBiomeSmoke()
    {
        var opponentBoard = new BoardState();
        var player = new PlayerState(new Deck());
        var opponent = new PlayerState(new Deck());
        var territorial = TerritorialCard(28003);
        var opposing = Instance(28004);
        Check(opponentBoard.AddCardToBoard(player, territorial, BiomeType.Tundra) &&
            opponentBoard.AddCardToBoard(opponent, opposing, BiomeType.Tundra) &&
            opponentBoard.GetEffectiveAttack(territorial) == 5 &&
            opponentBoard.GetEffectiveDefense(territorial) == 3,
            "An opposing dinosaur in the same biome should not remove Territorial's bonus.");

        var otherBiomeBoard = new BoardState();
        var otherBiomePlayer = new PlayerState(new Deck());
        var otherBiomeTerritorial = TerritorialCard(28005);
        var otherBiomeFriendly = Instance(28006);
        Check(otherBiomeBoard.AddCardToBoard(otherBiomePlayer, otherBiomeTerritorial, BiomeType.Tundra) &&
            otherBiomeBoard.AddCardToBoard(otherBiomePlayer, otherBiomeFriendly, BiomeType.Wetlands) &&
            otherBiomeBoard.GetEffectiveAttack(otherBiomeTerritorial) == 5 &&
            otherBiomeBoard.GetEffectiveDefense(otherBiomeTerritorial) == 3,
            "A friendly dinosaur in another biome should not remove Territorial's bonus.");
        Check(otherBiomeFriendly.Migrate(BiomeType.Plains) &&
            otherBiomeBoard.GetEffectiveAttack(otherBiomeTerritorial) == 5 &&
            otherBiomeBoard.GetEffectiveDefense(otherBiomeTerritorial) == 3,
            "Moving a non-contesting friendly dinosaur should leave Territorial's bonus active.");
    }

    private static void TerritorialMigrationRestoresBonusSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var territorial = TerritorialCard(28007);
        var friendly = Instance(28008);
        Check(board.AddCardToBoard(player, territorial, BiomeType.Tundra) &&
            board.AddCardToBoard(player, friendly, BiomeType.Tundra) &&
            board.GetEffectiveAttack(territorial) == 3,
            "The same-biome friendly dinosaur should suppress the initial bonus.");
        Check(friendly.Migrate(BiomeType.Wetlands) &&
            board.GetEffectiveAttack(territorial) == 5 &&
            board.GetEffectiveDefense(territorial) == 3,
            "Migrating the same-biome friendly dinosaur away should restore the bonus.");
    }

    private static void TerritorialCombatCalculationsSmoke()
    {
        var board = new BoardState();
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        var territorialAttacker = TerritorialCard(28009);
        Check(board.AddCardToBoard(attackerPlayer, territorialAttacker, BiomeType.Tundra),
            "The Territorial attacker should enter play.");
        var resolver = new CombatResolver(board);
        resolver.ResolveUnblockedAttack(defenderPlayer, territorialAttacker);
        Check(defenderPlayer.GetHealth() == 35,
            "Unblocked combat should use Territorial's +2 effective ATK.");

        var defenseBoard = new BoardState();
        var defenseAttackerPlayer = new PlayerState(new Deck());
        var defenseDefenderPlayer = new PlayerState(new Deck());
        var ordinaryAttacker = Instance(28010);
        var territorialBlocker = TerritorialCard(28011);
        Check(defenseBoard.AddCardToBoard(defenseAttackerPlayer, ordinaryAttacker, BiomeType.Tundra) &&
            defenseBoard.AddCardToBoard(defenseDefenderPlayer, territorialBlocker, BiomeType.Tundra),
            "The Territorial blocker and ordinary attacker should enter play.");
        var defenseResolver = new CombatResolver(defenseBoard);
        var combat = new CombatState();
        combat.BeginCombat();
        combat.Attackers.Add(ordinaryAttacker);
        combat.Blockers[ordinaryAttacker] = new List<CardInstance> { territorialBlocker };
        combat.BeginDamageStep();
        var pendingDamage = new List<(CardInstance source, CardInstance target, int damage)>();
        defenseResolver.ResolveBlockedAttack(defenseDefenderPlayer, ordinaryAttacker, combat.Blockers[ordinaryAttacker], pendingDamage, combat);
        defenseResolver.ApplyPendingCombatDamage(pendingDamage, combat);
        Check(territorialBlocker.GetCurrentHealth() == 5,
            "Blocked combat should use Territorial's +1 effective DEF.");
    }

    private static void TerritorialMultipleCardsSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var first = TerritorialCard(28012);
        var second = TerritorialCard(28013);
        Check(board.AddCardToBoard(player, first, BiomeType.Tundra) &&
            board.AddCardToBoard(player, second, BiomeType.Tundra) &&
            board.GetEffectiveAttack(first) == 3 &&
            board.GetEffectiveDefense(first) == 2 &&
            board.GetEffectiveAttack(second) == 3 &&
            board.GetEffectiveDefense(second) == 2,
            "Two friendly Territorial dinosaurs in one biome should both lose their bonuses.");
        Check(board.SendCardToTarpits(second) &&
            board.GetEffectiveAttack(first) == 5 &&
            board.GetEffectiveDefense(first) == 3,
            "The remaining Territorial dinosaur should regain its bonus when the other leaves play.");
    }

    private static void TerritorialKeywordLifecycleSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var card = Instance(28014);
        Check(board.AddCardToBoard(player, card, BiomeType.Tundra) &&
            board.GetEffectiveAttack(card) == 3 &&
            card.AddKeyword(Keywords.Territorial.Name, 1) &&
            board.GetEffectiveAttack(card) == 5 &&
            board.GetEffectiveDefense(card) == 3,
            "Adding Territorial to a lone dinosaur should grant its bonus immediately.");
        Check(card.RemoveKeyword(Keywords.Territorial.Name, 1) &&
            board.GetEffectiveAttack(card) == 3 &&
            board.GetEffectiveDefense(card) == 2,
            "Removing Territorial should immediately remove its effective bonuses.");
    }

    private static void TerritorialReentrySmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var card = TerritorialCard(28015);
        Check(board.AddCardToBoard(player, card, BiomeType.Tundra) &&
            board.GetEffectiveAttack(card) == 5 &&
            board.SendCardToTarpits(card) &&
            board.AddCardToBoard(player, card, BiomeType.Wetlands) &&
            board.GetEffectiveAttack(card) == 5 &&
            board.GetEffectiveDefense(card) == 3,
            "A Territorial dinosaur should regain its lone bonus after leaving and re-entering play.");
    }

    private static void TerritorialStatCompositionSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var ectotherm = Instance(28016,
            traits: new List<string> { Traits.Ectotherm },
            keywords: new List<KeywordType> { Keywords.Territorial, Keywords.BoneCollector });
        Check(board.AddCardToBoard(player, ectotherm, BiomeType.Scorched_Earth) &&
            board.GetEffectiveAttack(ectotherm) == 7,
            "Territorial and hot-biome Ectotherm bonuses should stack with raw ATK.");
        Check(AddTarpitCardForTerritorial(player, 28017) &&
            AddTarpitCardForTerritorial(player, 28018) &&
            board.GetEffectiveDefense(ectotherm) == 4,
            "Territorial and Bone Collector bonuses should stack with effective DEF.");
        Check(ectotherm.ApplyArmorDamage(1) &&
            ectotherm.GetCurrentDefense() == 1 &&
            board.GetEffectiveDefense(ectotherm) == 3,
            "Armor damage should reduce raw current DEF before effective Territorial and Bone Collector bonuses.");
    }

    private static bool AddTarpitCardForTerritorial(PlayerState player, long id)
    {
        var card = Instance(id);
        return card.SendToTarpits() && player.AddCardToTarpits(card);
    }

    private static void TerritorialDamageTimingSmoke()
    {
        var board = new BoardState();
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        var attacker = TerritorialCard(28019);
        var blocker = Instance(28020);
        Check(board.AddCardToBoard(attackerPlayer, attacker, BiomeType.Tundra) &&
            board.AddCardToBoard(defenderPlayer, blocker, BiomeType.Tundra),
            "The Territorial attacker and blocker should enter play.");
        var combat = new CombatState();
        combat.BeginCombat();
        combat.Attackers.Add(attacker);
        combat.Blockers[attacker] = new List<CardInstance> { blocker };
        combat.BeginDamageStep();
        var friendly = Instance(28021);
        Check(board.AddCardToBoard(attackerPlayer, friendly, BiomeType.Tundra),
            "A friendly dinosaur should enter after combat declaration.");
        var resolver = new CombatResolver(board);
        var pendingDamage = new List<(CardInstance source, CardInstance target, int damage)>();
        resolver.ResolveBlockedAttack(defenderPlayer, attacker, combat.Blockers[attacker], pendingDamage, combat);
        Check(pendingDamage.Any(eventData => eventData.source == attacker &&
            eventData.target == blocker &&
            eventData.damage == 1),
            "Territorial's attack bonus should be recalculated at damage time after its bonus is lost.");
    }

    private static void TerritorialCombinedCombatSmoke()
    {
        var board = new BoardState();
        var attackerPlayer = new PlayerState(new Deck());
        var defenderPlayer = new PlayerState(new Deck());
        var attacker = TerritorialCard(28022);
        var blocker = TerritorialCard(28023);
        Check(board.AddCardToBoard(attackerPlayer, attacker, BiomeType.Tundra) &&
            board.AddCardToBoard(defenderPlayer, blocker, BiomeType.Tundra),
            "Opposing Territorial dinosaurs should enter the same biome.");
        var combat = new CombatState();
        combat.BeginCombat();
        combat.Attackers.Add(attacker);
        combat.Blockers[attacker] = new List<CardInstance> { blocker };
        combat.BeginDamageStep();
        var resolver = new CombatResolver(board);
        var pendingDamage = new List<(CardInstance source, CardInstance target, int damage)>();
        resolver.ResolveBlockedAttack(defenderPlayer, attacker, combat.Blockers[attacker], pendingDamage, combat);
        resolver.ApplyPendingCombatDamage(pendingDamage, combat);
        Check(attacker.GetCurrentHealth() == 3 &&
            blocker.GetCurrentHealth() == 3,
            "Territorial's effective ATK and DEF should both apply in the same blocked combat.");
    }
}
