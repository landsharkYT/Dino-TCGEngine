using System.Diagnostics.CodeAnalysis;

public sealed class MatchCli
{
    private readonly IPlayerCommandSource _playerOneCommandSource;
    private readonly IPlayerCommandSource _playerTwoCommandSource;

    public MatchCli() : this(new ConsolePlayerCommandSource(), new ConsolePlayerCommandSource())
    {
    }
    public MatchCli(IPlayerCommandSource playerOneCommandSource, IPlayerCommandSource playerTwoCommandSource)
    {
        ArgumentNullException.ThrowIfNull(playerOneCommandSource);
        ArgumentNullException.ThrowIfNull(playerTwoCommandSource);
        _playerOneCommandSource = playerOneCommandSource;
        _playerTwoCommandSource = playerTwoCommandSource;
    }
    public int Run(string[] args)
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
            DatabaseCardReader cardReader = new DatabaseCardReader();
            IReadOnlyList<DatabaseCardDefinition> definitions = cardReader.LoadFromFile(args[0]);
            CardAbilityRegistry? abilityRegistry = null;
            if (args.Length == 4)
            {
                CardAbilityMappingReader mappingReader = new CardAbilityMappingReader();
                IReadOnlyList<CardAbilityMapping> mappings = mappingReader.LoadFromFile(args[3]);
                abilityRegistry = new CardAbilityRegistry(mappings);
            }
            CardCatalog catalog = new CardCatalog(definitions, abilityRegistry);
            DeckListFileReader deckReader = new DeckListFileReader();
            playerOneDeckFile = deckReader.LoadFromFile(args[1]);
            playerTwoDeckFile = deckReader.LoadFromFile(args[2]);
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
                Console.WriteLine("Game failed to start.");
                return 1;
            }
        }
        catch (Exception exception)
        {
            Console.WriteLine($"Match setup failed: {exception.Message}");
            return 2;
        }
        Console.WriteLine($"Starting match: {playerOneDeckFile.Name} vs {playerTwoDeckFile.Name}");
        GameEngine engine = new GameEngine(_playerOneCommandSource, _playerTwoCommandSource);
        engine.RunInteractiveMatch(game, playerOne, playerTwo);
        return 0;
    }
    private static bool TryBuildDeck(string playerName, DeckList deckList, CardCatalog catalog, CardInstanceIDGenerator idGenerator, [NotNullWhen(true)] out Deck? deck)
    {
        DeckBuildResult result = DeckBuilder.Build(deckList, catalog, idGenerator);
        deck = result.Deck;
        if (result.IsSuccess && deck != null)
        {
            return true;
        }
        Console.WriteLine($"{playerName}'s deck failed validation.");
        foreach (string error in result.Errors)
        {
            Console.WriteLine($"- {error}");
        }
        return false;
    }
    private static void PrintUsage()
    {
        Console.WriteLine("Usage: DinoTCG Engine match <catalog-v3.json> <player1-deck.json> <player2-deck.json> [mappings.json]");
    }
}
