internal static partial class SmokeTests
{
    private static CardInstance FrenziedCard(
        long id,
        List<string>? traits = null,
        List<KeywordType>? keywords = null)
    {
        var allKeywords = keywords ?? new List<KeywordType>();
        if (!allKeywords.Contains(Keywords.Frenzied))
        {
            allKeywords = new List<KeywordType>(allKeywords) { Keywords.Frenzied };
        }
        return Instance(id, traits, allKeywords);
    }

    private static void AddUntapped(BoardState board, PlayerState player, CardInstance card, BiomeType biome = BiomeType.Plains)
    {
        Check(board.AddCardToBoard(player, card, biome) && card.UntapCard(),
            "The direct Frenzied fixture card should enter play untapped.");
    }

    private static bool DeclareDirectFrenzied(
        BoardState board,
        PlayerState player,
        List<CardInstance> attackers,
        out CombatState combat)
    {
        combat = new CombatState();
        combat.BeginCombat();
        return new CombatResolver(board).DeclareAttackers(
            player, attackers, player, combat);
    }

    private static void FrenziedRequiredDeclarationSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var frenzied = FrenziedCard(61000);
        AddUntapped(board, player, frenzied);

        Check(!DeclareDirectFrenzied(board, player, new List<CardInstance>(), out var omittedCombat) &&
            !frenzied.IsTapped() && omittedCombat.Attackers.Count == 0,
            "Omitting an able Frenzied Dinosaur should reject the declaration without tapping it.");
        Check(DeclareDirectFrenzied(board, player, new List<CardInstance> { frenzied }, out var includedCombat) &&
            frenzied.IsTapped() && includedCombat.Attackers.Contains(frenzied),
            "Including an able Frenzied Dinosaur should succeed and declare it.");
    }

    private static void FrenziedIfAbleSmoke()
    {
        var tappedBoard = new BoardState();
        var tappedPlayer = new PlayerState(new Deck());
        var tapped = FrenziedCard(61001);
        Check(tappedBoard.AddCardToBoard(tappedPlayer, tapped, BiomeType.Plains),
            "The tapped Frenzied Dinosaur should enter play.");
        Check(tapped.IsTapped() &&
            DeclareDirectFrenzied(tappedBoard, tappedPlayer, new List<CardInstance>(), out _),
            "A tapped Frenzied Dinosaur may be omitted because it is not able to attack.");

        var coldBoard = new BoardState();
        var coldPlayer = new PlayerState(new Deck());
        var cold = FrenziedCard(61002, new List<string> { Traits.Ectotherm });
        Check(coldBoard.AddCardToBoard(coldPlayer, cold, BiomeType.Tundra),
            "The cold-restricted Frenzied Dinosaur should enter Tundra.");
        Check(cold.IsTapped() &&
            DeclareDirectFrenzied(coldBoard, coldPlayer, new List<CardInstance>(), out _),
            "A cold-restricted Ectotherm Frenzied Dinosaur may be omitted because it cannot attack.");
    }

    private static void FrenziedMultipleAndOptionalSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var first = FrenziedCard(61010);
        var second = FrenziedCard(61011);
        var ordinary = Instance(61012);
        AddUntapped(board, player, first);
        AddUntapped(board, player, second);
        AddUntapped(board, player, ordinary);

        Check(!DeclareDirectFrenzied(board, player, new List<CardInstance> { first }, out _) &&
            !first.IsTapped() && !second.IsTapped() && !ordinary.IsTapped(),
            "All able Frenzied dinosaurs must be included; partial selection should be atomic.");
        Check(DeclareDirectFrenzied(board, player, new List<CardInstance> { first, second, ordinary }, out var combat) &&
            combat.Attackers.Count == 3,
            "Multiple Frenzied dinosaurs and an optional normal attacker should all declare successfully.");

        var optionalBoard = new BoardState();
        var optionalPlayer = new PlayerState(new Deck());
        var optional = Instance(61013);
        AddUntapped(optionalBoard, optionalPlayer, optional);
        Check(DeclareDirectFrenzied(optionalBoard, optionalPlayer, new List<CardInstance>(), out var optionalCombat) &&
            optionalCombat.Attackers.Count == 0 && !optional.IsTapped(),
            "A non-Frenzied attacker remains optional.");
    }

    private static void FrenziedFailedDeclarationAtomicSmoke()
    {
        var board = new BoardState();
        var player = new PlayerState(new Deck());
        var frenzied = FrenziedCard(61020);
        var ordinary = Instance(61021);
        AddUntapped(board, player, frenzied);
        AddUntapped(board, player, ordinary);

        Check(!DeclareDirectFrenzied(board, player, new List<CardInstance> { ordinary }, out var combat) &&
            !frenzied.IsTapped() && !ordinary.IsTapped() && combat.Attackers.Count == 0,
            "A failed Frenzied declaration should leave every card untapped and out of combat.");

        var otherPlayer = new PlayerState(new Deck());
        var foreign = FrenziedCard(61022);
        AddUntapped(board, otherPlayer, foreign);
        Check(!DeclareDirectFrenzied(board, player, new List<CardInstance> { frenzied, foreign }, out _) &&
            !frenzied.IsTapped() && !foreign.IsTapped(),
            "An invalid foreign attacker should not partially tap a Frenzied selection.");
    }

    private static void FrenziedHasteBoundarySmoke()
    {
        var hasteBoard = new BoardState();
        var hastePlayer = new PlayerState(new Deck());
        var haste = FrenziedCard(61030, keywords: new List<KeywordType> { Keywords.Haste });
        Check(hasteBoard.AddCardToBoard(hastePlayer, haste, BiomeType.Plains) &&
            !haste.IsTapped() &&
            DeclareDirectFrenzied(hasteBoard, hastePlayer, new List<CardInstance> { haste }, out _),
            "A Haste Frenzied Dinosaur should attack immediately on its entry turn.");

        var normalBoard = new BoardState();
        var normalPlayer = new PlayerState(new Deck());
        var normal = FrenziedCard(61031);
        Check(normalBoard.AddCardToBoard(normalPlayer, normal, BiomeType.Plains) &&
            normal.IsTapped() &&
            !DeclareDirectFrenzied(normalBoard, normalPlayer, new List<CardInstance> { normal }, out var combat) &&
            normal.IsTapped() && combat.Attackers.Count == 0,
            "A non-Haste Frenzied Dinosaur cannot attack while tapped on its entry turn.");
    }

    private static void FrenziedInteractionBoundariesSmoke()
    {
        var camoBoard = new BoardState();
        var camoPlayer = new PlayerState(new Deck());
        var camoFrenzied = FrenziedCard(61040, keywords: new List<KeywordType> { Keywords.Camo });
        AddUntapped(camoBoard, camoPlayer, camoFrenzied);
        Check(camoFrenzied.IsCamoActive() &&
            !DeclareDirectFrenzied(camoBoard, camoPlayer, new List<CardInstance>(), out _) &&
            camoFrenzied.IsCamoActive(),
            "Omitting an able Camo Frenzied Dinosaur should preserve Camo after rejection.");
        Check(DeclareDirectFrenzied(camoBoard, camoPlayer, new List<CardInstance> { camoFrenzied }, out _) &&
            !camoFrenzied.IsCamoActive(),
            "A successfully declared Frenzied attacker should break Camo normally.");

        var duplicateBoard = new BoardState();
        var duplicatePlayer = new PlayerState(new Deck());
        var duplicate = FrenziedCard(61041);
        AddUntapped(duplicateBoard, duplicatePlayer, duplicate);
        Check(!DeclareDirectFrenzied(duplicateBoard, duplicatePlayer,
                new List<CardInstance> { duplicate, duplicate }, out var duplicateCombat) &&
            !duplicate.IsTapped() && duplicateCombat.Attackers.Count == 0,
            "Duplicate Frenzied attackers should be rejected without partial state changes.");
    }
}
