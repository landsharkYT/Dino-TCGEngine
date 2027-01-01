using Xunit;

internal static class GameTestSetup
{
    public static bool StartAndKeepOpeningHands(GameInstance game, PlayerState first, PlayerState second)
    {
        if (!game.StartGame())
        {
            return false;
        }

        if (!game.KeepOpeningHand(first))
        {
            return false;
        }

        return game.KeepOpeningHand(second);
    }
    public static bool AdvanceToCombat(GameInstance game)
    {
        PlayerState? active = game.GetActivePlayer();
        PlayerState? opponent = game.GetNonActivePlayer();
        return game.GetCurrentPhase == GameInstance.GamePhases.Main && active != null && opponent != null && game.AdvancePhase() && game.PassPriority(opponent) && game.PassPriority(active) && game.GetCurrentPhase == GameInstance.GamePhases.Combat;
    }
    public static void AdvanceEmptyTurns(GameInstance game, int targetTurn)
    {
        while (game.GetTurnCount < targetTurn)
        {
            while (game.GetCurrentPhase != GameInstance.GamePhases.Main)
            {
                Assert.True(game.AdvancePhase());
            }
            Assert.True(AdvanceToCombat(game));
            Assert.True(game.DeclareAttackers(game.GetActivePlayer()!, new List<CardInstance>()));
            CloseEmptyResponseWindow(game);
            Assert.True(game.CommitProposedBlocks(game.GetNonActivePlayer()!));
            CloseEmptyResponseWindow(game);
            Assert.True(game.ResolveCombat());
            while (game.GetCurrentPhase != GameInstance.GamePhases.Untap)
            {
                if (game.GetCurrentPhase == GameInstance.GamePhases.Cleanup)
                {
                    DiscardDownToNine(game);
                }
                Assert.True(game.AdvancePhase());
            }
        }
    }
    public static void DiscardDownToNine(GameInstance game)
    {
        PlayerState active = Assert.IsType<PlayerState>(game.GetActivePlayer());
        while (active.Hand.Size() > 9)
        {
            Assert.True(game.DiscardCard(active, active.Hand.Peek()));
        }
    }
    public static void CloseEmptyResponseWindow(GameInstance game)
    {
        Assert.False(game.HasPendingEffects());
        Assert.True(game.PassPriority(Assert.IsType<PlayerState>(game.GetPriorityPlayer())));
        Assert.True(game.IsResponseWindowOpen());
        Assert.True(game.PassPriority(Assert.IsType<PlayerState>(game.GetPriorityPlayer())));
        Assert.False(game.IsResponseWindowOpen());
    }
}
