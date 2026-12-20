internal static partial class SmokeTests
{
    private static CardInstance KeenEyesDinosaur(long id, bool keenEyes = false, bool camo = false)
    {
        var keywords = new List<KeywordType>();
        if (keenEyes) keywords.Add(Keywords.KeenEyes);
        if (camo) keywords.Add(Keywords.Camo);
        return new CardInstance(
            new DinoCardData("Keen Eyes Dinosaur", TestCardIDs.FromInt(1), 2, 5, 3, 2, 2, 7, "species-12", (int)TribeType.Tyrannosaurs,
                new List<string> { Traits.Carnivore }, keywords), id);
    }

    private static void PutKeenEyesCard(BoardState board, PlayerState owner, CardInstance card, BiomeType biome)
    {
        Check(board.AddCardToBoard(owner, card, biome) && card.UntapCard(),
            "Keen Eyes fixture cards should enter play untapped.");
    }

    private static void KeenEyesTargetingSmoke()
    {
        var board = new BoardState();
        var sourcePlayer = new PlayerState(new Deck());
        var targetPlayer = new PlayerState(new Deck());
        var keenSource = KeenEyesDinosaur(50800, keenEyes: true);
        var normalSource = KeenEyesDinosaur(50801);
        var camoTarget = KeenEyesDinosaur(50802, camo: true);
        var normalTarget = KeenEyesDinosaur(50803);
        var friendlyTarget = KeenEyesDinosaur(50804, camo: true);
        var otherBiomeTarget = KeenEyesDinosaur(50805, camo: true);

        PutKeenEyesCard(board, sourcePlayer, keenSource, BiomeType.Tundra);
        PutKeenEyesCard(board, sourcePlayer, normalSource, BiomeType.Tundra);
        PutKeenEyesCard(board, targetPlayer, camoTarget, BiomeType.Tundra);
        PutKeenEyesCard(board, targetPlayer, normalTarget, BiomeType.Tundra);
        PutKeenEyesCard(board, sourcePlayer, friendlyTarget, BiomeType.Tundra);
        PutKeenEyesCard(board, targetPlayer, otherBiomeTarget, BiomeType.Wetlands);

        Check(board.CanTargetCard(keenSource, normalTarget) &&
            board.CanTargetCard(keenSource, camoTarget) &&
            !board.CanTargetCard(normalSource, camoTarget) &&
            board.CanTargetCard(normalSource, normalTarget),
            "Keen Eyes should target enemy Camo dinosaurs while normal targeting should only reach non-Camo enemies.");

        Check(!board.CanTargetCard(keenSource, friendlyTarget) &&
            !board.CanTargetCard(keenSource, keenSource) &&
            !board.CanTargetCard(keenSource, otherBiomeTarget),
            "Keen Eyes should preserve ownership, self-target, and biome restrictions.");
    }

    private static void KeenEyesValidationSmoke()
    {
        var board = new BoardState();
        var sourcePlayer = new PlayerState(new Deck());
        var targetPlayer = new PlayerState(new Deck());
        var keenSource = KeenEyesDinosaur(50810, keenEyes: true);
        var ordinarySource = KeenEyesDinosaur(50818);
        var camoTarget = KeenEyesDinosaur(50811, camo: true);
        var ordinaryTarget = KeenEyesDinosaur(50812);
        var outsideSource = KeenEyesDinosaur(50813, keenEyes: true);
        var outsideTarget = KeenEyesDinosaur(50814, camo: true);
        var instant = new CardInstance(
            new EffectCardData("Keen Eyes Instant", TestCardIDs.FromInt(50815), 0, 991, CardType.Instant), 50815);

        PutKeenEyesCard(board, sourcePlayer, keenSource, BiomeType.Tundra);
        PutKeenEyesCard(board, sourcePlayer, ordinarySource, BiomeType.Tundra);
        PutKeenEyesCard(board, targetPlayer, camoTarget, BiomeType.Tundra);
        PutKeenEyesCard(board, targetPlayer, ordinaryTarget, BiomeType.Tundra);
        PutKeenEyesCard(board, targetPlayer, outsideTarget, BiomeType.Wetlands);

        Check(!board.CanTargetCard(instant, camoTarget) &&
            !board.CanTargetCard(keenSource, instant) &&
            !board.CanTargetCard(outsideSource, camoTarget) &&
            !board.CanTargetCard(keenSource, outsideTarget) &&
            !board.CanTargetCard(null!, camoTarget) &&
            !board.CanTargetCard(keenSource, null!),
            "Keen Eyes should reject non-Dinosaurs, off-board cards, cross-biome targets, and null arguments.");

        Check(camoTarget.IsCamoActive() &&
            !board.CanTargetCard(KeenEyesDinosaur(50816), camoTarget) &&
            camoTarget.IsCamoActive(),
            "An off-board normal source should not bypass Camo, and illegal checks should not break Camo.");

        Check(camoTarget.BreakCamo() &&
            !camoTarget.IsCamoActive() &&
            board.CanTargetCard(ordinarySource, camoTarget) &&
            board.CanTargetCard(keenSource, camoTarget) &&
            board.CanTargetCard(keenSource, camoTarget),
            "Broken Camo should no longer require Keen Eyes, and repeated checks should remain harmless.");

        Check(ordinaryTarget.IsInPlay() && camoTarget.IsInPlay() &&
            board.CanTargetCard(keenSource, ordinaryTarget),
            "A Keen Eyes source without a Camo target should still obey ordinary target rules.");
    }
}
