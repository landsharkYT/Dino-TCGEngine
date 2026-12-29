using System.Diagnostics;
using System.Net.Sockets;
using System.Runtime.Versioning;
using System.Text;
using System.Text.Json;
using Xunit;

[Collection("Console output tests")]
public sealed class DeckAndMatchCliTests
{
    [Fact]
    public void DeckCliValidDeckReturnsSuccessAndPrintsCardSummary()
    {
        using CliFiles files = new CliFiles();

        (int exitCode, string output) = Capture(new NoConsoleInput(), () => new DeckCli().Run(new[] { "validate", files.Catalog, files.FirstDeck }));

        Assert.Equal(0, exitCode);
        Assert.Contains("Deck: First", output);
        Assert.Contains("Cards: 60", output);
        Assert.Contains("Deck is valid.", output);
        Assert.Contains("4 x CLI Dinosaur 1", output);
    }
    [Fact]
    public void DeckCliInvalidDeckReturnsValidationErrors()
    {
        using CliFiles files = new CliFiles();
        string shortDeck = files.WriteDeck("Short", quantity: 3);

        (int exitCode, string output) = Capture(new NoConsoleInput(), () => new DeckCli().Run(new[] { "validate", files.Catalog, shortDeck }));

        Assert.Equal(1, exitCode);
        Assert.Contains("Cards: 45", output);
        Assert.Contains("Deck is invalid.", output);
        Assert.Contains("- ", output);
        Assert.DoesNotContain("Deck is valid.", output);
    }
    [Theory]
    [InlineData("bad-arguments")]
    [InlineData("missing-catalog")]
    [InlineData("missing-deck")]
    [InlineData("malformed-catalog")]
    [InlineData("malformed-deck")]
    public void DeckCliBadArgumentsAndFilesReturnSetupFailure(string caseName)
    {
        using CliFiles files = new CliFiles();
        string malformedCatalog = files.WriteText("{not-json");
        string malformedDeck = files.WriteText("{not-json");
        string missing = files.MissingPath;
        string[] args = caseName switch
        {
            "bad-arguments" => new[] { "validate", files.Catalog },
            "missing-catalog" => new[] { "validate", missing, files.FirstDeck },
            "missing-deck" => new[] { "validate", files.Catalog, missing },
            "malformed-catalog" => new[] { "validate", malformedCatalog, files.FirstDeck },
            _ => new[] { "validate", files.Catalog, malformedDeck }
        };

        (int exitCode, string output, string errors) = CaptureDeck(args);

        Assert.Equal(2, exitCode);
        if (caseName == "bad-arguments")
        {
            Assert.Empty(output);
            Assert.Contains("Usage: DinoTCG Engine deck validate", errors);
        }
        else
        {
            Assert.Contains("Deck validation could not run:", output);
        }
    }
    [Fact]
    public void DeckCliRejectsUnknownVerbWithoutReadingFiles()
    {
        using CliFiles files = new CliFiles();

        (int exitCode, string output, string errors) = CaptureDeck(new[] { "build", files.Catalog, files.FirstDeck });

        Assert.Equal(2, exitCode);
        Assert.Empty(output);
        Assert.Contains("Usage: DinoTCG Engine deck context", errors);
        Assert.Contains("Usage: DinoTCG Engine deck validate", errors);
    }
    [Theory]
    [InlineData("valid", 0, 60)]
    [InlineData("invalid", 1, 75)]
    [InlineData("error", 2, 0)]
    public void DeckCliJsonValidationReportsStatusAndErrors(string expectedStatus, int expectedCode, int expectedCardCount)
    {
        using CliFiles files = new CliFiles();
        string deckPath = expectedStatus switch
        {
            "valid" => files.FirstDeck,
            "invalid" => files.WriteDeck("Over limit", quantity: 5),
            _ => files.MissingPath
        };

        (int exitCode, string output, string errors) = CaptureDeck(new[] { "validate", files.Catalog, deckPath, "--JSON" });

        Assert.Equal(expectedCode, exitCode);
        Assert.Empty(errors);
        using JsonDocument document = JsonDocument.Parse(output);
        JsonElement result = document.RootElement;
        Assert.Equal(expectedStatus, result.GetProperty("status").GetString());
        Assert.Equal(expectedCardCount, result.GetProperty("cardCount").GetInt32());
        Assert.Equal(JsonValueKind.Null, result.GetProperty("outputPath").ValueKind);
        JsonElement resultErrors = result.GetProperty("errors");
        if (expectedStatus == "valid")
        {
            Assert.Equal("First", result.GetProperty("deckName").GetString());
            Assert.Empty(resultErrors.EnumerateArray());
        }
        else if (expectedStatus == "invalid")
        {
            Assert.Equal("Over limit", result.GetProperty("deckName").GetString());
            Assert.Contains(resultErrors.EnumerateArray(), error => error.GetString()!.Contains("exactly 60 cards"));
            Assert.Contains(resultErrors.EnumerateArray(), error => error.GetString()!.Contains("at most 4"));
        }
        else
        {
            Assert.Equal(JsonValueKind.Null, result.GetProperty("deckName").ValueKind);
            Assert.Single(resultErrors.EnumerateArray());
        }
    }
    [Fact]
    public void DeckCliExportsVersionOneDeckInGuidOrder()
    {
        using CliFiles files = new CliFiles();
        DeckListFileReader reader = new DeckListFileReader();
        DeckListFile draft = reader.LoadFromFile(files.FirstDeck);
        string reversedDraft = files.WriteText(JsonSerializer.Serialize(draft with
        {
            Cards = draft.Cards.OrderByDescending(entry => entry.CardGuid).ToList()
        }));
        string outputPath = files.WriteText(string.Empty);

        (int exitCode, string output, string errors) = CaptureDeck(new[] { "export", files.Catalog, reversedDraft, outputPath });

        Assert.Equal(0, exitCode);
        Assert.Empty(errors);
        using JsonDocument response = JsonDocument.Parse(output);
        Assert.Equal("exported", response.RootElement.GetProperty("status").GetString());
        Assert.Equal(outputPath, response.RootElement.GetProperty("outputPath").GetString());
        Assert.Equal(60, response.RootElement.GetProperty("cardCount").GetInt32());
        DeckListFile exportedDeck = reader.LoadFromFile(outputPath);
        Assert.Equal(1, exportedDeck.FormatVersion);
        Assert.Equal(draft.Name, exportedDeck.Name);
        Assert.Equal(draft.Cards.OrderBy(entry => entry.CardGuid), exportedDeck.Cards);
        using JsonDocument exportedJson = JsonDocument.Parse(File.ReadAllText(outputPath));
        JsonElement firstCard = exportedJson.RootElement.GetProperty("cards")[0];
        Assert.Equal(exportedDeck.Cards[0].CardGuid, firstCard.GetProperty("cardGuid").GetGuid());
        Assert.Equal(4, firstCard.GetProperty("quantity").GetInt32());
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DeckCliRejectsIllegalExportBeforeWriting(bool destinationExists)
    {
        using CliFiles files = new CliFiles();
        string shortDeck = files.WriteDeck("Short", quantity: 3);
        string outputPath = files.WriteText("existing file");
        if (!destinationExists)
        {
            File.Delete(outputPath);
        }

        (int exitCode, string output, string errors) = CaptureDeck(new[] { "export", files.Catalog, shortDeck, outputPath });

        Assert.Equal(1, exitCode);
        Assert.Empty(errors);
        using JsonDocument response = JsonDocument.Parse(output);
        Assert.Equal("invalid", response.RootElement.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, response.RootElement.GetProperty("outputPath").ValueKind);
        if (destinationExists)
        {
            Assert.Equal("existing file", File.ReadAllText(outputPath));
        }
        else
        {
            Assert.False(File.Exists(outputPath));
        }
    }
    [Fact]
    public void DeckSaveDetectsSameCardsDespiteDifferentNameAndOrder()
    {
        using CliFiles files = new CliFiles();
        string libraryPath = Path.Combine(Path.GetTempPath(), $"dino-decks-{Guid.NewGuid():N}");
        Directory.CreateDirectory(libraryPath);
        try
        {
            (int firstCode, string firstOutput, string firstErrors) = CaptureDeck(new[] { "save", files.Catalog, files.FirstDeck, libraryPath });

            Assert.Equal(0, firstCode);
            Assert.Empty(firstErrors);
            using JsonDocument firstResponse = JsonDocument.Parse(firstOutput);
            Assert.Equal("saved", firstResponse.RootElement.GetProperty("status").GetString());
            string savedPath = firstResponse.RootElement.GetProperty("filePath").GetString()!;
            Assert.True(File.Exists(savedPath));

            DeckListFile original = new DeckListFileReader().LoadFromFile(files.FirstDeck);
            string reorderedDraft = files.WriteText(JsonSerializer.Serialize(original with
            {
                Name = "Another Name",
                Cards = original.Cards.OrderByDescending(card => card.CardGuid).ToList()
            }));
            (int secondCode, string secondOutput, string secondErrors) = CaptureDeck(new[] { "save", files.Catalog, reorderedDraft, libraryPath });

            Assert.Equal(1, secondCode);
            Assert.Empty(secondErrors);
            using JsonDocument secondResponse = JsonDocument.Parse(secondOutput);
            Assert.Equal("duplicate", secondResponse.RootElement.GetProperty("status").GetString());
            Assert.Equal(savedPath, secondResponse.RootElement.GetProperty("duplicatePath").GetString());
            Assert.Single(Directory.GetFiles(libraryPath, "*.json"));

            (int listCode, string listOutput, string listErrors) = CaptureDeck(new[] { "list", libraryPath });

            Assert.Equal(0, listCode);
            Assert.Empty(listErrors);
            using JsonDocument listResponse = JsonDocument.Parse(listOutput);
            Assert.Single(listResponse.RootElement.GetProperty("decks").EnumerateArray());
        }
        finally
        {
            Directory.Delete(libraryPath, recursive: true);
        }
    }
    [Fact]
    public void DeckSaveDistinguishesInvalidDeckFromLoadingError()
    {
        using CliFiles files = new CliFiles();
        string libraryPath = Path.Combine(Path.GetTempPath(), $"dino-decks-{Guid.NewGuid():N}");
        Directory.CreateDirectory(libraryPath);
        try
        {
            string shortDeck = files.WriteDeck("Short", quantity: 3);
            (int invalidCode, string invalidOutput, string invalidErrors) = CaptureDeck(new[] { "save", files.Catalog, shortDeck, libraryPath });

            Assert.Equal(1, invalidCode);
            Assert.Empty(invalidErrors);
            using JsonDocument invalidResponse = JsonDocument.Parse(invalidOutput);
            Assert.Equal("invalid", invalidResponse.RootElement.GetProperty("status").GetString());
            Assert.NotEmpty(invalidResponse.RootElement.GetProperty("errors").EnumerateArray());

            (int errorCode, string errorOutput, string errorMessages) = CaptureDeck(new[] { "save", files.Catalog, files.MissingPath, libraryPath });

            Assert.Equal(2, errorCode);
            Assert.Empty(errorMessages);
            using JsonDocument errorResponse = JsonDocument.Parse(errorOutput);
            Assert.Equal("error", errorResponse.RootElement.GetProperty("status").GetString());
            Assert.Empty(Directory.GetFiles(libraryPath, "*.json"));
        }
        finally
        {
            Directory.Delete(libraryPath, recursive: true);
        }
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DeckContextOutputsRulesConstraintsAndFullCardPool(bool includeMappings)
    {
        using CliFiles files = new CliFiles();
        const string rules = "# Deck rules\n\nBuild a deck from the catalog.\n";
        string rulesPath = files.WriteText(rules);
        List<string> args = new List<string> { "CoNtExT", files.Catalog, rulesPath };
        Guid mappedCard = TestCardIDs.FromInt(900001);
        if (includeMappings)
        {
            args.Add(files.WriteText(JsonSerializer.Serialize(new Dictionary<Guid, string[]>
            {
                [mappedCard] = new[] { "repair" }
            })));
        }

        (int exitCode, string output, string errors) = CaptureDeck(args.ToArray());

        Assert.Equal(0, exitCode);
        Assert.Empty(errors);
        using JsonDocument document = JsonDocument.Parse(output);
        JsonElement context = document.RootElement;
        Assert.Equal(1, context.GetProperty("contextVersion").GetInt32());
        Assert.Equal(rules, context.GetProperty("rules").GetString());
        JsonElement constraints = context.GetProperty("deckConstraints");
        Assert.Equal(60, constraints.GetProperty("requiredCards").GetInt32());
        JsonElement maximumCopies = constraints.GetProperty("maximumCopies");
        Assert.Equal(4, maximumCopies.GetProperty("dinosaur").GetInt32());
        Assert.Equal(1, maximumCopies.GetProperty("instant").GetInt32());
        Assert.Equal(1, maximumCopies.GetProperty("adaptation").GetInt32());
        Assert.Equal(1, maximumCopies.GetProperty("phenomenon").GetInt32());
        JsonElement[] cards = context.GetProperty("cards").EnumerateArray().ToArray();
        Assert.Equal(15, cards.Length);
        Assert.Equal(mappedCard, cards[0].GetProperty("cardGuid").GetGuid());
        Assert.Equal("CLI Dinosaur 10", cards[1].GetProperty("name").GetString());
        Assert.Equal("dinosaur", cards[0].GetProperty("type").GetString());
        Assert.Equal(5, cards[0].GetProperty("maxHealth").GetInt32());
        Assert.False(cards[0].TryGetProperty("boosterPackNumbers", out _));
        JsonElement keys = cards[0].GetProperty("abilityKeys");
        if (includeMappings)
        {
            Assert.Equal("repair", Assert.Single(keys.EnumerateArray()).GetString());
        }
        else
        {
            Assert.Empty(keys.EnumerateArray());
        }
        Assert.Empty(cards[1].GetProperty("abilityKeys").EnumerateArray());
    }
    [Theory]
    [InlineData(false, "Usage: DinoTCG Engine deck context")]
    [InlineData(true, "Deck context could not be loaded:")]
    public void DeckContextReportsErrorsWithoutWritingToStdout(bool includeMissingRulesPath, string expectedError)
    {
        using CliFiles files = new CliFiles();
        List<string> args = new List<string> { "context", files.Catalog };
        if (includeMissingRulesPath)
        {
            args.Add(files.MissingPath);
        }

        (int exitCode, string output, string errors) = CaptureDeck(args.ToArray());

        Assert.Equal(2, exitCode);
        Assert.Empty(output);
        Assert.Contains(expectedError, errors);
    }
    [Fact]
    public async Task MatchCliBuildsDecksAndRoutesMulligansToInjectedSeatsWithoutConsoleInput()
    {
        using CliFiles files = new CliFiles();
        RecordingSource first = new RecordingSource("keep");
        RecordingSource second = new RecordingSource("keep");

        (int exitCode, string output) = await CaptureAsync(new NoConsoleInput(), () =>
            new MatchCli(first, second).RunAsync(new[]
            {
                files.Catalog, files.FirstDeck, files.SecondDeck
            }));

        Assert.Equal(1, exitCode);
        Assert.Contains("Starting match: First vs Second", output);
        Assert.Contains("Input ended during the turn.", output);
        Assert.Contains("Player 1: type keep or redraw.", first.Requests[0].Prompt);
        Assert.Contains("Player 2: type keep or redraw.", second.Requests[0].Prompt);
        Assert.Contains("Player 1's opening hand:", first.Requests[0].Observation);
        Assert.Contains("Player 2's opening hand:", second.Requests[0].Observation);
        Assert.Equal(3, first.Requests.Count + second.Requests.Count);
        Assert.Contains(first.Requests.Concat(second.Requests), request => request.Prompt.Contains("Type advance,", StringComparison.Ordinal));
        Assert.Empty(first.Feedback);
        Assert.Empty(second.Feedback);
    }
    [Fact]
    public async Task MatchCliReportsCancellationFromAnAsyncCommandSource()
    {
        using CliFiles files = new CliFiles();
        using StringWriter output = new StringWriter();
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        DelegatePlayerCommandSource first = new DelegatePlayerCommandSource(async (_, prompt, token) =>
        {
            Assert.Contains("Player 1: type keep or redraw.", prompt);
            Assert.Equal(cancellation.Token, token);
            await Task.Yield();
            cancellation.Cancel();
            token.ThrowIfCancellationRequested();
            return CommandSourceResult.FromCommand("keep");
        }, _ => Assert.Fail("Unexpected feedback."));
        RecordingSource second = new RecordingSource();

        int exitCode = await new MatchCli(first, second, output).RunAsync(new[] { files.Catalog, files.FirstDeck, files.SecondDeck }, cancellation.Token);

        Assert.Equal(1, exitCode);
        Assert.Contains("Match was cancelled.", output.ToString());
        Assert.Empty(second.Requests);
    }
    [Fact]
    public async Task MatchCliReportsDisconnectWithoutDetailAndReturnsNonzero()
    {
        using CliFiles files = new CliFiles();
        using StringWriter output = new StringWriter();
        DelegatePlayerCommandSource first = new DelegatePlayerCommandSource((_, _) => new CommandSourceResult(CommandSourceStatus.Disconnected), _ => Assert.Fail("Unexpected feedback."));
        RecordingSource second = new RecordingSource();

        int exitCode = await new MatchCli(first, second, output).RunAsync(new[] { files.Catalog, files.FirstDeck, files.SecondDeck });

        Assert.Equal(1, exitCode);
        Assert.Contains("A player disconnected.", output.ToString());
        Assert.Empty(second.Requests);
    }
    [Fact]
    public async Task MatchCliReportsCommandSourceFailureAndReturnsNonzero()
    {
        using CliFiles files = new CliFiles();
        using StringWriter output = new StringWriter();
        DelegatePlayerCommandSource first = new DelegatePlayerCommandSource((_, _) => CommandSourceResult.Failed("Seat one input failed."), _ => Assert.Fail("Unexpected feedback."));
        RecordingSource second = new RecordingSource();

        int exitCode = await new MatchCli(first, second, output).RunAsync(new[] { files.Catalog, files.FirstDeck, files.SecondDeck });

        Assert.Equal(1, exitCode);
        Assert.Contains("Seat one input failed.", output.ToString());
        Assert.Empty(second.Requests);
    }
    [Fact]
    public async Task MatchCliAcceptsOptionalMappingsForCatalogCards()
    {
        using CliFiles files = new CliFiles();
        string mapping = files.WriteText(JsonSerializer.Serialize(new Dictionary<Guid, string[]>
        {
            [TestCardIDs.FromInt(900001)] = new[] { "repair" }
        }));
        RecordingSource first = new RecordingSource("keep");
        RecordingSource second = new RecordingSource("keep");

        (int exitCode, string output) = await CaptureAsync(new NoConsoleInput(), () =>
            new MatchCli(first, second).RunAsync(new[]
            {
                files.Catalog, files.FirstDeck, files.SecondDeck, mapping
            }));

        Assert.Equal(1, exitCode);
        Assert.Contains("Starting match: First vs Second", output);
        Assert.NotEmpty(first.Requests);
        Assert.NotEmpty(second.Requests);
    }
    [Fact]
    public async Task InjectedWriterReceivesStartupAndInterruptionWithoutUsingConsoleOut()
    {
        using CliFiles files = new CliFiles();
        using StringWriter injected = new StringWriter();
        RecordingSource first = new RecordingSource("quit");
        RecordingSource second = new RecordingSource();
        int code = -1;

        string consoleOutput = await GameEngineCliHarness.CaptureAsync(new NoConsoleInput(), async () =>
        {
            code = await new MatchCli(first, second, injected).RunAsync(new[] { files.Catalog, files.FirstDeck, files.SecondDeck });
        });

        Assert.Equal(1, code);
        Assert.Empty(consoleOutput);
        Assert.Contains("Starting match: First vs Second", injected.ToString());
        Assert.Contains("Player quit during the opening mulligan.", injected.ToString());
        Assert.Single(first.Requests);
        Assert.Empty(second.Requests);
    }
    [Fact]
    public async Task ForeignAbilityMappingsFailBeforeEitherSourceIsPrompted()
    {
        using CliFiles files = new CliFiles();
        string mapping = files.WriteText(JsonSerializer.Serialize(new Dictionary<Guid, string[]>
        {
            [TestCardIDs.FromInt(999999)] = new[] { "repair" }
        }));
        RecordingSource first = new RecordingSource();
        RecordingSource second = new RecordingSource();
        using StringWriter output = new StringWriter();

        int code = await new MatchCli(first, second, output).RunAsync(new[] { files.Catalog, files.FirstDeck, files.SecondDeck, mapping });

        Assert.Equal(2, code);
        Assert.Contains("Match setup failed:", output.ToString());
        Assert.Contains("missing from the catalog", output.ToString());
        Assert.Empty(first.Requests);
        Assert.Empty(second.Requests);
    }
    [Fact]
    public async Task InteractiveStartupCancellationDuringMulliganSkipsTurnLoop()
    {
        using CliFiles files = new CliFiles();
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        using StringWriter output = new StringWriter();
        TaskCompletionSource<CommandSourceResult> pending = new(TaskCreationOptions.RunContinuationsAsynchronously);
        int firstRequests = 0;
        int secondRequests = 0;
        DelegatePlayerCommandSource first = new DelegatePlayerCommandSource((_, prompt, token) =>
        {
            firstRequests++;
            Assert.Contains("Player 1: type keep or redraw.", prompt);
            Assert.Equal(cancellation.Token, token);
            token.Register(() => pending.TrySetCanceled(token));
            return pending.Task;
        }, _ => Assert.Fail("Unexpected feedback."));
        DelegatePlayerCommandSource second = new DelegatePlayerCommandSource((_, _, _) =>
        {
            secondRequests++;
            return Task.FromResult(CommandSourceResult.Quit());
        }, _ => Assert.Fail("Unexpected feedback."));
        GameEngine engine = new GameEngine(first, second, output);

        Task run = engine.RunInteractiveAsync(new[] { files.Catalog }, cancellation.Token);
        Assert.False(run.IsCompleted);
        cancellation.Cancel();
        await run;

        Assert.Equal(1, firstRequests);
        Assert.Equal(0, secondRequests);
        Assert.Contains("Loaded 15 card definitions.", output.ToString());
        Assert.Contains("Game started.", output.ToString());
        Assert.Contains("Match was cancelled.", output.ToString());
        Assert.DoesNotContain("Type advance,", output.ToString());
    }
    [Fact]
    public async Task AutomaticDeckExhaustionWinReturnsSuccessExitCode()
    {
        using CliFiles files = new CliFiles();
        using StringWriter output = new StringWriter();
        AutoAdvanceSource first = new AutoAdvanceSource();
        AutoAdvanceSource second = new AutoAdvanceSource();

        int code = await new MatchCli(first, second, output).RunAsync(new[] { files.Catalog, files.FirstDeck, files.SecondDeck });

        Assert.Equal(0, code);
        Assert.Contains("wins.", output.ToString());
        Assert.True(first.RequestCount > 1);
        Assert.True(second.RequestCount > 1);
    }
    [Theory]
    [InlineData("bad-arguments", 2)]
    [InlineData("missing-catalog", 2)]
    [InlineData("missing-deck", 2)]
    [InlineData("malformed-deck", 2)]
    [InlineData("invalid-deck", 1)]
    [InlineData("missing-mappings", 2)]
    public async Task MatchCliRejectsInvalidSetupBeforePromptingPlayers(string caseName, int expectedCode)
    {
        using CliFiles files = new CliFiles();
        string malformed = files.WriteText("{not-json");
        string invalid = files.WriteDeck("Short", quantity: 3);
        string[] args = caseName switch
        {
            "bad-arguments" => new[] { files.Catalog },
            "missing-catalog" => new[] { files.MissingPath, files.FirstDeck, files.SecondDeck },
            "missing-deck" => new[] { files.Catalog, files.MissingPath, files.SecondDeck },
            "malformed-deck" => new[] { files.Catalog, malformed, files.SecondDeck },
            "invalid-deck" => new[] { files.Catalog, invalid, files.SecondDeck },
            _ => new[] { files.Catalog, files.FirstDeck, files.SecondDeck, files.MissingPath }
        };
        RecordingSource first = new RecordingSource();
        RecordingSource second = new RecordingSource();

        (int exitCode, string output) = await CaptureAsync(new NoConsoleInput(), () => new MatchCli(first, second).RunAsync(args));

        Assert.Equal(expectedCode, exitCode);
        Assert.Contains(caseName switch
        {
            "bad-arguments" => "Usage: DinoTCG Engine match",
            "invalid-deck" => "deck failed validation.",
            _ => "Match setup failed:"
        }, output);
        Assert.Empty(first.Requests);
        Assert.Empty(second.Requests);
        Assert.DoesNotContain("Starting match:", output);
    }
    [Fact]
    public async Task HeadlessHostReturnsMatchOutcomeWithoutConsoleIO()
    {
        using CliFiles files = new CliFiles();
        AutoAdvanceSource first = new AutoAdvanceSource();
        AutoAdvanceSource second = new AutoAdvanceSource();
        HeadlessMatchHost host = new HeadlessMatchHost(first, second);

        MatchRunResult? result = null;
        string consoleOutput = await GameEngineCliHarness.CaptureAsync(new NoConsoleInput(), async () =>
        {
            result = await host.RunFromFilesAsync(files.Catalog, files.FirstDeck, files.SecondDeck);
        });

        Assert.Empty(consoleOutput);
        Assert.NotNull(result);
        Assert.True(result.Outcome is MatchRunOutcome.PlayerOneWon or MatchRunOutcome.PlayerTwoWon or MatchRunOutcome.Draw, result.Detail);
        Assert.True(first.RequestCount > 0);
        Assert.True(second.RequestCount > 0);
    }
    [Fact]
    public async Task HeadlessHostRunsTypedAgentsFromDeckFiles()
    {
        using CliFiles files = new CliFiles();
        int firstRequests = 0;
        int secondRequests = 0;

        DelegateAgentActionSource first = new DelegateAgentActionSource(observation =>
        {
            firstRequests++;
            if (observation.Decision == AgentDecisionKind.OpeningHand)
            {
                return AgentActionSourceResult.FromAction(new AgentAction { Type = AgentActionKind.KeepOpeningHand });
            }
            return AgentActionSourceResult.EndOfInput();
        }, message => { });

        DelegateAgentActionSource second = new DelegateAgentActionSource(observation =>
        {
            secondRequests++;
            if (observation.Decision == AgentDecisionKind.OpeningHand)
            {
                return AgentActionSourceResult.FromAction(new AgentAction { Type = AgentActionKind.KeepOpeningHand });
            }
            return AgentActionSourceResult.EndOfInput();
        }, message => { });

        HeadlessMatchHost host = new HeadlessMatchHost(first, second);
        MatchRunResult? result = null;
        string output = await GameEngineCliHarness.CaptureAsync(new StringReader(""), async () =>
        {
            result = await host.RunFromFilesAsync(files.Catalog, files.FirstDeck, files.SecondDeck);
        });

        Assert.Empty(output);
        Assert.NotNull(result);
        Assert.Equal(MatchRunOutcome.Interrupted, result.Outcome);
        Assert.True(firstRequests >= 1);
        Assert.True(secondRequests >= 1);
    }
    [Fact]
    public async Task HeadlessHostResumesWithReplacementAgentsAndRetainsPriorityPass()
    {
        using CliFiles files = new CliFiles();
        AgentObservation? stoppedAt = null;
        Action<string> rejectFeedback = message => Assert.Fail($"Unexpected feedback: {message}");
        DelegateAgentActionSource original = new DelegateAgentActionSource(observation =>
        {
            if (observation.Decision == AgentDecisionKind.ResponsePriority && observation.Viewer == observation.ActivePlayer)
            {
                stoppedAt = observation;
                return AgentActionSourceResult.Disconnected("Test disconnect.");
            }
            AgentActionKind action = observation.Decision switch
            {
                AgentDecisionKind.OpeningHand => AgentActionKind.KeepOpeningHand,
                AgentDecisionKind.TurnAction => AgentActionKind.AdvancePhase,
                AgentDecisionKind.ResponsePriority => AgentActionKind.PassPriority,
                _ => throw new InvalidOperationException($"Unexpected decision: {observation.Decision}.")
            };
            return AgentActionSourceResult.FromAction(new AgentAction { Type = action });
        }, rejectFeedback);
        HeadlessMatchHost host = new HeadlessMatchHost(original, original);
        Assert.False(host.CanResumeAgents());

        MatchRunResult disconnected = await host.RunFromFilesAsync(files.Catalog, files.FirstDeck, files.SecondDeck);

        Assert.Equal(MatchRunOutcome.Disconnected, disconnected.Outcome);
        Assert.True(host.CanResumeAgents());
        AgentObservation prior = Assert.IsType<AgentObservation>(stoppedAt);
        Assert.True(prior.CombatStartPending);
        List<AgentDecisionKind> resumedDecisions = new List<AgentDecisionKind>();
        DelegateAgentActionSource ReplacementSource(AgentPlayerId viewer)
        {
            return new DelegateAgentActionSource(observation =>
            {
                Assert.Equal(viewer, observation.Viewer);
                Assert.Equal(prior.Viewer, observation.Viewer);
                Assert.Equal(prior.TurnNumber, observation.TurnNumber);
                Assert.Equal(prior.You.HandCards.Select(card => card.InstanceId), observation.You.HandCards.Select(card => card.InstanceId));
                resumedDecisions.Add(observation.Decision);
                if (resumedDecisions.Count == 1)
                {
                    Assert.True(observation.CombatStartPending);
                    return AgentActionSourceResult.FromAction(new AgentAction { Type = AgentActionKind.PassPriority });
                }
                Assert.Equal(GameInstance.GamePhases.Combat, observation.Phase);
                Assert.False(observation.ResponseWindowOpen);
                return AgentActionSourceResult.EndOfInput();
            }, rejectFeedback);
        }

        MatchRunResult resumed = await host.ResumeAgentsAsync(ReplacementSource(AgentPlayerId.PlayerOne), ReplacementSource(AgentPlayerId.PlayerTwo));

        Assert.Equal(MatchRunOutcome.Interrupted, resumed.Outcome);
        Assert.Equal(new[] { AgentDecisionKind.ResponsePriority, AgentDecisionKind.AttackerDeclaration }, resumedDecisions);
    }
    [Fact]
    public async Task HeadlessHostCompletesTypedMatchFromDeckFiles()
    {
        using CliFiles files = new CliFiles();
        List<AgentDecisionKind> firstDecisions = new List<AgentDecisionKind>();
        List<AgentDecisionKind> secondDecisions = new List<AgentDecisionKind>();

        DelegateAgentActionSource CreateSource(AgentPlayerId player, List<AgentDecisionKind> decisions)
        {
            return new DelegateAgentActionSource(observation =>
            {
                Assert.Equal(player, observation.Viewer);
                decisions.Add(observation.Decision);
                Assert.True(decisions.Count < 2000, "The automatic match should finish.");

                AgentAction action = observation.Decision switch
                {
                    AgentDecisionKind.OpeningHand => new AgentAction { Type = AgentActionKind.KeepOpeningHand },
                    AgentDecisionKind.AttackerDeclaration => new AgentAction { Type = AgentActionKind.DeclareAttackers },
                    AgentDecisionKind.BlockerDeclaration => new AgentAction { Type = AgentActionKind.FinishBlockerDeclaration },
                    AgentDecisionKind.ResponsePriority => new AgentAction { Type = AgentActionKind.PassPriority },
                    AgentDecisionKind.TurnAction when observation.CombatStep == GameInstance.CombatStep.Damage => new AgentAction { Type = AgentActionKind.ResolveCombat },
                    AgentDecisionKind.TurnAction when observation.Phase == GameInstance.GamePhases.Cleanup && observation.You.HandCount > 9 => new AgentAction { Type = AgentActionKind.DiscardCard, CardInstanceId = observation.You.HandCards[0].InstanceId },
                    AgentDecisionKind.TurnAction => new AgentAction { Type = AgentActionKind.AdvancePhase },
                    _ => throw new InvalidOperationException($"Unexpected decision: {observation.Decision}.")
                };
                return AgentActionSourceResult.FromAction(action);
            }, _ => { });
        }

        HeadlessMatchHost host = new HeadlessMatchHost(CreateSource(AgentPlayerId.PlayerOne, firstDecisions), CreateSource(AgentPlayerId.PlayerTwo, secondDecisions));
        MatchRunResult? result = null;
        string consoleOutput = await GameEngineCliHarness.CaptureAsync(new NoConsoleInput(), async () =>
        {
            result = await host.RunFromFilesAsync(files.Catalog, files.FirstDeck, files.SecondDeck);
        });

        Assert.Empty(consoleOutput);
        Assert.NotNull(result);
        Assert.True(result.Outcome is MatchRunOutcome.PlayerOneWon or MatchRunOutcome.PlayerTwoWon or MatchRunOutcome.Draw, result.Detail);
        Assert.False(host.CanResumeAgents());
        Assert.Equal(AgentDecisionKind.OpeningHand, firstDecisions[0]);
        Assert.Equal(AgentDecisionKind.OpeningHand, secondDecisions[0]);
        Assert.Contains(AgentDecisionKind.TurnAction, firstDecisions);
        Assert.Contains(AgentDecisionKind.TurnAction, secondDecisions);
    }
    [Fact]
    public async Task HeadlessHostRunsMatchFromInMemoryCatalogAndDeckLists()
    {
        List<DatabaseCardDefinition> definitions = new List<DatabaseCardDefinition>();
        DeckList firstDeck = new DeckList();
        DeckList secondDeck = new DeckList();
        for (int number = 1; number <= 15; number++)
        {
            Guid cardID = TestCardIDs.FromInt(number);
            definitions.Add(new DatabaseCardDefinition
            {
                CardID = cardID,
                Name = $"Dinosaur {number}",
                CardType = "dinosaur",
                MaxHealth = 5,
                Attack = 3,
                Defense = 2,
                Size = 2,
                SpeciesName = $"Species {number}",
                TribeName = "Tyrannosaurs"
            });
            Assert.True(firstDeck.AddCard(cardID, 4));
            Assert.True(secondDeck.AddCard(cardID, 4));
        }
        CardCatalog catalog = new CardCatalog(definitions);
        AutoAdvanceSource first = new AutoAdvanceSource();
        AutoAdvanceSource second = new AutoAdvanceSource();
        HeadlessMatchHost host = new HeadlessMatchHost(first, second);

        MatchRunResult result = await host.RunAsync(catalog, firstDeck, secondDeck);

        Assert.True(result.Outcome is MatchRunOutcome.PlayerOneWon or MatchRunOutcome.PlayerTwoWon or MatchRunOutcome.Draw, result.Detail);
        Assert.True(first.RequestCount > 0);
        Assert.True(second.RequestCount > 0);
    }
    [Fact]
    public async Task SeparateHeadlessHostsCompleteConcurrentMatchesWithSharedCatalogAndDeckLists()
    {
        using CliFiles files = new CliFiles();
        MatchInputFiles inputs = MatchInputLoader.Load(files.Catalog, files.FirstDeck, files.SecondDeck);
        CardCatalog catalog = inputs.Catalog;
        DeckList firstDeck = inputs.PlayerOneDeckFile.ToDeckList();
        DeckList secondDeck = inputs.PlayerTwoDeckFile.ToDeckList();

        TaskCompletionSource<bool> bothMatchesStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        int matchesAtFirstCommand = 0;

        IPlayerCommandSource GatedSource(AutoAdvanceSource inner) =>
            new DelegatePlayerCommandSource(async (observation, prompt, token) =>
            {
                if (Interlocked.Increment(ref matchesAtFirstCommand) == 2)
                {
                    bothMatchesStarted.TrySetResult(true);
                }
                await bothMatchesStarted.Task.WaitAsync(TimeSpan.FromSeconds(10), token);
                return await inner.GetCommandAsync(observation, prompt, token);
            }, inner.ReceiveFeedback);

        AutoAdvanceSource firstMatchFirst = new AutoAdvanceSource();
        AutoAdvanceSource firstMatchSecond = new AutoAdvanceSource();
        AutoAdvanceSource secondMatchFirst = new AutoAdvanceSource();
        AutoAdvanceSource secondMatchSecond = new AutoAdvanceSource();
        HeadlessMatchHost firstHost = new HeadlessMatchHost(GatedSource(firstMatchFirst), firstMatchSecond);
        HeadlessMatchHost secondHost = new HeadlessMatchHost(GatedSource(secondMatchFirst), secondMatchSecond);

        MatchRunResult[] results = await Task.WhenAll(firstHost.RunAsync(catalog, firstDeck, secondDeck), secondHost.RunAsync(catalog, firstDeck, secondDeck))
            .WaitAsync(TimeSpan.FromSeconds(20));

        Assert.All(results, result => Assert.True(result.Outcome is MatchRunOutcome.PlayerOneWon or MatchRunOutcome.PlayerTwoWon or MatchRunOutcome.Draw, result.Detail));
        Assert.True(firstMatchFirst.RequestCount > 0);
        Assert.True(firstMatchSecond.RequestCount > 0);
        Assert.True(secondMatchFirst.RequestCount > 0);
        Assert.True(secondMatchSecond.RequestCount > 0);
    }
    [Fact]
    public async Task HeadlessHostRejectsInvalidDeckBeforeRequestingCommands()
    {
        using CliFiles files = new CliFiles();
        string invalidDeck = files.WriteDeck("Short", quantity: 3);
        RecordingSource first = new RecordingSource();
        RecordingSource second = new RecordingSource();
        HeadlessMatchHost host = new HeadlessMatchHost(first, second);

        MatchRunResult result = await host.RunFromFilesAsync(files.Catalog, invalidDeck, files.SecondDeck);

        Assert.Equal(MatchRunOutcome.Failed, result.Outcome);
        Assert.Contains("Player 1 deck failed validation.", result.Detail);
        Assert.Empty(first.Requests);
        Assert.Empty(second.Requests);
    }
    [Fact]
    public async Task HeadlessHostReturnsSetupFailureForMissingCatalog()
    {
        using CliFiles files = new CliFiles();
        RecordingSource first = new RecordingSource();
        RecordingSource second = new RecordingSource();
        HeadlessMatchHost host = new HeadlessMatchHost(first, second);

        MatchRunResult result = await host.RunFromFilesAsync(files.MissingPath, files.FirstDeck, files.SecondDeck);

        Assert.Equal(MatchRunOutcome.Failed, result.Outcome);
        Assert.Contains("Headless match failed:", result.Detail);
        Assert.Empty(first.Requests);
        Assert.Empty(second.Requests);
    }
    [AgentQueueFact]
    [UnsupportedOSPlatform("windows")]
    public async Task QueueResumesDisconnectedMatchAndRecordsOneFinalResult()
    {
        using CliFiles files = new CliFiles();
        DirectoryInfo directory = Directory.CreateTempSubdirectory("dino-queue-");
        try
        {
            string socketPath = Path.Combine(directory.FullName, "queue.sock");
            string resultsPath = Path.Combine(directory.FullName, "results.jsonl");
            string disconnectingAgent = Path.Combine(directory.FullName, "disconnect.sh");
            string sampleAgent = Path.Combine(FindEngineDirectory().FullName, "SamplePlayAgent.sh");
            File.WriteAllText(disconnectingAgent, "#!/bin/sh\nread -r request\nexit 0\n");
            File.SetUnixFileMode(disconnectingAgent, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

            using CancellationTokenSource cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            CancellationToken token = cancellation.Token;
            AgentQueueServer server = new AgentQueueServer(socketPath, files.Catalog, resultsPath, mappingsPath: null);
            Task serverRun = server.RunAsync(token);
            Guid matchId;
            try
            {
                JsonElement first = await SendQueueRequestAsync(socketPath, new { agentId = "first", deckPath = files.FirstDeck, executablePath = sampleAgent }, token);
                Assert.Equal("queued", first.GetProperty("status").GetString());
                JsonElement second = await SendQueueRequestAsync(socketPath, new { agentId = "second", deckPath = files.SecondDeck, executablePath = disconnectingAgent }, token);
                Assert.Equal("paired", second.GetProperty("status").GetString());
                matchId = second.GetProperty("matchId").GetGuid();

                while (true)
                {
                    JsonElement paused = await SendQueueRequestAsync(socketPath, new { type = "paused" }, token);
                    Assert.Equal("paused", paused.GetProperty("status").GetString());
                    if (paused.GetProperty("matchIds").EnumerateArray().Any(id => id.GetGuid() == matchId))
                    {
                        break;
                    }
                    await Task.Delay(25, token);
                }
                Assert.False(File.Exists(resultsPath));

                JsonElement resumed = await SendQueueRequestAsync(socketPath, new { type = "resume", matchId, playerOneExecutablePath = sampleAgent, playerTwoExecutablePath = sampleAgent }, token);
                Assert.Equal("resuming", resumed.GetProperty("status").GetString());
                Assert.Equal(matchId, resumed.GetProperty("matchId").GetGuid());

                while (!File.Exists(resultsPath))
                {
                    await Task.Delay(25, token);
                }
            }
            finally
            {
                cancellation.Cancel();
                await serverRun.WaitAsync(TimeSpan.FromSeconds(5));
            }

            string row = Assert.Single(File.ReadAllLines(resultsPath));
            QueuedMatchResult result = Assert.IsType<QueuedMatchResult>(JsonSerializer.Deserialize<QueuedMatchResult>(row, AgentProtocolJson.CreateOptions()));
            Assert.Equal(matchId, result.MatchId);
            Assert.Equal("first", result.PlayerOneAgentId);
            Assert.Equal("second", result.PlayerTwoAgentId);
            Assert.True(result.Outcome is MatchRunOutcome.PlayerOneWon or MatchRunOutcome.PlayerTwoWon or MatchRunOutcome.Draw, result.Detail);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
    [Fact]
    public void MainProgramDispatchesDeckAndMatchCommands()
    {
        using CliFiles files = new CliFiles();

        (int deckCode, string deckOutput) = RunMain(new[] { "deck", "validate", files.Catalog, files.FirstDeck });
        (int matchCode, string matchOutput) = RunMain(new[] { "match", files.Catalog, files.FirstDeck, files.SecondDeck }, "keep\nkeep\nquit\n");
        (int badCode, string badOutput) = RunMain(new[] { "match" });

        Assert.Equal(0, deckCode);
        Assert.Contains("Deck is valid.", deckOutput);
        Assert.Equal(1, matchCode);
        Assert.Contains("Starting match: First vs Second", matchOutput);
        Assert.Contains("type keep or redraw", matchOutput);
        Assert.Contains("Player quit during the turn.", matchOutput);
        Assert.Equal(2, badCode);
        Assert.Contains("Usage: DinoTCG Engine match", badOutput);
    }
    private static (int Code, string Output) Capture(TextReader input, Func<int> action)
    {
        int code = -1;
        string output = GameEngineCliHarness.Capture(input, () => code = action());
        return (code, output);
    }
    private static (int Code, string Output, string Errors) CaptureDeck(string[] args)
    {
        TextWriter previousError = Console.Error;
        using StringWriter errors = new StringWriter();
        try
        {
            Console.SetError(errors);
            (int code, string output) = Capture(new NoConsoleInput(), () => new DeckCli().Run(args));
            return (code, output, errors.ToString());
        }
        finally
        {
            Console.SetError(previousError);
        }
    }
    private static async Task<(int Code, string Output)> CaptureAsync(TextReader input, Func<Task<int>> action)
    {
        int code = -1;
        string output = await GameEngineCliHarness.CaptureAsync(input, async () =>
        {
            code = await action();
        });
        return (code, output);
    }
    private static async Task<JsonElement> SendQueueRequestAsync(string socketPath, object request, CancellationToken cancellationToken)
    {
        using Socket socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        await socket.ConnectAsync(new UnixDomainSocketEndPoint(socketPath), cancellationToken);
        using NetworkStream stream = new NetworkStream(socket);
        using StreamReader reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
        string line = JsonSerializer.Serialize(request) + "\n";
        await stream.WriteAsync(Encoding.UTF8.GetBytes(line), cancellationToken);
        string? reply = await reader.ReadLineAsync(cancellationToken);
        Assert.NotNull(reply);
        return JsonSerializer.Deserialize<JsonElement>(reply);
    }
    private static DirectoryInfo FindEngineDirectory()
    {
        DirectoryInfo? directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null &&
            !File.Exists(Path.Combine(directory.FullName, "DinoTCG Engine.csproj")))
        {
            directory = directory.Parent;
        }
        Assert.NotNull(directory);
        return directory;
    }
    private static (int Code, string Output) RunMain(IReadOnlyList<string> arguments, string input = "")
    {
        DirectoryInfo directory = FindEngineDirectory();
        string project = Path.Combine(directory.FullName, "DinoTCG Engine.csproj");
        ProcessStartInfo start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = directory.FullName,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        start.ArgumentList.Add("run");
        start.ArgumentList.Add("--project");
        start.ArgumentList.Add(project);
        start.ArgumentList.Add("--no-launch-profile");
        start.ArgumentList.Add("--");
        foreach (string argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }
        using Process process = Process.Start(start)!;
        process.StandardInput.Write(input);
        process.StandardInput.Close();
        Task<string> output = process.StandardOutput.ReadToEndAsync();
        Task<string> errors = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(30000))
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException("MainProgram did not exit after test input ended.");
        }
        return (process.ExitCode, output.GetAwaiter().GetResult() +
            errors.GetAwaiter().GetResult());
    }

    private sealed class CliFiles : IDisposable
    {
        private readonly List<string> _paths = new List<string>();
        public string Catalog { get; }
        public string FirstDeck { get; }
        public string SecondDeck { get; }
        public string MissingPath => Path.Combine(Path.GetTempPath(), $"missing-dino-cli-{Guid.NewGuid():N}.json");

        public CliFiles()
        {
            Catalog = GameEngineCliHarness.WriteSampleCatalog();
            _paths.Add(Catalog);
            FirstDeck = WriteDeck("First");
            SecondDeck = WriteDeck("Second");
        }
        public string WriteDeck(string name, int quantity = 4)
        {
            return WriteText(JsonSerializer.Serialize(new
            {
                formatVersion = 1,
                name,
                cards = Enumerable.Range(1, 15).Select(number => new
                {
                    cardGuid = TestCardIDs.FromInt(900000 + number),
                    quantity
                }).ToArray()
            }));
        }
        public string WriteText(string text)
        {
            string path = Path.Combine(Path.GetTempPath(), $"dino-cli-file-{Guid.NewGuid():N}.json");
            File.WriteAllText(path, text);
            _paths.Add(path);
            return path;
        }
        public void Dispose()
        {
            foreach (string path in _paths)
            {
                File.Delete(path);
            }
        }
    }

    private sealed class RecordingSource : IPlayerCommandSource
    {
        private readonly Queue<string?> _commands;
        public List<(string Observation, string Prompt)> Requests { get; } = new();
        public List<string> Feedback { get; } = new();

        public RecordingSource(params string?[] commands)
        {
            _commands = new Queue<string?>(commands);
        }
        public Task<CommandSourceResult> GetCommandAsync(string observation, string prompt, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Requests.Add((observation, prompt));
            if (_commands.TryDequeue(out string? command))
            {
                return Task.FromResult(GameEngineCliHarness.ToCommandSourceResult(command));
            }
            return Task.FromResult(CommandSourceResult.EndOfInput());
        }
        public void ReceiveFeedback(string message) => Feedback.Add(message);
    }

    private sealed class NoConsoleInput : TextReader
    {
        public override string? ReadLine() =>
            throw new Xunit.Sdk.XunitException("The CLI read Console.In despite injected sources.");
    }

    private sealed class AutoAdvanceSource : IPlayerCommandSource
    {
        public int RequestCount { get; private set; }

        public Task<CommandSourceResult> GetCommandAsync(string observation, string prompt, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            RequestCount++;
            Assert.True(RequestCount < 2000, "The automatic match should finish.");
            string command;
            if (prompt.Contains("type keep or redraw.", StringComparison.Ordinal))
            {
                command = "keep";
            }
            else if (prompt.Contains("response priority:", StringComparison.Ordinal))
            {
                command = "pass";
            }
            else if (prompt.Contains("type block <", StringComparison.Ordinal))
            {
                command = "block-done";
            }
            else if (prompt.Contains("Use discard <instanceID>", StringComparison.Ordinal))
            {
                int handStart = observation.IndexOf("Your hand:", StringComparison.Ordinal);
                Assert.True(handStart >= 0);
                string[] handLines = observation[handStart..].Split('\n');
                string firstCardLine = handLines.First(line => line.TrimStart().StartsWith("ID ", StringComparison.Ordinal));
                string cardID = firstCardLine.Trim().Split(' ')[1];
                command = $"discard {cardID}";
            }
            else if (observation.Contains("Step: DeclareAttackers", StringComparison.Ordinal))
            {
                command = "attack none";
            }
            else if (observation.Contains("Step: Damage", StringComparison.Ordinal))
            {
                command = "resolve";
            }
            else
            {
                command = "advance";
            }
            return Task.FromResult(CommandSourceResult.FromCommand(command));
        }
        public void ReceiveFeedback(string message)
        {
            if (!message.StartsWith("Phase advance was rejected.", StringComparison.Ordinal))
            {
                Assert.Fail($"Unexpected automatic-match feedback: {message}");
            }
        }
    }
}

internal sealed class AgentQueueFactAttribute : FactAttribute
{
    public AgentQueueFactAttribute()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip = "The agent queue requires a Unix socket and Unix executables.";
        }
    }
}
