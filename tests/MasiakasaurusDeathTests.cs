using Xunit;

public sealed class MasiakasaurusDeathTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void DeathMillsUpToTwoTopCardsWithoutCausingAnEmptyDeckLoss(int deckSize)
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out PlayerState opponent);
        CardInstance masiakasaurus = AddMasiakasaurus(game, active);
        while (active.Deck.Size() > deckSize)
        {
            active.Deck.Pop();
        }
        int cardsToMill = Math.Min(2, deckSize);
        CardInstance[] expectedMilledCards = active.Deck.GetCards().TakeLast(cardsToMill).Reverse().ToArray();
        int handSize = active.Hand.Size();
        int opposingDeckSize = opponent.Deck.Size();

        Assert.True(masiakasaurus.ModifyCurrentHealthWithoutDeathResolution(-masiakasaurus.GetCurrentHealth(), false));
        Assert.True(game.Board.ResolveLethalCard(masiakasaurus));

        Assert.Equal(expectedMilledCards.Append(masiakasaurus), active.Tarpits.GetCards());
        Assert.All(expectedMilledCards, card => Assert.True(card.IsInTarpits()));
        Assert.Equal(deckSize - cardsToMill, active.Deck.Size());
        Assert.Equal(handSize, active.Hand.Size());
        Assert.Equal(opposingDeckSize, opponent.Deck.Size());
        Assert.False(game.CheckWinCondition());
        Assert.Equal(GameInstance.GameStatus.active, game.GetCurrentGameStatus);
    }
    [Fact]
    public void RegenerationPreventsMillingUntilMasiakasaurusActuallyDies()
    {
        GameInstance game = BeachedTestFixtures.MainGame(out PlayerState active, out _);
        CardInstance masiakasaurus = AddMasiakasaurus(game, active);
        Assert.True(masiakasaurus.AddKeyword(Keywords.Regeneration.Name, 1));
        Assert.True(active.AddBiomass(2));
        int deckSize = active.Deck.Size();

        Assert.True(masiakasaurus.ModifyCurrentHealthWithoutDeathResolution(-masiakasaurus.GetCurrentHealth(), false));
        Assert.True(game.Board.ResolveLethalCard(masiakasaurus));

        Assert.True(game.Board.IsCardInPlay(masiakasaurus));
        Assert.Equal(deckSize, active.Deck.Size());
        Assert.Empty(active.Tarpits.GetCards());

        Assert.True(masiakasaurus.ModifyCurrentHealthWithoutDeathResolution(-masiakasaurus.GetCurrentHealth(), false));
        Assert.True(game.Board.ResolveLethalCard(masiakasaurus));
        Assert.False(game.Board.ResolveLethalCard(masiakasaurus));

        Assert.Equal(deckSize - 2, active.Deck.Size());
        Assert.True(active.Tarpits.Contains(masiakasaurus));
    }
    private static CardInstance AddMasiakasaurus(GameInstance game, PlayerState controller)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        DinoCardData data = new DinoCardData("Masiakasaurus", TestCardIDs.FromInt((int)id), 0, 5, 3, 2, 2, 0, "masiakasaurus", (int)TribeType.Tyrannosaurs, new List<string>(), new List<KeywordType>())
        {
            AbilityKeys = new[] { "masiakasaurus-effect" }
        };
        CardInstance masiakasaurus = new CardInstance(data, id);
        Assert.True(game.Board.AddCardToBoard(controller, masiakasaurus, BiomeType.Plains, game.GetTurnCount));
        return masiakasaurus;
    }
}
