using System.Threading;
using System.Threading.Tasks;

public sealed class GameEngine
{
    private readonly GameCliRunner _cliRunner;
    private readonly TextWriter _output;

    private sealed record PreparedGame(GameInstance Game, PlayerState PlayerOne, PlayerState PlayerTwo);

    public GameEngine() : this(new ConsolePlayerCommandSource(), new ConsolePlayerCommandSource())
    {
    }
    public GameEngine(IPlayerCommandSource playerOneCommandSource, IPlayerCommandSource playerTwoCommandSource)
        : this(playerOneCommandSource, playerTwoCommandSource, Console.Out)
    {
    }
    public GameEngine(IPlayerCommandSource playerOneCommandSource, IPlayerCommandSource playerTwoCommandSource, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(output);
        _output = output;
        _cliRunner = new GameCliRunner(playerOneCommandSource, playerTwoCommandSource);
    }

    private void PrintDeckErrors(string playerName, DeckBuildResult result)
    {
        _output.WriteLine($"{playerName} deck failed validation.");
        foreach(string error in result.Errors)
        {
            _output.WriteLine($"- {error}");
        }
    }

    private CardCatalog CreateSampleCatalog()
    {
        List<DatabaseCardDefinition> catalog = new List<DatabaseCardDefinition>();
        for (int cardID = 1; cardID <= 15; cardID++)
        {
            catalog.Add(new DatabaseCardDefinition
                {
                    CardID = CreateSampleCardID(cardID),
                    Name = $"Testosaurus {cardID}",
                    CardType = "dinosaur",
                    BiomassCost = 2,
                    MaxHealth = 5,
                    Attack = 3,
                    Defense = 2,
                    Size = 2,
                    SpeciesName = $"testosaurus-{cardID}",
                    TribeName = "Tyrannosaurs"
                }
            );
        }
        return new CardCatalog(catalog);
    }

    private DeckList CreateSampleDeckList(CardCatalog catalog, bool includeEffectCards)
    {
        IReadOnlyList<DatabaseCardDefinition> definitions = catalog.GetAllDefinitions();
        List<DatabaseCardDefinition> dinosaurs = definitions.Where(definition => definition.CardType.Equals("dinosaur", StringComparison.OrdinalIgnoreCase)).Take(15).ToList();
        if (dinosaurs.Count != 15)
        {
            throw new InvalidDataException("The catalog does not contain 15 dinosaurs for the sample deck.");
        }
        DeckList deckList = new DeckList();
        if (includeEffectCards)
        {
            IEnumerable<DatabaseCardDefinition> phenomena = definitions.Where(definition => definition.CardType.Equals("phenomenon", StringComparison.OrdinalIgnoreCase)).Take(2);
            IEnumerable<DatabaseCardDefinition> adaptations = definitions.Where(definition => definition.CardType.Equals("adaptation", StringComparison.OrdinalIgnoreCase)).Take(2);
            IEnumerable<DatabaseCardDefinition> instants = definitions.Where(definition => definition.CardType.Equals("instant", StringComparison.OrdinalIgnoreCase) && catalog.TryGetAbilities(definition.CardID, out _)).Take(2);
            foreach (DatabaseCardDefinition effect in phenomena.Concat(adaptations).Concat(instants))
            {
                deckList.AddCard(effect.CardID, 1);
            }
        }
        foreach (DatabaseCardDefinition dinosaur in dinosaurs)
        {
            int quantity = Math.Min(4, 60 - deckList.GetTotalCards());
            if (quantity == 0)
            {
                break;
            }
            deckList.AddCard(dinosaur.CardID, quantity);
        }
        return deckList;
    }
    public void Run(string[] args)
    {
        PreparedGame? preparedGame = PrepareGame(args, includeEffectCards: false);
        if (preparedGame == null)
        {
            return;
        }
        _output.WriteLine("Game started.");
    }
    public async Task RunInteractiveAsync(string[] args, CancellationToken cancellationToken = default)
    {
        PreparedGame? preparedGame = PrepareGame(args, includeEffectCards: true);
        if (preparedGame == null)
        {
            return;
        }
        _output.WriteLine("Game started.");
        MatchRunResult result = await RunInteractiveMatchAsync(preparedGame.Game, preparedGame.PlayerOne, preparedGame.PlayerTwo, cancellationToken);
        MatchResultPrinter.Print(result, _output);
    }
    private PreparedGame? PrepareGame(string[] args, bool includeEffectCards)
    {
        if (args.Length == 0)
        {
            _output.WriteLine("Usage: DinoTCG Engine <path-to-catalog-v3.json> [path-to-mappings.json]");
            return null;
        }
        CardCatalog catalog;
        try
        {
            DatabaseCardReader reader = new DatabaseCardReader();
            IReadOnlyList<DatabaseCardDefinition> definitions = reader.LoadFromFile(args[0]);
            CardAbilityRegistry? abilityRegistry = null;
            if (args.Length >= 2)
            {
                CardAbilityMappingReader mappingReader = new CardAbilityMappingReader();
                IReadOnlyList<CardAbilityMapping> mappings = mappingReader.LoadFromFile(args[1]);
                abilityRegistry = new CardAbilityRegistry(mappings);
            }
            catalog = new CardCatalog(definitions, abilityRegistry);
        }
        catch (Exception exception)
        {
            _output.WriteLine($"Catalog loading failed: {exception.Message}");
            return null;
        }
        _output.WriteLine($"Loaded {catalog.Count()} card definitions.");
        DeckList deckList = CreateSampleDeckList(catalog, includeEffectCards);
        CardInstanceIDGenerator idGenerator = new CardInstanceIDGenerator();
        DeckBuildResult playerOneBuild = DeckBuilder.Build(deckList, catalog, idGenerator);
        DeckBuildResult playerTwoBuild = DeckBuilder.Build(deckList, catalog, idGenerator);
        if (!playerOneBuild.IsSuccess || playerOneBuild.Deck == null)
        {
            PrintDeckErrors("Player 1", playerOneBuild);
            return null;
        }
        if (!playerTwoBuild.IsSuccess || playerTwoBuild.Deck == null)
        {
            PrintDeckErrors("Player 2", playerTwoBuild);
            return null;
        }
        PlayerState playerOne = new PlayerState(playerOneBuild.Deck);
        PlayerState playerTwo = new PlayerState(playerTwoBuild.Deck);
        GameInstance game = new GameInstance(playerOne, playerTwo, idGenerator);
        if (!game.StartGame())
        {
            _output.WriteLine("Game failed to start.");
            return null;
        }
        return new PreparedGame(game, playerOne, playerTwo);
    }
    internal Task<MatchRunResult> RunInteractiveMatchAsync(GameInstance game, PlayerState playerOne, PlayerState playerTwo, CancellationToken cancellationToken = default)
    {
        return _cliRunner.RunAsync(game, playerOne, playerTwo, cancellationToken);
    }
    private static Guid CreateSampleCardID(int number)
    {
        return Guid.Parse($"00000000-0000-0000-0000-{number:D12}");
    }
}
