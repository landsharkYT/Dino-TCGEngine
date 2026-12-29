using System.Threading;
using System.Threading.Tasks;

public sealed class HeadlessMatchHost
{
    private readonly GameCliRunner? _cliRunner;
    private readonly AgentMatchRunner? _agentRunner;
    private PreparedMatch? _preparedMatch;

    public HeadlessMatchHost(IPlayerCommandSource playerOneCommandSource, IPlayerCommandSource playerTwoCommandSource)
    {
        ArgumentNullException.ThrowIfNull(playerOneCommandSource);
        ArgumentNullException.ThrowIfNull(playerTwoCommandSource);
        _cliRunner = new GameCliRunner(playerOneCommandSource, playerTwoCommandSource);
    }
    public HeadlessMatchHost(IAgentActionSource playerOneActionSource, IAgentActionSource playerTwoActionSource)
    {
        ArgumentNullException.ThrowIfNull(playerOneActionSource);
        ArgumentNullException.ThrowIfNull(playerTwoActionSource);
        _agentRunner = new AgentMatchRunner(playerOneActionSource, playerTwoActionSource);
    }
    public async Task<MatchRunResult> RunFromFilesAsync(string catalogFilePath, string playerOneDeckFilePath, string playerTwoDeckFilePath, string? mappingsFilePath = null, CancellationToken cancellationToken = default)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            MatchInputFiles inputFiles = MatchInputLoader.Load(catalogFilePath, playerOneDeckFilePath, playerTwoDeckFilePath, mappingsFilePath);
            DeckList playerOneDeckList = inputFiles.PlayerOneDeckFile.ToDeckList();
            DeckList playerTwoDeckList = inputFiles.PlayerTwoDeckFile.ToDeckList();
            return await RunAsync(inputFiles.Catalog, playerOneDeckList, playerTwoDeckList, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return new MatchRunResult(MatchRunOutcome.Interrupted, "Match was cancelled.");
        }
        catch (Exception exception)
        {
            return new MatchRunResult(MatchRunOutcome.Failed, $"Headless match failed: {exception.Message}");
        }
    }
    public async Task<MatchRunResult> RunAsync(CardCatalog catalog, DeckList playerOneDeckList, DeckList playerTwoDeckList, CancellationToken cancellationToken = default)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            _preparedMatch = null;
            MatchSetupResult setup = MatchSetup.Create(catalog, playerOneDeckList, playerTwoDeckList);
            if (setup.Match == null)
            {
                if (setup.FailedPlayer == 1 || setup.FailedPlayer == 2)
                {
                    string errors = string.Join(Environment.NewLine, setup.Errors);
                    return new MatchRunResult(MatchRunOutcome.Failed, $"Player {setup.FailedPlayer} deck failed validation.{Environment.NewLine}{errors}");
                }
                return new MatchRunResult(MatchRunOutcome.Failed, string.Join(Environment.NewLine, setup.Errors));
            }
            PreparedMatch match = setup.Match;
            _preparedMatch = match;
            if (_agentRunner != null)
            {
                return await _agentRunner.RunAsync(match.Game, match.PlayerOne, match.PlayerTwo, cancellationToken);
            }
            if (_cliRunner != null)
            {
                return await _cliRunner.RunAsync(match.Game, match.PlayerOne, match.PlayerTwo, cancellationToken);
            }
            return new MatchRunResult(MatchRunOutcome.Failed, "No match runner was configured.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return new MatchRunResult(MatchRunOutcome.Interrupted, "Match was cancelled.");
        }
        catch (Exception exception)
        {
            return new MatchRunResult(MatchRunOutcome.Failed, $"Headless match failed: {exception.Message}");
        }
    }
    public bool CanResumeAgents()
    {
        if (_agentRunner == null || _preparedMatch == null)
        {
            return false;
        }

        GameInstance.GameStatus status = _preparedMatch.Game.GetCurrentGameStatus;
        return status == GameInstance.GameStatus.mulligan || status == GameInstance.GameStatus.active;
    }
    public async Task<MatchRunResult> ResumeAgentsAsync(IAgentActionSource playerOneSource, IAgentActionSource playerTwoSource, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(playerOneSource);
        ArgumentNullException.ThrowIfNull(playerTwoSource);

        PreparedMatch? match = _preparedMatch;
        if (match == null || _agentRunner == null)
        {
            return new MatchRunResult(MatchRunOutcome.Failed, "This host has no agent match to resume.");
        }

        GameInstance.GameStatus status = match.Game.GetCurrentGameStatus;
        if (status != GameInstance.GameStatus.mulligan && status != GameInstance.GameStatus.active)
        {
            return new MatchRunResult(MatchRunOutcome.Failed, $"The match cannot resume from status {status}.");
        }

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            AgentMatchRunner runner = new AgentMatchRunner(playerOneSource, playerTwoSource);
            return await runner.RunAsync(match.Game, match.PlayerOne, match.PlayerTwo, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return new MatchRunResult(MatchRunOutcome.Interrupted, "Match was cancelled.");
        }
        catch (Exception exception)
        {
            return new MatchRunResult(MatchRunOutcome.Failed, $"Resumed match failed: {exception.Message}");
        }
    }
}
