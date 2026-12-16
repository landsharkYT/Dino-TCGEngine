internal static partial class SmokeTests
{
    private static void GameInstanceSmoke()
    {
        var tooShort = new GameInstance(new PlayerState(DeckWithCards(59, 1)), new PlayerState(DeckWithCards(59, 1000)));
        Check(!tooShort.StartGame(), "Games should reject decks that are not exactly 60 cards.");
        var p1 = new PlayerState(DeckWithCards(60, 100)); var p2 = new PlayerState(DeckWithCards(60, 200)); var game = new GameInstance(p1, p2);
        Check(game.GetCurrentGameStatus == GameInstance.GameStatus.setup && game.StartGame(), "A valid game should start from setup.");
        Check(game.GetCurrentGameStatus == GameInstance.GameStatus.active && game.GetCurrentPhase == GameInstance.GamePhases.Untap, "Started state should be active at Untap.");
        Check(game.GetTurnCount == 1 && game.GetPlayerState != null && game.GetWinningPlayer() == null, "Started game state should be initialized.");
        Check(p1.hand.size() == 7 && p2.hand.size() == 7 && p1.deck.size() == 53 && p2.deck.size() == 53, "Starting draw should be seven cards each.");
        Check(game.GetResultFor(p1) == GameInstance.GameStatus.active && !game.StartGame(), "Active result and duplicate start should be handled.");
        var outsiderRejected = false; try { _ = game.GetResultFor(new PlayerState(new Deck())); } catch (ArgumentException) { outsiderRejected = true; }
        Check(outsiderRejected, "Result queries should reject outsiders.");
    }

    private static void GameCardActionSmoke()
    {
        var p1 = new PlayerState(DeckWithCards(60, 100)); var p2 = new PlayerState(DeckWithCards(60, 200)); var game = new GameInstance(p1, p2);
        Check(game.StartGame(), "A game should start before actions.");
        var active = game.GetPlayerState!; var card = active.hand.Peek();
        Check(!game.PlayCard(active, card, BiomeType.Tundra), "Cards should not play before Main.");
        Check(game.AdvancePhase() && game.AdvancePhase() && game.AdvancePhase() && game.GetCurrentPhase == GameInstance.GamePhases.Main, "Phases should reach Main.");
        Check(active.addBiomass(3) && game.PlayCard(active, card, BiomeType.Tundra) && game.ControlsCard(active, card), "The active player should play a card.");
        Check(active.addBiomass(1) && game.MigrateCard(active, card, BiomeType.Wetlands), "The active player should migrate a card.");
        Check(game.AdvancePhase() && game.DeclareAttackers(active, new List<CardInstance>()) && game.FinishBlockerDeclaration() && game.ResolveCombat(), "Combat should resolve before advancing.");
        Check(game.AdvancePhase() && game.AdvancePhase() && game.AdvancePhase() && game.GetTurnCount == 2, "A resolved turn should end normally.");
    }
}
