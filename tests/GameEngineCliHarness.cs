using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using Xunit;

internal static class GameEngineCliHarness
{
    private static readonly MethodInfo MatchLoop = typeof(GameEngine).GetMethod(
        "RunMatchLoop", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("GameEngine match loop was not found.");

    private static readonly MethodInfo OpeningMulligans = typeof(GameEngine).GetMethod(
        "ResolveOpeningMulligans", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("GameEngine mulligan handler was not found.");

    public static CliGame CreateGame(GameInstance.GamePhases phase = GameInstance.GamePhases.Main)
    {
        PlayerState first = new PlayerState(CreateDeck());
        PlayerState second = new PlayerState(CreateDeck());
        GameInstance game = new GameInstance(first, second, new CardInstanceIDGenerator());
        Assert.True(GameTestSetup.StartAndKeepOpeningHands(game, first, second));
        while (game.GetCurrentPhase != phase)
        {
            Assert.True(game.AdvancePhase());
        }
        return new CliGame(game, first, second, game.GetActivePlayer()!,
            game.GetActivePlayer() == first ? second : first);
    }

    public static CliGame CreateMulliganGame()
    {
        PlayerState first = new PlayerState(CreateDeck());
        PlayerState second = new PlayerState(CreateDeck());
        GameInstance game = new GameInstance(first, second, new CardInstanceIDGenerator());
        Assert.True(game.StartGame());
        Assert.Equal(GameInstance.GameStatus.mulligan, game.GetCurrentGameStatus);
        return new CliGame(game, first, second, game.GetActivePlayer()!,
            game.GetActivePlayer() == first ? second : first);
    }

    public static string RunMatch(CliGame fixture, params string[] commands)
    {
        return Capture(new StringReader(string.Join('\n', commands)), () =>
            RunMatchWithInput(fixture));
    }

    public static void RunMatchWithInput(CliGame fixture)
    {
        Invoke(MatchLoop, new GameEngine(), fixture.Game, fixture.First, fixture.Second);
    }

    public static (string Output, bool Completed) RunMulligans(
        CliGame fixture, TextReader input)
    {
        bool completed = false;
        string output = Capture(input, () => completed = (bool)Invoke(
            OpeningMulligans, new GameEngine(), fixture.Game,
            fixture.First, fixture.Second)!);
        return (output, completed);
    }

    public static string Capture(TextReader input, Action action)
    {
        TextReader previousInput = Console.In;
        TextWriter previousOutput = Console.Out;
        using StringWriter output = new StringWriter();
        try
        {
            Console.SetIn(input);
            Console.SetOut(output);
            action();
            return output.ToString();
        }
        finally
        {
            Console.SetIn(previousInput);
            Console.SetOut(previousOutput);
        }
    }

    public static string WriteSampleCatalog()
    {
        string path = Path.Combine(Path.GetTempPath(), $"dino-cli-{Guid.NewGuid():N}.json");
        object[] cards = Enumerable.Range(1, 15).Select(number => (object)new
        {
            id = TestCardIDs.FromInt(900000 + number),
            slug = $"cli-dinosaur-{number}",
            name = $"CLI Dinosaur {number}",
            biomassCost = 0,
            cardType = "dinosaur",
            status = "active",
            boosterPackNumbers = Array.Empty<int>(),
            dinosaur = new { hp = 5, atk = 3, def = 2, size = 2, species = $"CLI Species {number}" },
            features = Array.Empty<object>()
        }).ToArray();
        string json = JsonSerializer.Serialize(new
        {
            schemaVersion = 3,
            exportedAt = "2026-01-01T00:00:00Z",
            features = Array.Empty<object>(),
            speciesFamilies = new[] { new { name = "Tyrannosaurs" } },
            species = Enumerable.Range(1, 15).Select(number => new
            {
                name = $"CLI Species {number}",
                speciesFamily = "Tyrannosaurs"
            }).ToArray(),
            cards
        });
        File.WriteAllText(path, json);
        return path;
    }

    public static CardInstance Dinosaur(
        IEnumerable<string>? traits = null,
        IEnumerable<KeywordType>? keywords = null)
    {
        return BeachedTestFixtures.Dinosaur(
            BeachedTestFixtures.NextInstanceId(),
            traits: traits,
            keywords: keywords);
    }

    public static CardInstance Effect(CardType type, int cost = 0)
    {
        long id = BeachedTestFixtures.NextInstanceId();
        return new CardInstance(new EffectCardData(
            $"CLI {type}", TestCardIDs.FromInt((int)id),
            cost, -1, type), id);
    }

    public static CardInstance InHand(PlayerState player, CardInstance card)
    {
        Assert.True(card.SendToHand());
        Assert.True(player.Hand.Push(card));
        return card;
    }

    public static CardInstance InPlay(
        CliGame fixture, PlayerState controller, BiomeType biome,
        IEnumerable<string>? traits = null,
        IEnumerable<KeywordType>? keywords = null,
        bool ready = true)
    {
        CardInstance card = Dinosaur(traits, keywords);
        Assert.True(fixture.Game.Board.AddCardToBoard(controller, card, biome));
        if (ready && card.IsTapped())
        {
            Assert.True(card.UntapCard());
        }
        return card;
    }

    private static Deck CreateDeck()
    {
        Deck deck = new Deck();
        for (int index = 0; index < 60; index++)
        {
            Assert.True(deck.Push(Dinosaur()));
        }
        return deck;
    }

    private static object? Invoke(MethodInfo method, object receiver, params object[] args)
    {
        try
        {
            return method.Invoke(receiver, args);
        }
        catch (TargetInvocationException exception) when (exception.InnerException != null)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;
        }
    }
}

internal sealed record CliGame(
    GameInstance Game,
    PlayerState First,
    PlayerState Second,
    PlayerState Active,
    PlayerState Opponent);

internal sealed class ScriptedCliInput : TextReader
{
    private readonly Queue<Func<string?>> _steps;

    public ScriptedCliInput(params Func<string?>[] steps)
    {
        _steps = new Queue<Func<string?>>(steps);
    }

    public override string? ReadLine()
    {
        return _steps.Count == 0 ? null : _steps.Dequeue()();
    }
}
