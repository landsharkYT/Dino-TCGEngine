internal static partial class SmokeTests
{
    private static void GameInstanceSmoke()
    {
        var tooShort = new GameInstance(new PlayerState(DeckWithCards(59, 1)), new PlayerState(DeckWithCards(59, 1000)), new CardInstanceIDGenerator());
        Check(!tooShort.StartGame(), "Games should reject decks that are not exactly 60 cards.");
        var p1 = new PlayerState(DeckWithCards(60, 100)); var p2 = new PlayerState(DeckWithCards(60, 200)); var game = new GameInstance(p1, p2, new CardInstanceIDGenerator());
        Check(game.GetCurrentGameStatus == GameInstance.GameStatus.setup && game.StartGame(), "A valid game should start from setup.");
        Check(game.GetCurrentGameStatus == GameInstance.GameStatus.mulligan, "The opening-hand decisions should precede the active game.");
        Check(game.KeepOpeningHand(p1) && game.KeepOpeningHand(p2), "Both players should keep their opening hands.");
        Check(game.GetCurrentGameStatus == GameInstance.GameStatus.active && game.GetCurrentPhase == GameInstance.GamePhases.Untap, "Started state should be active at Untap.");
        Check(game.GetTurnCount == 1 && game.GetPlayerState != null && game.GetWinningPlayer() == null, "Started game state should be initialized.");
        Check(p1.Hand.Size() == 7 && p2.Hand.Size() == 7 && p1.Deck.Size() == 53 && p2.Deck.Size() == 53, "Starting draw should be seven cards each.");
        Check(game.GetResultFor(p1) == GameInstance.GameStatus.active && !game.StartGame(), "Active result and duplicate start should be handled.");
        var outsiderRejected = false; try { _ = game.GetResultFor(new PlayerState(new Deck())); } catch (ArgumentException) { outsiderRejected = true; }
        Check(outsiderRejected, "Result queries should reject outsiders.");
    }
    private static void GameCardActionSmoke()
    {
        var p1 = new PlayerState(DeckWithCards(60, 100)); var p2 = new PlayerState(DeckWithCards(60, 200)); var game = new GameInstance(p1, p2, new CardInstanceIDGenerator());
        Check(GameTestSetup.StartAndKeepOpeningHands(game, p1, p2), "A game should start before actions.");
        var active = game.GetPlayerState!; var card = active.Hand.Peek();
        Check(!game.PlayCard(active, card, BiomeType.Tundra), "Cards should not play before Main.");
        Check(game.AdvancePhase() && game.AdvancePhase() && game.AdvancePhase() && game.GetCurrentPhase == GameInstance.GamePhases.Main, "Phases should reach Main.");
        Check(active.AddBiomass(3) && game.PlayCard(active, card, BiomeType.Tundra) && game.ControlsCard(active, card), "The active player should play a card.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(active.AddBiomass(1) && game.MigrateCard(active, card, BiomeType.Wetlands), "The active player should migrate a card.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(GameTestSetup.AdvanceToCombat(game) && DeclareAttackersAndPassPriority(game, active, new List<CardInstance>()) && FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "Combat should resolve before advancing.");
        Check(game.AdvancePhase() && game.AdvancePhase() && game.AdvancePhase() && game.GetTurnCount == 2, "A resolved turn should end normally.");
    }
    private static void AquaticPlayCardRefundSmoke()
    {
        var game = NewStartedGame(out var player, out _);
        AdvanceToMain(game);
        var aquatic = Instance(940, traits: new List<string> { Traits.Aquatic });
        aquatic.SendToHand();
        player.Hand.Push(aquatic);
        Check(player.AddBiomass(10), "The player should have enough biomass for the rejected play.");
        Check(!game.PlayCard(player, aquatic, BiomeType.Tundra), "GameInstance should reject Aquatic play outside Wetlands.");
        Check(player.Hand.Size() == 8 && player.Hand.Peek() == aquatic && player.GetCurrentBiomass() == 10 && aquatic.GetCurrentZoneName() == "hand", "Rejected Aquatic play should return the card to hand and refund biomass.");
    }
    private static void FeederTimingAndLifecycleSmoke()
    {
        var game = NewStartedGame(out var active, out var opponent);
        var feeder = Instance(300, keywords: new List<KeywordType> { Keywords.Feeder });
        var hasteFeeder = Instance(301, keywords: new List<KeywordType> { Keywords.Feeder, Keywords.Haste });
        feeder.SendToHand();
        hasteFeeder.SendToHand();
        active.Hand.Push(feeder);
        active.Hand.Push(hasteFeeder);

        AdvanceToMain(game);
        Check(active.GetCurrentBiomass() == 0, "A Feeder played after the beginning of Main should not trigger retroactively.");
        Check(active.AddBiomass(10) && game.PlayCard(active, feeder, BiomeType.Tundra), "A normal Feeder should be playable during Main.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(active.AddBiomass(10) && game.PlayCard(active, hasteFeeder, BiomeType.Tundra) && !hasteFeeder.IsTapped(), "A Haste Feeder should enter untapped during Main.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(active.GetCurrentBiomass() == 16, "Playing Feeders should not create biomass immediately beyond the payment pool.");

        Check(GameTestSetup.AdvanceToCombat(game) && DeclareAttackersAndPassPriority(game, active, new List<CardInstance>()) && FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "The Feeder controller's combat should resolve before the turn ends.");
        Check(game.AdvancePhase() && game.AdvancePhase() && game.AdvancePhase(), "The Feeder controller's turn should end at the opponent's Untap.");
        Check(game.GetActivePlayer() == opponent && game.GetCurrentPhase == GameInstance.GamePhases.Untap, "The opponent should receive the intervening turn.");

        AdvanceToMain(game);
        AdvanceToCombat(game);
        EndEmptyCombatTurn(game);
        Check(game.GetActivePlayer() == active && game.GetCurrentPhase == GameInstance.GamePhases.Untap, "The Feeder controller should receive the next turn.");
        Check(game.AdvancePhase() && game.AdvancePhase() && game.AdvancePhase(), "The Feeder controller should reach the next Main Phase.");
        Check(active.GetCurrentBiomass() == 2, "Both Feeders should grant one biomass at the beginning of the next Main Phase.");
        Check(!feeder.IsTapped() && !hasteFeeder.IsTapped(), "Successful Feeder resolution should not tap either dinosaur.");

        Check(GameTestSetup.AdvanceToCombat(game) && game.GetCurrentPhase == GameInstance.GamePhases.Combat, "The Feeder controller should be able to leave Main normally.");
        Check(active.GetCurrentBiomass() == 2, "Leaving Main should not grant a second Feeder trigger in the same turn.");
        Check(DeclareAttackersAndPassPriority(game, active, new List<CardInstance>()) && FinishBlockersAndPassPriority(game) && game.ResolveCombat() && game.AdvancePhase() && game.AdvancePhase() && game.AdvancePhase(), "The Feeder controller's second turn should complete through Cleanup.");
        Check(active.GetCurrentBiomass() == 0, "Unspent Feeder biomass should disappear during Cleanup.");
    }
}
