using Xunit;

public sealed class GameCliRunnerResultTests
{
    [Theory]
    [InlineData(40, 0, MatchRunOutcome.PlayerOneWon)]
    [InlineData(0, 40, MatchRunOutcome.PlayerTwoWon)]
    [InlineData(0, 0, MatchRunOutcome.Draw)]
    public async Task CompletedGameReturnsTheOutcomeWithoutRequestingInput(int firstHealth, int secondHealth, MatchRunOutcome expected)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        Assert.True(fixture.First.SetHealth(firstHealth));
        Assert.True(fixture.Second.SetHealth(secondHealth));
        Assert.True(fixture.Game.CheckWinCondition());
        GameCliRunner runner = CreateRunner(RequestWasUnexpected);

        Assert.Equal(new MatchRunResult(expected), await runner.RunAsync(fixture.Game, fixture.First, fixture.Second));
    }
    [Fact]
    public async Task OpeningMulliganEndOfInputReturnsInterruptionWithDetail()
    {
        CliGame fixture = GameEngineCliHarness.CreateMulliganGame();
        GameCliRunner runner = CreateRunner((observation, prompt) => CommandSourceResult.EndOfInput());

        MatchRunResult result = await runner.RunAsync(fixture.Game, fixture.First, fixture.Second);

        Assert.Equal(new MatchRunResult(MatchRunOutcome.Interrupted, "Input ended during the opening mulligan."), result);
    }
    [Theory]
    [InlineData("keep", "Keeping your opening hand was rejected.")]
    [InlineData("redraw", "Redrawing your opening hand was rejected.")]
    public async Task RejectedMulliganActionReturnsFailure(string command, string expected)
    {
        CliGame fixture = GameEngineCliHarness.CreateMulliganGame();
        Assert.True(fixture.Game.KeepOpeningHand(fixture.First));
        List<string> feedback = new List<string>();
        DelegatePlayerCommandSource first = new DelegatePlayerCommandSource((observation, prompt) => CommandSourceResult.FromCommand(command), feedback.Add);
        DelegatePlayerCommandSource second = new DelegatePlayerCommandSource(RequestWasUnexpected, feedback.Add);
        GameCliRunner runner = new GameCliRunner(first, second);

        MatchRunResult result = await runner.RunAsync(fixture.Game, fixture.First, fixture.Second);

        Assert.Equal(new MatchRunResult(MatchRunOutcome.Failed, expected), result);
        Assert.Equal(expected, Assert.Single(feedback));
    }
    [Fact]
    public async Task ResponsePriorityEndOfInputReturnsInterruptionWithDetail()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        Assert.True(fixture.Game.OpenResponseWindow(fixture.Opponent));
        GameCliRunner runner = CreateRunner((observation, prompt) => CommandSourceResult.EndOfInput());

        Assert.Equal(new MatchRunResult(MatchRunOutcome.Interrupted, "Input ended during response priority."), await runner.RunAsync(fixture.Game, fixture.First, fixture.Second));
    }
    [Theory]
    [InlineData(CommandSourceStatus.Disconnected, MatchRunOutcome.Disconnected, "Connection closed by the remote player.")]
    [InlineData(CommandSourceStatus.Failed, MatchRunOutcome.Failed, "The transport failed to read the command.")]
    public async Task CommandSourceTransportStopPreservesOutcomeAndDetail(CommandSourceStatus status, MatchRunOutcome outcome, string detail)
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        CommandSourceResult stop = status switch
        {
            CommandSourceStatus.Disconnected => CommandSourceResult.Disconnected(detail),
            CommandSourceStatus.Failed => CommandSourceResult.Failed(detail),
            _ => throw new ArgumentOutOfRangeException(nameof(status))
        };
        GameCliRunner runner = CreateRunner((_, _) => stop);

        MatchRunResult result = await runner.RunAsync(fixture.Game, fixture.First, fixture.Second);
        using StringWriter output = new StringWriter();
        MatchResultPrinter.Print(result, output);

        Assert.Equal(new MatchRunResult(outcome, detail), result);
        Assert.Equal(detail + Environment.NewLine, output.ToString());
    }
    [Fact]
    public async Task BlockerQuitReturnsInterruptionWithDetail()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame(GameInstance.GamePhases.Combat);
        Assert.True(fixture.Game.DeclareAttackers(fixture.Active, new List<CardInstance>()));
        GameTestSetup.CloseEmptyResponseWindow(fixture.Game);
        GameCliRunner runner = CreateRunner((observation, prompt) => CommandSourceResult.Quit());

        Assert.Equal(new MatchRunResult(MatchRunOutcome.Interrupted, "Player quit during blocker declaration."), await runner.RunAsync(fixture.Game, fixture.First, fixture.Second));
    }
    [Fact]
    public async Task ConsoleSourceRetriesBlankInputAndReturnsExplicitQuitAndEndOfInput()
    {
        using StringReader input = new StringReader(" \nadvance\nqUiT\n");
        using StringWriter output = new StringWriter();
        ConsolePlayerCommandSource source = new ConsolePlayerCommandSource(input, output);

        Assert.Equal(CommandSourceResult.FromCommand("advance"), await source.GetCommandAsync("", "Enter a turn command.", CancellationToken.None));
        Assert.Equal(CommandSourceResult.Quit(), await source.GetCommandAsync("", "", CancellationToken.None));
        Assert.Equal(CommandSourceResult.EndOfInput(), await source.GetCommandAsync("", "", CancellationToken.None));
        Assert.Contains("Enter a command.", output.ToString());
    }
    [Fact]
    public async Task GameThatHasNotStartedReturnsFailureWithDetail()
    {
        PlayerState first = new PlayerState(new Deck());
        PlayerState second = new PlayerState(new Deck());
        GameInstance game = new GameInstance(first, second, new CardInstanceIDGenerator());
        GameCliRunner runner = CreateRunner(RequestWasUnexpected);

        Assert.Equal(new MatchRunResult(MatchRunOutcome.Failed, "Match runner stopped with game status setup."), await runner.RunAsync(game, first, second));
    }
    [Fact]
    public async Task WinnerOutsideTheSuppliedSeatsReturnsFailureWithDetail()
    {
        CliGame fixture = GameEngineCliHarness.CreateGame();
        Assert.True(fixture.First.SetHealth(0));
        Assert.True(fixture.Game.CheckWinCondition());
        GameCliRunner runner = CreateRunner(RequestWasUnexpected);
        PlayerState otherPlayer = new PlayerState(new Deck());

        MatchRunResult result = await runner.RunAsync(fixture.Game, fixture.First, otherPlayer);

        Assert.Equal(new MatchRunResult(MatchRunOutcome.Failed, "Game status is won, but the winner is not either match player."), result);
    }
    private static GameCliRunner CreateRunner(Func<string, string, CommandSourceResult> getCommand)
    {
        DelegatePlayerCommandSource source = new DelegatePlayerCommandSource(getCommand, message => Assert.Fail($"Unexpected feedback: {message}"));
        return new GameCliRunner(source, source);
    }
    private static CommandSourceResult RequestWasUnexpected(string observation, string prompt)
    {
        throw new InvalidOperationException($"Unexpected prompt: {prompt}");
    }
}
