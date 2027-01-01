internal static partial class SmokeTests
{
    private static DinoCardData Dino(string name = "Testosaurus", int health = 5, int attack = 3, int defense = 2, int size = 2, List<string>? traits = null, List<KeywordType>? keywords = null)
    {
        return new DinoCardData(name, TestCardIDs.FromInt(1), 2, health, attack, defense, size, 7, "species-12", (int)TribeType.Tyrannosaurs, traits ?? new List<string>(), keywords ?? new List<KeywordType>());
    }
    private static CardInstance Instance(long id = 1, List<string>? traits = null, List<KeywordType>? keywords = null)
    {
        return new CardInstance(Dino(traits: traits, keywords: keywords), id);
    }
    private static Deck DeckWithCards(int count, long firstID)
    {
        var Deck = new Deck();
        for (var index = 0; index < count; index++) Deck.Push(Instance(firstID + index));
        return Deck;
    }
    private static GameInstance NewStartedGame(out PlayerState activePlayer, out PlayerState otherPlayer)
    {
        var p1 = new PlayerState(DeckWithCards(60, 100)); var p2 = new PlayerState(DeckWithCards(60, 200)); var game = new GameInstance(p1, p2, new CardInstanceIDGenerator());
        Check(game.StartGame(), "Combat setup should start a valid game.");
        Check(game.KeepOpeningHand(p1), "Player 1 should keep the opening hand.");
        Check(game.KeepOpeningHand(p2), "Player 2 should keep the opening hand.");
        activePlayer = game.GetActivePlayer()!; otherPlayer = activePlayer == p1 ? p2 : p1; return game;
    }
    private static GameInstance CreateCombatGame(out PlayerState attackerPlayer, out PlayerState defenderPlayer, out CardInstance attacker, out CardInstance blocker)
    {
        var game = NewStartedGame(out attackerPlayer, out defenderPlayer);
        AdvanceToMain(game); attacker = attackerPlayer.Hand.Peek(); blocker = defenderPlayer.Hand.Peek();
        Check(attackerPlayer.AddBiomass(10) && game.PlayCard(attackerPlayer, attacker, BiomeType.Tundra), "Combat setup should play attacker.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        AdvanceToCombat(game); EndEmptyCombatTurn(game); AdvanceToMain(game);
        Check(defenderPlayer.AddBiomass(10) && game.PlayCard(defenderPlayer, blocker, BiomeType.Tundra), "Combat setup should play blocker.");
        GameTestSetup.CloseEmptyResponseWindow(game);
        Check(!blocker.IsTapped(), "Combat setup should untap the blocker before the focused combat.");
        AdvanceToCombat(game); EndEmptyCombatTurn(game); AdvanceToMain(game); AdvanceToCombat(game); return game;
    }
    private static CombatState CreateDirectCombatState(out BoardState board, out CombatResolver resolver, out PlayerState attackerPlayer, out PlayerState defenderPlayer, out CardInstance attacker, out CardInstance firstBlocker, out CardInstance secondBlocker)
    {
        board = new BoardState();
        resolver = new CombatResolver(board);
        attackerPlayer = new PlayerState(new Deck());
        defenderPlayer = new PlayerState(new Deck());
        attacker = Instance(1001);
        firstBlocker = Instance(1002);
        secondBlocker = Instance(1003);
        Check(board.AddCardToBoard(attackerPlayer, attacker, BiomeType.Tundra, 1), "The direct combat attacker should enter play.");
        Check(board.AddCardToBoard(defenderPlayer, firstBlocker, BiomeType.Tundra, 1), "The first direct combat blocker should enter play.");
        Check(board.AddCardToBoard(defenderPlayer, secondBlocker, BiomeType.Tundra, 1), "The second direct combat blocker should enter play.");
        var combatState = new CombatState();
        combatState.BeginCombat();
        combatState.Attackers.Add(attacker);
        combatState.Blockers[attacker] = new List<CardInstance> { firstBlocker, secondBlocker };
        combatState.BeginDamageStep();
        return combatState;
    }
    private static void AdvanceToMain(GameInstance game)
    {
        Check(game.AdvancePhase() && game.AdvancePhase() && game.AdvancePhase(), "Setup should advance to Main.");
        Check(game.GetCurrentPhase == GameInstance.GamePhases.Main, "Setup should reach Main.");
    }
    private static void AdvanceToCombat(GameInstance game)
    {
        if (game.GetCurrentPhase == GameInstance.GamePhases.Main) Check(GameTestSetup.AdvanceToCombat(game), "Setup should advance to Combat.");
        Check(game.GetCurrentPhase == GameInstance.GamePhases.Combat, "Setup should reach Combat.");
    }
    private static bool DeclareAttackersAndPassPriority(GameInstance game, PlayerState player, List<CardInstance> attackers)
    {
        if (!game.DeclareAttackers(player, attackers))
        {
            return false;
        }
        GameTestSetup.CloseEmptyResponseWindow(game);
        return true;
    }
    private static bool FinishBlockersAndPassPriority(GameInstance game)
    {
        if (!game.FinishBlockerDeclaration())
        {
            return false;
        }
        GameTestSetup.CloseEmptyResponseWindow(game);
        return true;
    }
    private static void EndEmptyCombatTurn(GameInstance game)
    {
        Check(game.GetCurrentPhase == GameInstance.GamePhases.Combat, "Empty combat should begin in Combat.");
        var active = game.GetActivePlayer()!;
        Check(DeclareAttackersAndPassPriority(game, active, new List<CardInstance>()) && FinishBlockersAndPassPriority(game) && game.ResolveCombat(), "Empty combat should resolve.");
        Check(game.AdvancePhase() && game.AdvancePhase(), "Empty combat should reach Cleanup.");
        GameTestSetup.DiscardDownToNine(game);
        Check(game.AdvancePhase(), "Empty combat should end the turn.");
    }
}
