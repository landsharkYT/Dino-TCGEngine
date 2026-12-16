public class MainProgram
{
    public static void Main(string[] args)
    {
        CardInstanceIDGenerator idGenerator =
            new CardInstanceIDGenerator();

        Deck playerOneDeck = CreateTestDeck(idGenerator);
        Deck playerTwoDeck = CreateTestDeck(idGenerator);

        PlayerState playerOne =
            new PlayerState(playerOneDeck);

        PlayerState playerTwo =
            new PlayerState(playerTwoDeck);

        GameInstance game =
            new GameInstance(playerOne, playerTwo);

        if (!game.StartGame())
        {
            Console.WriteLine("Game failed to start.");
            return;
        }

        Console.WriteLine("Game started.");
        Console.WriteLine(
            $"Player 1 hand: {playerOne.hand.size()} cards"
        );
        Console.WriteLine(
            $"Player 2 hand: {playerTwo.hand.size()} cards"
        );
        Console.WriteLine($"Turn: {game.GetTurnCount}");
        Console.WriteLine($"Phase: {game.GetCurrentPhase}");
    }

    private static Deck CreateTestDeck(
        CardInstanceIDGenerator idGenerator)
    {
        Deck deck = new Deck();

        DinoCardData data = new DinoCardData(
            "Testosaurus",
            1,
            2,
            5,
            3,
            2,
            2,
            7,
            12,
            new List<string>(),
            new List<KeywordType>()
        );

        for (int i = 0; i < 60; i++)
        {
            CardInstance card = new CardInstance(
                data,
                idGenerator.GetNextID()
            );

            deck.push(card);
        }

        return deck;
    }
}