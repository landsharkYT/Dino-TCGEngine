internal static class GameTestSetup
{
    public static bool StartAndKeepOpeningHands(
        GameInstance game,
        PlayerState first,
        PlayerState second)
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
}
