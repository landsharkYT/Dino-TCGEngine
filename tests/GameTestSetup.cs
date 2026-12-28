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
    public static void CloseEmptyResponseWindow(GameInstance game)
    {
        Assert.False(game.HasPendingEffects());
        Assert.True(game.PassPriority(Assert.IsType<PlayerState>(game.GetPriorityPlayer())));
        Assert.True(game.IsResponseWindowOpen());
        Assert.True(game.PassPriority(Assert.IsType<PlayerState>(game.GetPriorityPlayer())));
        Assert.False(game.IsResponseWindowOpen());
    }
}
