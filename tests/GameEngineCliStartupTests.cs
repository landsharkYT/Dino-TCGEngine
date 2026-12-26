using Xunit;

[Collection("Console output tests")]
public sealed class GameEngineCliStartupTests
{
    [Fact]
    public void RunWithoutArgumentsPrintsUsageAndDoesNotReadInput()
    {
        string output = GameEngineCliHarness.Capture(new ThrowOnRead(), () =>
            new GameEngine().Run(Array.Empty<string>()));

        Assert.Contains("Usage:", output);
        Assert.DoesNotContain("Game started.", output);
    }

    [Fact]
    public void RunWithMissingOrMalformedCatalogPrintsLoadingError()
    {
        string missing = Path.Combine(Path.GetTempPath(), $"missing-catalog-{Guid.NewGuid():N}.json");
        string malformed = Path.Combine(Path.GetTempPath(), $"bad-catalog-{Guid.NewGuid():N}.json");
        File.WriteAllText(malformed, "{not-json");
        try
        {
            foreach (string path in new[] { missing, malformed })
            {
                string output = GameEngineCliHarness.Capture(new ThrowOnRead(), () =>
                    new GameEngine().Run(new[] { path }));
                Assert.Contains("Catalog loading failed:", output);
                Assert.DoesNotContain("Game started.", output);
            }
        }
        finally
        {
            File.Delete(malformed);
        }
    }

    [Fact]
    public void NoninteractiveRunStartsWithValidCatalogWithoutReadingInput()
    {
        string catalog = GameEngineCliHarness.WriteSampleCatalog();
        try
        {
            string output = GameEngineCliHarness.Capture(new ThrowOnRead(), () =>
                new GameEngine().Run(new[] { catalog }));

            Assert.Contains("Loaded 15 card definitions.", output);
            Assert.Contains("Game started.", output);
            Assert.DoesNotContain("type keep or redraw", output);
        }
        finally
        {
            File.Delete(catalog);
        }
    }

    [Fact]
    public void ValidMappingsAllowStartupAndBadMappingsReportLoadingError()
    {
        string catalog = GameEngineCliHarness.WriteSampleCatalog();
        string valid = Path.Combine(Path.GetTempPath(), $"cli-mapping-{Guid.NewGuid():N}.json");
        string malformed = Path.Combine(Path.GetTempPath(), $"cli-mapping-bad-{Guid.NewGuid():N}.json");
        string missing = Path.Combine(Path.GetTempPath(), $"cli-mapping-missing-{Guid.NewGuid():N}.json");
        File.WriteAllText(valid, "{}");
        File.WriteAllText(malformed, "[");
        try
        {
            string success = GameEngineCliHarness.Capture(new ThrowOnRead(), () =>
                new GameEngine().Run(new[] { catalog, valid }));
            Assert.Contains("Game started.", success);

            foreach (string path in new[] { missing, malformed })
            {
                string rejection = GameEngineCliHarness.Capture(new ThrowOnRead(), () =>
                    new GameEngine().Run(new[] { catalog, path }));
                Assert.Contains("Catalog loading failed:", rejection);
                Assert.DoesNotContain("Game started.", rejection);
            }
        }
        finally
        {
            File.Delete(catalog);
            File.Delete(valid);
            File.Delete(malformed);
        }
    }

    [Fact]
    public async Task InteractiveRunPromptsPlayerOneThenPlayerTwoBeforeMatchLoop()
    {
        string catalog = GameEngineCliHarness.WriteSampleCatalog();
        try
        {
            string output = await GameEngineCliHarness.CaptureAsync(
                new StringReader("keep\nkeep\nquit\n"), () =>
                    new GameEngine().RunInteractiveAsync(new[] { catalog }));

            int firstPrompt = output.IndexOf("Player 1: type keep or redraw.", StringComparison.Ordinal);
            int secondPrompt = output.IndexOf("Player 2: type keep or redraw.", StringComparison.Ordinal);
            int matchPrompt = output.IndexOf("Type advance,", StringComparison.Ordinal);
            Assert.True(firstPrompt >= 0);
            Assert.True(secondPrompt > firstPrompt);
            Assert.True(matchPrompt > secondPrompt);
        }
        finally
        {
            File.Delete(catalog);
        }
    }

