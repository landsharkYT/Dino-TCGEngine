internal static partial class SmokeTests
{
    private static void BoardSmoke()
    {
        var board = new BoardState(); var player = new PlayerState(new Deck()); var card = Instance();
        Check(board.AddCardToBoard(player, card, BiomeType.Tundra), "A dinosaur should enter a playable biome.");
        Check(board.GetController(card) == player && board.GetCardsInBiome(BiomeType.Tundra).Count == 1, "Board should record controller and biome.");
        Check(!board.AddCardToBoard(player, card, BiomeType.Wetlands), "Duplicate cards should be rejected.");
        Check(board.MigrateCard(card, BiomeType.Wetlands) && !board.MigrateCard(card, BiomeType.Scorched_Earth), "Board migration should enforce adjacency.");
        Check(board.RemoveCardFromBoard(card) && board.GetController(card) == null, "Board removal should clear controller state.");
    }

    private static void BoardRejectionSmoke()
    {
        var board = new BoardState(); var player = new PlayerState(new Deck()); var card = Instance();
        Check(!board.AddCardToBoard(player, null!, BiomeType.Tundra), "Board should reject null cards.");
        Check(!board.AddCardToBoard(player, card, BiomeType.None), "Board should reject None biome.");
        Check(!board.MigrateCard(card, BiomeType.Wetlands) && !board.RemoveCardFromBoard(card), "Unregistered cards should not migrate or remove.");
        Check(board.GetController(card) == null && board.GetCardsInBiome(BiomeType.Scorched_Earth).Count == 0, "Unregistered and empty lookups should be safe.");
    }

    private static void BoardCombatLifecycleSmoke()
    {
        var board = new BoardState(); var player = new PlayerState(new Deck()); var card = Instance(1);
        Check(board.AddCardToBoard(player, card, BiomeType.Tundra), "A card should enter for lifecycle testing.");
        Check(board.GetCardsControlledBy(player).Count == 1, "Board should list controlled cards.");
        Check(card.IsTapped() && card.migrate(BiomeType.Wetlands), "Entry tap and migration should work.");
        Check(board.ResolveUntap(player) && !card.IsTapped() && card.migrate(BiomeType.Plains), "Untap should reset tap and migration state.");
        var bleeding = Instance(2);
        Check(board.AddCardToBoard(player, bleeding, BiomeType.Plains) && bleeding.addCounter("bleed", 1), "A Bleeding card should enter the board.");
        Check(board.ResolveUpkeep(player) && bleeding.GetCurrentHealth() == 4, "Upkeep should resolve Bleed damage.");
        Check(board.SendCardToTarpits(bleeding) && player.tarpits.size() == 1 && board.GetController(bleeding) == null, "Tarpit transfer should update board and player.");
        Check(board.CollectCardsSentToTarpits(), "Tarpit collection should be idempotent after transfer.");
    }

    private static void BleedUpkeepIgnoresDefenseSmoke()
    {
        var board = new BoardState(); var player = new PlayerState(new Deck()); var bleeding = Instance(3);
        Check(board.AddCardToBoard(player, bleeding, BiomeType.Plains) && bleeding.addCounter("bleed", 1), "A Bleeding dinosaur should enter play.");
        Check(bleeding.GetCurrentDefense() == 2 && board.ResolveUpkeep(player), "Bleed upkeep should resolve for the controller.");
        Check(bleeding.GetCurrentHealth() == 4 && bleeding.GetCurrentDefense() == 2, "Bleed should remove 1 HP without reducing DEF.");
    }

    private static void FeederBoardResolutionSmoke()
    {
        var board = new BoardState();
        var feeder = Instance(10, keywords: new List<KeywordType> { Keywords.Feeder });
        var secondFeeder = Instance(11, keywords: new List<KeywordType> { Keywords.Feeder });
        var tappedFeeder = Instance(12, keywords: new List<KeywordType> { Keywords.Feeder });
        var ordinary = Instance(13);
        var controller = new PlayerState(new Deck());
        var opponent = new PlayerState(new Deck());

        Check(board.AddCardToBoard(controller, feeder, BiomeType.Tundra) &&
            board.AddCardToBoard(controller, secondFeeder, BiomeType.Tundra) &&
            board.AddCardToBoard(controller, tappedFeeder, BiomeType.Tundra) &&
            board.AddCardToBoard(controller, ordinary, BiomeType.Tundra) &&
            board.AddCardToBoard(opponent, Instance(14, keywords: new List<KeywordType> { Keywords.Feeder }), BiomeType.Tundra),
            "Feeder resolution should have a mixed controlled board.");
        Check(feeder.untapCard() && secondFeeder.untapCard() && ordinary.untapCard(),
            "The eligible cards should be untapped before resolution.");

        Check(board.ResolveFeeder(controller) && controller.GetCurrentBiomass() == 2,
            "Each untapped controlled Feeder should grant exactly one Biomass.");
        Check(tappedFeeder.IsTapped() && controller.GetCurrentBiomass() == 2,
            "A tapped Feeder should be skipped without being changed.");
        Check(!feeder.IsTapped() && !secondFeeder.IsTapped() && ordinary.IsTapped() == false,
            "Feeder resolution should not tap eligible Feeders or ordinary cards.");
        Check(opponent.GetCurrentBiomass() == 0,
            "An opponent's Feeder should not grant Biomass to this player.");

    }
}
