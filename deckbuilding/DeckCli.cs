using System.Text.Json;

public sealed class DeckCli
{
    private const string ContextUsage = "Usage: DinoTCG Engine deck context <catalog-v3.json> <TCGRules.md> [mappings.json]";

    public int Run(string[] args)
    {
        if (args.Length == 0)
        {
            PrintUsage();
            return 2;
        }
        if (args[0].Equals("context", StringComparison.OrdinalIgnoreCase))
        {
            return RunContext(args);
        }
        if (args[0].Equals("validate", StringComparison.OrdinalIgnoreCase))
        {
            return RunValidate(args);
        }
        if (args[0].Equals("export", StringComparison.OrdinalIgnoreCase))
        {
            return RunExport(args);
        }
        if (args[0].Equals("list", StringComparison.OrdinalIgnoreCase))
        {
            return RunList(args);
        }
        if (args[0].Equals("save", StringComparison.OrdinalIgnoreCase))
        {
            return RunSave(args);
        }
        PrintUsage();
        return 2;
    }
    private int RunValidate(string[] args)
    {
        bool jsonOutput = args.Length == 4 && args[3].Equals("--json", StringComparison.OrdinalIgnoreCase);
        if (args.Length != 3 && !jsonOutput)
        {
            PrintUsage();
            return 2;
        }
        try
        {
            DatabaseCardReader cardReader = new DatabaseCardReader();
            IReadOnlyList<DatabaseCardDefinition> definitions = cardReader.LoadFromFile(args[1]);
            CardCatalog catalog = new CardCatalog(definitions);
            DeckListFileReader deckReader = new DeckListFileReader();
            DeckListFile deckFile = deckReader.LoadFromFile(args[2]);
            DeckList deckList = deckFile.ToDeckList();
            DeckValidationResult result = DeckValidation.Validate(deckList, catalog);
            if (jsonOutput)
            {
                if (result.IsValid)
                {
                    PrintJsonResult("valid", deckFile.Name, deckList.GetTotalCards(), result.Errors, null);
                    return 0;
                }
                PrintJsonResult("invalid", deckFile.Name, deckList.GetTotalCards(), result.Errors, null);
                return 1;
            }
            PrintDeck(deckFile, deckList, catalog);
            if (!result.IsValid)
            {
                Console.WriteLine("Deck is invalid.");
                foreach (string error in result.Errors)
                {
                    Console.WriteLine($"- {error}");
                }
                return 1;
            }
            Console.WriteLine("Deck is valid.");
            return 0;
        }
        catch (Exception exception)
        {
            if (jsonOutput)
            {
                PrintJsonResult("error", null, 0, new[] { exception.Message }, null);
            }
            else
            {
                Console.WriteLine($"Deck validation could not run: {exception.Message}");
            }
            return 2;
        }
    }
    private int RunExport(string[] args)
    {
        if (args.Length != 4)
        {
            PrintUsage();
            return 2;
        }
        try
        {
            DatabaseCardReader cardReader = new DatabaseCardReader();
            IReadOnlyList<DatabaseCardDefinition> definitions = cardReader.LoadFromFile(args[1]);
            CardCatalog catalog = new CardCatalog(definitions);
            DeckListFileReader deckReader = new DeckListFileReader();
            DeckListFile draft = deckReader.LoadFromFile(args[2]);
            DeckList deckList = draft.ToDeckList();
            DeckValidationResult validation = DeckValidation.Validate(deckList, catalog);
            if (!validation.IsValid)
            {
                PrintJsonResult("invalid", draft.Name, deckList.GetTotalCards(), validation.Errors, null);
                return 1;
            }
            DeckListFile exportFile = new DeckListFile
            {
                FormatVersion = draft.FormatVersion,
                Name = draft.Name,
                Cards = draft.Cards.OrderBy(entry => entry.CardGuid).ToList()
            };
            JsonSerializerOptions jsonOptions = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };
            string exportJson = JsonSerializer.Serialize(exportFile, jsonOptions);
            string outputPath = Path.GetFullPath(args[3]);
            File.WriteAllText(outputPath, exportJson);
            PrintJsonResult("exported", exportFile.Name, deckList.GetTotalCards(), Array.Empty<string>(), outputPath);
            return 0;
        }
        catch (Exception exception)
        {
            PrintJsonResult("error", null, 0, new[] { exception.Message }, null);
            return 2;
        }
    }
    private int RunList(string[] args)
    {
        if (args.Length != 2)
        {
            PrintUsage();
            return 2;
        }
        try
        {
            DeckLibrary library = new DeckLibrary(args[1]);
            IReadOnlyList<SavedDeck> decks = library.ListDecks();
            JsonSerializerOptions options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
            Console.WriteLine(JsonSerializer.Serialize(new { decks }, options));
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"Deck library could not be listed: {exception.Message}");
            return 2;
        }
    }
    private int RunSave(string[] args)
    {
        if (args.Length != 4)
        {
            PrintUsage();
            return 2;
        }
        try
        {
            DatabaseCardReader cardReader = new DatabaseCardReader();
            IReadOnlyList<DatabaseCardDefinition> definitions = cardReader.LoadFromFile(args[1]);
            CardCatalog catalog = new CardCatalog(definitions);
            DeckListFileReader deckReader = new DeckListFileReader();
            DeckListFile draft = deckReader.LoadFromFile(args[2]);
            DeckLibrary library = new DeckLibrary(args[3]);
            DeckSaveResult result = library.SaveDeck(draft, catalog);
            string status;
            int exitCode;
            if (result.Saved)
            {
                status = "saved";
                exitCode = 0;
            }
            else if (result.DuplicatePath != null)
            {
                status = "duplicate";
                exitCode = 1;
            }
            else
            {
                status = "invalid";
                exitCode = 1;
            }
            PrintSaveResult(status, draft.Name, draft.ToDeckList().GetTotalCards(), result.FilePath, result.DuplicatePath, result.Errors);
            return exitCode;
        }
        catch (Exception exception)
        {
            PrintSaveResult("error", null, 0, null, null, new[] { exception.Message });
            return 2;
        }
    }
    private int RunContext(string[] args)
    {
        if (args.Length != 3 && args.Length != 4)
        {
            Console.Error.WriteLine(ContextUsage);
            return 2;
        }
        try
        {
            DatabaseCardReader cardReader = new DatabaseCardReader();
            IReadOnlyList<DatabaseCardDefinition> definitions = cardReader.LoadFromFile(args[1]);
            CardAbilityRegistry? abilityRegistry = null;
            if (args.Length == 4)
            {
                CardAbilityMappingReader mappingReader = new CardAbilityMappingReader();
                IReadOnlyList<CardAbilityMapping> mappings = mappingReader.LoadFromFile(args[3]);
                abilityRegistry = new CardAbilityRegistry(mappings);
            }
            CardCatalog catalog = new CardCatalog(definitions, abilityRegistry);
            string rulesText = File.ReadAllText(args[2]);
            var cards = catalog.GetAllDefinitions()
                .OrderBy(card => card.CardType, StringComparer.OrdinalIgnoreCase)
                .ThenBy(card => card.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(card => card.CardID)
                .Select(card =>
                {
                    catalog.TryGetAbilities(card.CardID, out IReadOnlyList<string> abilityKeys);
                    return new
                    {
                        cardGuid = card.CardID,
                        slug = card.Slug,
                        name = card.Name,
                        type = card.CardType,
                        status = card.Status,
                        cost = card.BiomassCost,
                        tribe = card.TribeName,
                        species = card.SpeciesName,
                        speciesFamily = card.SpeciesFamily,
                        maxHealth = card.MaxHealth,
                        attack = card.Attack,
                        defense = card.Defense,
                        size = card.Size,
                        features = card.Features.Select(feature => new
                        {
                            slug = feature.Slug,
                            name = feature.Name,
                            value = feature.Value
                        }),
                        rulesText = card.RulesText,
                        abilityKeys
                    };
                })
                .ToList();
            var context = new
            {
                contextVersion = 1,
                deckConstraints = new
                {
                    requiredCards = DeckValidation.RequiredDeckSize,
                    maximumCopies = new
                    {
                        dinosaur = DeckValidation.MaximumDinosaurCopies,
                        instant = DeckValidation.MaximumEffectCardCopies,
                        adaptation = DeckValidation.MaximumEffectCardCopies,
                        phenomenon = DeckValidation.MaximumEffectCardCopies
                    }
                },
                rules = rulesText,
                cards
            };
            string json = JsonSerializer.Serialize(context);
            Console.WriteLine(json);
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"Deck context could not be loaded: {exception.Message}");
            return 2;
        }
    }
    private static void PrintDeck(DeckListFile deckFile, DeckList deckList, CardCatalog catalog)
    {
        Console.WriteLine($"Deck: {deckFile.Name}");
        Console.WriteLine($"Cards: {deckList.GetTotalCards()}");
        foreach (KeyValuePair<Guid, int> entry in deckList.GetEntries())
        {
            if (catalog.TryGetDefinition(entry.Key, out DatabaseCardDefinition? definition) && definition != null)
            {
                Console.WriteLine($"- {entry.Value} x {definition.Name}");
            }
            else
            {
                Console.WriteLine($"- {entry.Value} x Unknown card ({entry.Key})");
            }
        }
    }
    private static void PrintJsonResult(string status, string? deckName, int cardCount, IReadOnlyList<string> errors, string? outputPath)
    {
        var result = new
        {
            status,
            deckName,
            cardCount,
            errors,
            outputPath
        };
        Console.WriteLine(JsonSerializer.Serialize(result));
    }
    private static void PrintSaveResult(string status, string? deckName, int cardCount, string? filePath, string? duplicatePath, IReadOnlyList<string> errors)
    {
        var result = new
        {
            status,
            deckName,
            cardCount,
            filePath,
            duplicatePath,
            errors
        };
        Console.WriteLine(JsonSerializer.Serialize(result));
    }
    private static void PrintUsage()
    {
        Console.Error.WriteLine(ContextUsage);
        Console.Error.WriteLine("Usage: DinoTCG Engine deck validate <catalog-v3.json> <deck.json> [--json]");
        Console.Error.WriteLine("Usage: DinoTCG Engine deck export <catalog-v3.json> <draft.json> <output.json>");
        Console.Error.WriteLine("Usage: DinoTCG Engine deck list <library-directory>");
        Console.Error.WriteLine("Usage: DinoTCG Engine deck save <catalog-v3.json> <draft.json> <library-directory>");
    }
}
