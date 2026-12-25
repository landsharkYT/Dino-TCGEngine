internal static partial class SmokeTests
{
    private static CardInstance UnearthedCard(
        long id,
        List<string>? traits = null,
        List<KeywordType>? extraKeywords = null,
        int printedCost = 2)
    {
        var keywords = extraKeywords == null
            ? new List<KeywordType>()
            : new List<KeywordType>(extraKeywords);
        keywords.Add(Keywords.Unearthed);
        var data = new DinoCardData(
            $"Unearthed {id}",
            TestCardIDs.FromInt((int)id),
            printedCost,
            5,
            3,
            2,
            2,
            7,
            "species-12",
            (int)TribeType.Tyrannosaurs,
            traits ?? new List<string>(),
            keywords);
        return new CardInstance(data, id);
    }

    private static bool PutInTarpits(PlayerState player, CardInstance card)
    {
        return card.SendToTarpits() && player.AddCardToTarpits(card);
    }

    private static void UnearthedBasicPlaySmoke()
    {
        var game = NewStartedGame(out var player, out var opponent);
        AdvanceToMain(game);
        var card = UnearthedCard(62000, extraKeywords: new List<KeywordType> { Keywords.SwallowWhole });
        var target = SizedDinosaur(62001, 2);
        var board = GameBoard(game);
        Check(PutInTarpits(player, card) && player.AddBiomass(4) && board.AddCardToBoard(opponent, target, BiomeType.Plains),
            "The Unearthed dinosaur should be in Tarpits with a funded play and an opposing target in Plains.");
        Check(!game.PlayUnearthed(player, card, BiomeType.Plains) && !game.PlayUnearthed(player, card, BiomeType.Tundra, target) &&
            player.Tarpits.Contains(card) && card.GetUnearthedCounter() == 0 && player.GetCurrentBiomass() == 4 && target.IsInPlay(),
            "Missing and wrong-biome targets should leave Tarpits, Biomass, and the Unearthed counter unchanged.");
        Check(game.PlayUnearthed(player, card, BiomeType.Plains, target) && opponent.Tarpits.Contains(target),
            "An Unearthed dinosaur should resolve Swallow Whole against its chosen target on entry.");
        Check(card.IsInPlay() && card.GetCurrentBiome() == BiomeType.Plains &&
            board.GetCardsInPlay().Contains(card) && !player.Tarpits.Contains(card) &&
            board.GetController(card) == player && card.GetUnearthedCounter() == 1 &&
            player.GetCurrentBiomass() == 0,
            "Unearthed should enter the chosen biome, leave Tarpits, join CardsInPlay, and set its controller.");
        Check(card.GetUnearthedPlayCost() == 6,
            "After its first Unearthed play, the next surcharge should be printed cost plus 4.");
    }

    private static void UnearthedValidationSmoke()
    {
        var game = NewStartedGame(out var player, out var opponent);
        AdvanceToMain(game);
        var board = GameBoard(game);
        var ordinary = Instance(62010);
        var instant = new CardInstance(
            new EffectCardData("Unearthed Instant", TestCardIDs.FromInt(62011), 0, 993, CardType.Instant), 62011);
        var missing = UnearthedCard(62012);
        var opponentCard = UnearthedCard(62013);
        var aquatic = UnearthedCard(62014, new List<string> { Traits.Aquatic });
        Check(PutInTarpits(player, ordinary) && PutInTarpits(player, instant) &&
            PutInTarpits(opponent, opponentCard) &&
            PutInTarpits(player, aquatic),
            "The valid Unearthed validation cards should enter their owners' Tarpits.");
        Check(player.AddBiomass(20) &&
            !game.PlayUnearthed(player, ordinary, BiomeType.Plains) &&
            !game.PlayUnearthed(player, instant, BiomeType.Plains) &&
            !game.PlayUnearthed(player, missing, BiomeType.Plains) &&
            !game.PlayUnearthed(opponent, opponentCard, BiomeType.Plains) &&
            !game.PlayUnearthed(null!, aquatic, BiomeType.Plains) &&
            !game.PlayUnearthed(player, null!, BiomeType.Plains),
            "Non-Unearthed, non-Dinosaur, absent, opposing, and null inputs should be rejected.");
        Check(PutInTarpits(player, UnearthedCard(62015)) &&
            !game.PlayUnearthed(player, player.Tarpits.Peek(), BiomeType.None),
            "An invalid biome should reject Unearthed.");
        Check(PutInTarpits(player, UnearthedCard(62016, new List<string> { Traits.Aquatic })) &&
            !game.PlayUnearthed(player, player.Tarpits.Peek(), BiomeType.Plains),
            "Aquatic entry restrictions should apply to Unearthed play.");
        Check(player.GetCurrentBiomass() == 20 &&
            player.Tarpits.Contains(aquatic),
            "Rejected Unearthed attempts should not spend Biomass or remove the card from Tarpits.");

        var outsideMain = NewStartedGame(out var outsidePlayer, out _);
        var outsideCard = UnearthedCard(62017);
        Check(PutInTarpits(outsidePlayer, outsideCard) &&
            !outsideMain.PlayUnearthed(outsidePlayer, outsideCard, BiomeType.Plains),
            "Unearthed should be rejected outside Main.");
        Check(!game.PlayUnearthed(player, UnearthedCard(62018), BiomeType.Plains),
            "An Unearthed card not in Tarpits should remain ineligible.");
        Check(board.GetCardsInPlay().Count == 0,
            "Rejected Unearthed attempts should not add cards to the board.");
    }

    private static void UnearthedTimingAndInactiveSmoke()
    {
        var game = NewStartedGame(out var player, out var opponent);
        var card = UnearthedCard(62020);
        Check(PutInTarpits(player, card) &&
            !game.PlayUnearthed(player, card, BiomeType.Plains) &&
            player.Tarpits.Contains(card),
            "Unearthed should be rejected while the game is still in setup.");
        AdvanceToMain(game);
        var opponentCard = UnearthedCard(62021);
        Check(PutInTarpits(opponent, opponentCard) &&
            !game.PlayUnearthed(opponent, opponentCard, BiomeType.Plains) &&
            opponent.Tarpits.Contains(opponentCard),
            "The non-active player should not Unearth a card.");
        var inactiveGame = NewStartedGame(out var inactivePlayer, out _);
        var inactiveCard = UnearthedCard(62022);
        Check(PutInTarpits(inactivePlayer, inactiveCard) &&
            inactivePlayer.AddBiomass(4),
            "The inactive-game fixture should be funded.");
        Check(!inactiveGame.PlayUnearthed(inactivePlayer, inactiveCard, BiomeType.Plains),
            "Unearthed should be rejected while the game is inactive.");
    }

    private static void UnearthedIncreasingCostSmoke()
    {
        var game = NewStartedGame(out var player, out _);
        AdvanceToMain(game);
        var card = UnearthedCard(62030, printedCost: 3);
        var board = GameBoard(game);
        Check(card.GetUnearthedPlayCost() == 5 && PutInTarpits(player, card) &&
            player.AddBiomass(5) && game.PlayUnearthed(player, card, BiomeType.Plains) &&
            card.GetUnearthedCounter() == 1 && player.GetCurrentBiomass() == 0,
            "The first Unearthed play should cost printed cost plus 2.");
        Check(board.SendCardToTarpits(card) && player.AddBiomass(7) &&
            game.PlayUnearthed(player, card, BiomeType.Plains) &&
            card.GetUnearthedCounter() == 2 && player.GetCurrentBiomass() == 0,
            "The second Unearthed play should cost printed cost plus 4.");
        Check(board.SendCardToTarpits(card) && player.AddBiomass(9) &&
            game.PlayUnearthed(player, card, BiomeType.Plains) &&
            card.GetUnearthedCounter() == 3 && player.GetCurrentBiomass() == 0,
            "The third Unearthed play should cost printed cost plus 6.");
        Check(card.GetUnearthedPlayCost() == 11,
            "The next Unearthed cost should continue from the physical card's counter.");

        Check(board.SendCardToTarpits(card) && player.AddBiomass(10) &&
            !game.PlayUnearthed(player, card, BiomeType.Plains) &&
            card.GetUnearthedCounter() == 3 && player.GetCurrentBiomass() == 10 &&
            player.Tarpits.Contains(card),
            "A failed underfunded attempt should not increase the Unearthed counter.");
    }

    private static void UnearthedPersistenceSmoke()
    {
        var game = NewStartedGame(out var player, out _);
        AdvanceToMain(game);
        var card = UnearthedCard(62040);
        var board = GameBoard(game);
        Check(PutInTarpits(player, card) && player.AddBiomass(4) &&
            game.PlayUnearthed(player, card, BiomeType.Plains) &&
            board.SendCardToTarpits(card) && card.GetUnearthedCounter() == 1,
            "The first Unearthed play should preserve its counter when returned to Tarpits.");
        Check(player.AddBiomass(6) && game.PlayUnearthed(player, card, BiomeType.Plains) &&
            card.GetUnearthedCounter() == 2,
            "Returning from Tarpits should use the next Unearthed surcharge.");

        Check(board.SendCardToTarpits(card) && card.SendToExile() &&
            card.GetUnearthedCounter() == 2 && card.GetCurrentZoneName() == "exile",
            "Exiling an Unearthed card should not increase its counter.");
        Check(card.SendToHand() && player.Hand.Push(card) && card.GetUnearthedCounter() == 2,
            "Returning an Unearthed card to Hand should not increase its counter.");
    }

    private static void UnearthedNormalHandPlaySmoke()
    {
        var game = NewStartedGame(out var player, out _);
        AdvanceToMain(game);
        var card = UnearthedCard(62050);
        var board = GameBoard(game);
        Check(PutInTarpits(player, card) && player.AddBiomass(4) &&
            game.PlayUnearthed(player, card, BiomeType.Plains) &&
            card.GetUnearthedCounter() == 1 &&
            card.ModifyCurrentHealthWithoutDeathResolution(-2, false) &&
            card.AddCounter("poison", 1) && card.ApplyArmorDamage(1) &&
            board.SendCardToTarpits(card) &&
            card.GetCurrentHealth() == 5 && !card.HasCounter("poison") &&
            card.GetCurrentDefense() == 2 && card.SendToHand() && player.Hand.Push(card),
            "The Unearthed card should be returned to Hand after its first Unearthed play.");
        Check(player.AddBiomass(2) && game.PlayCard(player, card, BiomeType.Plains) &&
            card.GetUnearthedCounter() == 1 && card.GetCurrentZoneName() == CardZones.InPlay &&
            player.GetCurrentBiomass() == 0,
            "Normal play from Hand should use printed cost, not the Unearthed surcharge.");
    }

    private static void UnearthedEntryBehaviorSmoke()
    {
        var game = NewStartedGame(out var player, out _);
        AdvanceToMain(game);
        var normal = UnearthedCard(62060);
        var haste = UnearthedCard(62061, extraKeywords: new List<KeywordType> { Keywords.Haste });
        Check(PutInTarpits(player, normal) && player.AddBiomass(4) &&
            game.PlayUnearthed(player, normal, BiomeType.Wetlands) && normal.IsTapped() &&
            normal.GetCurrentBiome() == BiomeType.Wetlands,
            "Unearthed should follow normal entry behavior and tap non-Haste Dinosaurs.");
        Check(GameBoard(game).SendCardToTarpits(normal) &&
            PutInTarpits(player, haste) && player.AddBiomass(4) &&
            game.PlayUnearthed(player, haste, BiomeType.Wetlands) && !haste.IsTapped(),
            "A Haste Unearthed Dinosaur should enter untapped.");
        Check(GameBoard(game).GetCardsInPlay().Count(card => card == haste) == 1,
            "Unearthed should not add a card to CardsInPlay more than once.");
    }
}
