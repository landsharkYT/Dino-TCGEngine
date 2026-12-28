using System.Reflection;

internal static partial class SmokeTests
{
    private static void ConstructorValidationSmoke()
    {
        var secondPlayer = new PlayerState(new Deck());
        var firstNullRejected = false;
        try
        {
            _ = new GameInstance(null!, secondPlayer, new CardInstanceIDGenerator());
        }
        catch (ArgumentNullException)
        {
            firstNullRejected = true;
        }
        Check(firstNullRejected, "GameInstance should reject a null first player with ArgumentNullException.");

        var firstPlayer = new PlayerState(new Deck());
        var secondNullRejected = false;
        try
        {
            _ = new GameInstance(firstPlayer, null!, new CardInstanceIDGenerator());
        }
        catch (ArgumentNullException)
        {
            secondNullRejected = true;
        }
        Check(secondNullRejected, "GameInstance should reject a null second player with ArgumentNullException.");
    }
    private static void CombatResolverValidationSmoke()
    {
        var nullBoardRejected = false;
        try
        {
            _ = new CombatResolver(null!);
        }
        catch (ArgumentNullException)
        {
            nullBoardRejected = true;
        }
        Check(nullBoardRejected, "CombatResolver should reject a null boardState with ArgumentNullException.");

        var resolver = new CombatResolver(new BoardState());
        var state = new CombatState();
        var player = new PlayerState(new Deck());
        var nullDefenderRejected = false;
        try
        {
            _ = resolver.ResolveFirstCombatHit(null!, state);
        }
        catch (ArgumentNullException)
        {
            nullDefenderRejected = true;
        }
        Check(nullDefenderRejected, "ResolveFirstCombatHit should reject a null defender with ArgumentNullException.");

        var nullCombatStateRejected = false;
        try
        {
            _ = resolver.ResolveFirstCombatHit(player, null!);
        }
        catch (ArgumentNullException)
        {
            nullCombatStateRejected = true;
        }
        Check(nullCombatStateRejected, "ResolveFirstCombatHit should reject a null CombatState with ArgumentNullException.");
    }
    private static void FinishBlockerDeclarationLifecycleSmoke()
    {
        var firstPlayer = new PlayerState(DeckWithCards(60, 100));
        var secondPlayer = new PlayerState(DeckWithCards(60, 200));
        var game = new GameInstance(firstPlayer, secondPlayer, new CardInstanceIDGenerator());

        Check(!game.FinishBlockerDeclaration(), "FinishBlockerDeclaration should reject setup state.");
        Check(game.GetCurrentGameStatus == GameInstance.GameStatus.setup && game.GetCurrentPhase == GameInstance.GamePhases.Untap, "Setup rejection should leave the game state unchanged.");

        Check(GameTestSetup.StartAndKeepOpeningHands(game, firstPlayer, secondPlayer), "The game should still start after setup rejection.");
        var active = game.GetActivePlayer()!;
        Check(game.AdvancePhase() && game.AdvancePhase() && game.AdvancePhase() && GameTestSetup.AdvanceToCombat(game), "The game should reach Combat after setup rejection.");
        Check(game.DeclareAttackers(active, new List<CardInstance>()), "A valid combat should still begin after setup rejection.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(game.FinishBlockerDeclaration(), "The combat step should remain valid after setup rejection.");
    }
    private static void FinishBlockerDeclarationEndedGameSmoke()
    {
        var firstPlayer = new PlayerState(DeckWithCards(60, 100));
        var secondPlayer = new PlayerState(DeckWithCards(60, 200));
        var game = new GameInstance(firstPlayer, secondPlayer, new CardInstanceIDGenerator());
        Check(GameTestSetup.StartAndKeepOpeningHands(game, firstPlayer, secondPlayer), "The game should start before the ended-state check.");
        Check(firstPlayer.SetHealth(0), "The first player should be made lethal for the ended-state check.");
        Check(!game.AdvancePhase() && game.GetCurrentGameStatus == GameInstance.GameStatus.won, "A lethal player should end the game.");
        Check(!game.FinishBlockerDeclaration(), "FinishBlockerDeclaration should reject an ended game.");
    }
    private static void NullAttackerRejectionSmoke()
    {
        var game = CreateCombatGame(out var attackerPlayer, out var defenderPlayer, out var attacker, out var blocker);
        var attackersWithNull = new List<CardInstance> { null!, attacker };
        Check(!game.DeclareAttackers(attackerPlayer, attackersWithNull), "DeclareAttackers should reject a list containing a null card.");
        Check(!attacker.IsTapped(), "A null-card rejection should not tap the valid attacker.");
        Check(game.DeclareAttackers(attackerPlayer, new List<CardInstance> { attacker }), "A valid attacker should still work after null-card rejection.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(game.DeclareBlocker(defenderPlayer, attacker, blocker), "The valid attacker should be present in combat after null-card rejection.");
    }
    private static void CardZoneConstantsSmoke()
    {
        Check(CardZones.Tarpits == "tarpits", "CardZones.Tarpits should equal tarpits.");
        Check(CardZones.IsValidZone(CardZones.Tarpits), "CardZones.tarpits should remain a valid Zone.");

        var inPlayField = typeof(CardZones).GetField("InPlay", BindingFlags.Public | BindingFlags.Static);
        Check(inPlayField != null, "CardZones should expose an InPlay constant.");
        Check((string?)inPlayField?.GetRawConstantValue() == "inplay", "CardZones.InPlay should equal inplay.");
        Check(CardZones.IsValidZone("inplay"), "CardZones.InPlay should remain a valid Zone.");
    }
}
