using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;

public sealed class MatchCli
{
    private readonly IPlayerCommandSource _playerOneCommandSource;
    private readonly IPlayerCommandSource _playerTwoCommandSource;
    private readonly TextWriter _output;

    public MatchCli() : this(new ConsolePlayerCommandSource(), new ConsolePlayerCommandSource())
    {
    }
    public MatchCli(IPlayerCommandSource playerOneCommandSource, IPlayerCommandSource playerTwoCommandSource)
        : this(playerOneCommandSource, playerTwoCommandSource, Console.Out)
    {
    }
    public MatchCli(IPlayerCommandSource playerOneCommandSource, IPlayerCommandSource playerTwoCommandSource, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(playerOneCommandSource);
        ArgumentNullException.ThrowIfNull(playerTwoCommandSource);
        ArgumentNullException.ThrowIfNull(output);
        _playerOneCommandSource = playerOneCommandSource;
        _playerTwoCommandSource = playerTwoCommandSource;
        _output = output;
    }
    public async Task<int> RunAsync(string[] args, CancellationToken cancellationToken = default)
    {
        if (args.Length != 3 && args.Length != 4)
        {
            PrintUsage();
            return 2;
        }
        DeckListFile playerOneDeckFile;
        DeckListFile playerTwoDeckFile;
        PlayerState playerOne;
        PlayerState playerTwo;
        GameInstance game;
        try
        {
            string? mappingsFilePath = null;
            if (args.Length == 4)
            {
                mappingsFilePath = args[3];
            }
            MatchInputFiles inputFiles = MatchInputLoader.Load(args[0], args[1], args[2], mappingsFilePath);
            playerOneDeckFile = inputFiles.PlayerOneDeckFile;
            playerTwoDeckFile = inputFiles.PlayerTwoDeckFile;
            CardCatalog catalog = inputFiles.Catalog;
            DeckList playerOneDeckList = playerOneDeckFile.ToDeckList();
            DeckList playerTwoDeckList = playerTwoDeckFile.ToDeckList();
            CardInstanceIDGenerator idGenerator = new CardInstanceIDGenerator();
            if (!TryBuildDeck("Player 1", playerOneDeckList, catalog, idGenerator, out Deck? playerOneDeck))
            {
                return 1;
            }
            if (!TryBuildDeck("Player 2", playerTwoDeckList, catalog, idGenerator, out Deck? playerTwoDeck))
            {
                return 1;
            }
            playerOne = new PlayerState(playerOneDeck);
            playerTwo = new PlayerState(playerTwoDeck);
            game = new GameInstance(playerOne, playerTwo, idGenerator);
            if (!game.StartGame())
            {
                _output.WriteLine("Game failed to start.");
                return 1;
            }
        }
        catch (Exception exception)
        {
            _output.WriteLine($"Match setup failed: {exception.Message}");
            return 2;
        }
        _output.WriteLine($"Starting match: {playerOneDeckFile.Name} vs {playerTwoDeckFile.Name}");
        GameEngine engine = new GameEngine(_playerOneCommandSource, _playerTwoCommandSource, _output);
        MatchRunResult result = await engine.RunInteractiveMatchAsync(game, playerOne, playerTwo, cancellationToken);
        MatchResultPrinter.Print(result, _output);
        if (result.Outcome is MatchRunOutcome.PlayerOneWon or MatchRunOutcome.PlayerTwoWon or MatchRunOutcome.Draw)
        {
            return 0;
        }
        return 1;
    }
    private bool TryBuildDeck(string playerName, DeckList deckList, CardCatalog catalog, CardInstanceIDGenerator idGenerator, [NotNullWhen(true)] out Deck? deck)
    {
        DeckBuildResult result = DeckBuilder.Build(deckList, catalog, idGenerator);
        deck = result.Deck;
        if (result.IsSuccess && deck != null)
        {
            return true;
        }
        _output.WriteLine($"{playerName}'s deck failed validation.");
        foreach (string error in result.Errors)
        {
            _output.WriteLine($"- {error}");
        }
        return false;
    }
    private void PrintUsage()
    {
        _output.WriteLine("Usage: DinoTCG Engine match <catalog-v3.json> <player1-deck.json> <player2-deck.json> [mappings.json]");
    }
}
