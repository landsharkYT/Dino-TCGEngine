using Xunit;

internal static class BeachedTestFixtures
{
    private static int _nextInstanceId = 1_700_000;

    public static long NextInstanceId()
    {
        return Interlocked.Increment(ref _nextInstanceId);
    }

    public static CardInstance Dinosaur(
        long instanceId,
        int health = 5,
        int attack = 3,
        int defense = 2,
        IEnumerable<string>? traits = null,
        IEnumerable<KeywordType>? keywords = null)
    {
        DinoCardData data = new DinoCardData(
            "Beached test dinosaur",
            TestCardIDs.FromInt((int)instanceId),
            0,
            health,
            attack,
            defense,
            2,
            7,
            "beached-test-species",
            (int)TribeType.Tyrannosaurs,
            traits?.ToList() ?? new List<string>(),
            keywords?.ToList() ?? new List<KeywordType>());

        return new CardInstance(data, instanceId);
    }

    public static CardInstance PutDinosaurInPlay(
        BoardState board,
        PlayerState controller,
        BiomeType biome,
        bool aquatic = false,
        int health = 5,
        int attack = 3,
        int defense = 2,
        IEnumerable<KeywordType>? keywords = null)
    {
        CardInstance dinosaur = Dinosaur(
            NextInstanceId(),
            health,
            attack,
            defense,
            keywords: keywords);
        Assert.True(board.AddCardToBoard(controller, dinosaur, biome));
        if (aquatic)
        {
            Assert.True(dinosaur.AddTrait(Traits.Aquatic));
        }
        return dinosaur;
    }

    public static GameInstance StartedGame(
        out PlayerState active,
        out PlayerState opponent)
    {
        PlayerState first = new PlayerState(new Deck());
        PlayerState second = new PlayerState(new Deck());

        for (int index = 0; index < 60; index++)
        {
            Assert.True(first.Deck.Push(Dinosaur(NextInstanceId())));
            Assert.True(second.Deck.Push(Dinosaur(NextInstanceId())));
        }

        GameInstance game = new GameInstance(
            first,
            second,
            new CardInstanceIDGenerator());
        Assert.True(game.StartGame());
        Assert.True(game.KeepOpeningHand(first));
        Assert.True(game.KeepOpeningHand(second));

        active = game.GetActivePlayer()!;
        opponent = active == first ? second : first;
        return game;
    }

    public static GameInstance MainGame(
        out PlayerState active,
        out PlayerState opponent)
    {
        GameInstance game = StartedGame(out active, out opponent);
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Main, game.GetCurrentPhase);
        return game;
    }

    public static GameInstance CombatGame(
        out PlayerState active,
        out PlayerState opponent)
    {
        GameInstance game = MainGame(out active, out opponent);
        Assert.True(game.AdvancePhase());
        Assert.Equal(GameInstance.GamePhases.Combat, game.GetCurrentPhase);
        return game;
    }

    public static void ResolveTopEffect(GameInstance game)
    {
        PlayerState firstPass = Assert.IsType<PlayerState>(game.GetPriorityPlayer());
        PlayerState secondPass = firstPass == game.GetActivePlayer()
            ? game.GetNonActivePlayer()!
            : game.GetActivePlayer()!;

        Assert.True(game.PassPriority(firstPass));
        Assert.True(game.PassPriority(secondPass));
    }
}
