internal static partial class SmokeTests
{
    private static CardInstance DecomposeCard(long id)
    {
        return Instance(id, keywords: new List<KeywordType> { Keywords.Decompose });
    }

    private static void DecomposeBoardTransferSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var opponent = new PlayerState(new Deck());
        var decomposer = DecomposeCard(26000);
        Check(board.AddCardToBoard(player, decomposer, BiomeType.Tundra),
            "The Decompose dinosaur should enter play.");
        Check(board.SendCardToTarpits(decomposer),
            "boardState should send the Decompose dinosaur to the tarpits.");
        Check(player.GetCurrentBiomass() == 1 && opponent.GetCurrentBiomass() == 0,
            "A boardState tarpits transfer should grant one biomass only to the controller.");
    }

    private static void DecomposeCollectedTransferSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var decomposer = DecomposeCard(26001);
        Check(board.AddCardToBoard(player, decomposer, BiomeType.Tundra) &&
            decomposer.SendToTarpits(),
            "The Decompose dinosaur should be directly moved to the tarpits while registered on the board.");
        Check(board.CollectCardsSentToTarpits(),
            "boardState should collect a directly moved tarpits card.");
        Check(player.GetCurrentBiomass() == 1 && player.Tarpits.Size() == 1,
            "Collecting a directly moved Decompose card should grant one biomass.");
    }

    private static void DecomposeKeywordAndOwnershipSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var opponent = new PlayerState(new Deck());
        var ordinary = Instance(26002);
        var decomposer = DecomposeCard(26003);
        Check(board.AddCardToBoard(player, ordinary, BiomeType.Tundra) &&
            board.AddCardToBoard(opponent, decomposer, BiomeType.Tundra),
            "The ordinary and opponent-controlled cards should enter play.");
        Check(board.SendCardToTarpits(ordinary) && player.GetCurrentBiomass() == 0,
            "A card without Decompose should grant no biomass.");
        Check(board.SendCardToTarpits(decomposer) &&
            opponent.GetCurrentBiomass() == 1 &&
            player.GetCurrentBiomass() == 0,
            "Decompose biomass should go to the card's controller, not the opponent.");
    }

    private static void DecomposeCombatLethalSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(blocker.AddKeyword(Keywords.Decompose.Name, 1) && attacker.ModifyCurrentAttack(7),
            "The blocker should have Decompose and the attacker should be lethal.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) &&
            game.DeclareBlocker(defenderPlayer, attacker, blocker) &&
            game.FinishBlockerDeclaration() &&
            game.ResolveCombat(),
            "Combat lethal resolution should complete.");
        Check(blocker.GetCurrentZoneName() == CardZones.Tarpits &&
            defenderPlayer.GetCurrentBiomass() == 1,
            "Combat lethal resolution should trigger Decompose for the defeated blocker.");
    }

    private static void DecomposePoisonThresholdSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        Check(blocker.AddKeyword(Keywords.Decompose.Name, 1) &&
            blocker.AddCounter(Counters.Poison.Name, 1) &&
            blocker.AddCounter(Counters.Poison.Name, 1) &&
            attacker.AddKeyword(Keywords.Venomous.Name, 1),
            "The blocker should be one Poison counter away from its threshold.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }) &&
            game.DeclareBlocker(defenderPlayer, attacker, blocker) &&
            game.FinishBlockerDeclaration() &&
            game.ResolveCombat(),
            "Poison-threshold combat should complete.");
        Check(blocker.GetCurrentZoneName() == CardZones.Tarpits &&
            defenderPlayer.GetCurrentBiomass() == 1,
            "A Poison-threshold death should trigger Decompose.");
    }

    private static void DecomposeUpkeepDeathSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var decomposer = DecomposeCard(26004);
        Check(board.AddCardToBoard(player, decomposer, BiomeType.Tundra) &&
            decomposer.AddCounter(Counters.Bleed.Name, 1) &&
            decomposer.ModifyCurrentHealthWithoutDeathResolution(-4, false),
            "The Decompose dinosaur should be prepared for lethal Bleed during Upkeep.");
        Check(board.ResolveUpkeep(player),
            "Upkeep should resolve the lethal Bleed.");
        Check(decomposer.GetCurrentZoneName() == CardZones.Tarpits &&
            player.GetCurrentBiomass() == 1,
            "An Upkeep death should trigger Decompose.");
    }

    private static void DecomposeSingleTransferSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var decomposer = DecomposeCard(26005);
        Check(board.AddCardToBoard(player, decomposer, BiomeType.Tundra) &&
            board.SendCardToTarpits(decomposer) &&
            !board.SendCardToTarpits(decomposer) &&
            board.CollectCardsSentToTarpits() &&
            board.CollectCardsSentToTarpits(),
            "The same card should be transferred to the tarpits at most once.");
        Check(player.GetCurrentBiomass() == 1 && player.Tarpits.Size() == 1,
            "One tarpits transfer should grant exactly one biomass.");
    }
}
