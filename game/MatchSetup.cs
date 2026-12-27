public sealed record PreparedMatch(GameInstance Game, PlayerState PlayerOne, PlayerState PlayerTwo);

public sealed record MatchSetupResult(PreparedMatch? Match, int FailedPlayer, IReadOnlyList<string> Errors);

public static class MatchSetup
{
    public static MatchSetupResult Create(CardCatalog catalog, DeckList playerOneList, DeckList playerTwoList)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(playerOneList);
        ArgumentNullException.ThrowIfNull(playerTwoList);
        CardInstanceIDGenerator idGenerator = new CardInstanceIDGenerator();
        DeckBuildResult firstBuild = DeckBuilder.Build(playerOneList, catalog, idGenerator);
        if (!firstBuild.IsSuccess || firstBuild.Deck == null)
        {
            return new MatchSetupResult(null, 1, firstBuild.Errors);
        }
        DeckBuildResult secondBuild = DeckBuilder.Build(playerTwoList, catalog, idGenerator);
        if (!secondBuild.IsSuccess || secondBuild.Deck == null)
        {
            return new MatchSetupResult(null, 2, secondBuild.Errors);
        }
        PlayerState first = new PlayerState(firstBuild.Deck);
        PlayerState second = new PlayerState(secondBuild.Deck);
        GameInstance game = new GameInstance(first, second, idGenerator);
        if (!game.StartGame())
        {
            return new MatchSetupResult(null, 0, new[] { "Game failed to start." });
        }
        return new MatchSetupResult(new PreparedMatch(game, first, second), 0, Array.Empty<string>());
    }
}