    [Theory]
    [InlineData("", "Input ended during the opening mulligan.")]
    [InlineData("keep\n", "Input ended during the opening mulligan.")]
    [InlineData("redraw\n", "Input ended during opening bottom-card selection.")]
    [InlineData("QuIt\n", "Player quit during the opening mulligan.")]
    [InlineData("redraw\nquit\n", "Player quit during opening bottom-card selection.")]
    public async Task StopDuringOpeningMulliganExitsCleanly(string input, string expected)
    {
        string catalog = GameEngineCliHarness.WriteSampleCatalog();
        try
        {
            string output = await GameEngineCliHarness.CaptureAsync(new StringReader(input), () =>
                new GameEngine().RunInteractiveAsync(new[] { catalog }));

            Assert.Contains(expected, output);
            Assert.DoesNotContain("Type advance,", output);
        }
        finally
        {
            File.Delete(catalog);
        }
    }

    [Fact]
    public async Task KeepingOpeningHandsPreservesBothHandsAndStartsActiveMatch()
    {
        CliGame fixture = GameEngineCliHarness.CreateMulliganGame();
        CardInstance[] firstHand = fixture.First.Hand.GetCards().ToArray();
        CardInstance[] secondHand = fixture.Second.Hand.GetCards().ToArray();

        (string output, bool completed) = await GameEngineCliHarness.RunMulligansAsync(
            fixture, new StringReader("keep\nkeep\n"));

        Assert.True(completed);
        Assert.Equal(GameInstance.GameStatus.active, fixture.Game.GetCurrentGameStatus);
        Assert.Equal(firstHand, fixture.First.Hand.GetCards());
        Assert.Equal(secondHand, fixture.Second.Hand.GetCards());
        Assert.Contains("Player 1's opening hand:", output);
        Assert.Contains("Player 2's opening hand:", output);
    }

    [Fact]
    public async Task InvalidOpeningResponsePromptsAgainWithoutMovingCards()
    {
        CliGame fixture = GameEngineCliHarness.CreateMulliganGame();
        CardInstance[] original = fixture.First.Hand.GetCards().ToArray();

        (string output, bool completed) = await GameEngineCliHarness.RunMulligansAsync(
            fixture, new StringReader("unsure\nkeep\nkeep\n"));

        Assert.True(completed);
        Assert.Contains("Enter keep or redraw.", output);
        Assert.Equal(original, fixture.First.Hand.GetCards());
        Assert.Equal(53, fixture.First.Deck.Size());
    }

    [Fact]
    public async Task RedrawSelectsExactHandCardForDeckBottom()
    {
        CliGame fixture = GameEngineCliHarness.CreateMulliganGame();
        CardInstance? selected = null;
        ScriptedCliInput input = new ScriptedCliInput(
            () => "redraw",
            () =>
            {
                selected = fixture.First.Hand.GetCards()[2];
                return selected.GetInstanceID().ToString();
            },
            () => "keep");

        (string output, bool completed) = await GameEngineCliHarness.RunMulligansAsync(fixture, input);

        Assert.True(completed);
        Assert.NotNull(selected);
        Assert.Same(selected, fixture.First.Deck.GetCards()[0]);
        Assert.DoesNotContain(selected, fixture.First.Hand.GetCards());
        Assert.Equal(CardZones.Deck, selected.GetCurrentZoneName());
        Assert.Equal(6, fixture.First.Hand.Size());
        Assert.Equal(GameInstance.GameStatus.active, fixture.Game.GetCurrentGameStatus);
        Assert.Contains("enter the instance ID of the card to put on the bottom", output);
    }

    [Fact]
    public async Task InvalidBottomCardIdLeavesMulliganHandUntouchedUntilValidChoice()
    {
        CliGame fixture = GameEngineCliHarness.CreateMulliganGame();
        CardInstance[]? redrawnHand = null;
        ScriptedCliInput input = new ScriptedCliInput(
            () => "redraw",
            () =>
            {
                redrawnHand = fixture.First.Hand.GetCards().ToArray();
                return "not-an-id";
            },
            () =>
            {
                Assert.Equal(redrawnHand, fixture.First.Hand.GetCards());
                return "999999999";
            },
            () =>
            {
                Assert.Equal(redrawnHand, fixture.First.Hand.GetCards());
                return fixture.First.Hand.GetCards()[0].GetInstanceID().ToString();
            },
            () => "keep");

        (string output, bool completed) = await GameEngineCliHarness.RunMulligansAsync(fixture, input);

        Assert.True(completed);
        Assert.Contains("Enter a valid instance ID.", output);
        Assert.Contains("That card is not in this hand.", output);
        Assert.Equal(6, fixture.First.Hand.Size());
    }

    private sealed class ThrowOnRead : StringReader
    {
        public ThrowOnRead() : base(string.Empty)
        {
        }

        public override string? ReadLine()
        {
            throw new InvalidOperationException("Noninteractive Run read from input.");
        }

        public override ValueTask<string?> ReadLineAsync(CancellationToken cancellationToken)
        {
            throw new InvalidOperationException("Noninteractive Run read from input.");
        }
    }
}
