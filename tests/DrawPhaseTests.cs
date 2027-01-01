using Xunit;

public sealed class DrawPhaseTests
{
    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(3, 2)]
    public void DrawPhaseDrawsTheRequiredNumberOfCards(int turn, int expectedDraws)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Draw, startingTurn: turn);
        int handBefore = fixture.Active.Hand.Size();
        int deckBefore = fixture.Active.Deck.Size();
        int opponentHandBefore = fixture.Opponent.Hand.Size();

        Assert.True(fixture.Game.AdvancePhase());

        Assert.Equal(GameInstance.GamePhases.Main, fixture.Game.GetCurrentPhase);
        Assert.Equal(handBefore + expectedDraws, fixture.Active.Hand.Size());
        Assert.Equal(deckBefore - expectedDraws, fixture.Active.Deck.Size());
        Assert.Equal(opponentHandBefore, fixture.Opponent.Hand.Size());
    }
    [Fact]
    public void TwoCardDrawWithOneCardLeftDrawsItBeforeLosing()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Draw, startingTurn: 2);
        while (fixture.Active.Deck.Size() > 1)
        {
            fixture.Active.Deck.Pop();
        }
        CardInstance lastCard = fixture.Active.Deck.Peek();
        int handBefore = fixture.Active.Hand.Size();

        Assert.False(fixture.Game.AdvancePhase());

        Assert.Equal(0, fixture.Active.Deck.Size());
        Assert.Equal(handBefore + 1, fixture.Active.Hand.Size());
        Assert.True(fixture.Active.Hand.Contains(lastCard));
        Assert.Equal(GameInstance.GameStatus.lost, fixture.Game.GetResultFor(fixture.Active));
        Assert.Same(fixture.Opponent, fixture.Game.GetWinningPlayer());
    }
}
