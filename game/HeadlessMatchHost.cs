using System.Threading;
using System.Threading.Tasks;

public sealed class HeadlessMatchHost
{
    private readonly GameCliRunner _runner;

    public HeadlessMatchHost(IPlayerCommandSource playerOneCommandSource, IPlayerCommandSource playerTwoCommandSource)
    {
        ArgumentNullException.ThrowIfNull(playerOneCommandSource);
        ArgumentNullException.ThrowIfNull(playerTwoCommandSource);
        _runner = new GameCliRunner(playerOneCommandSource, playerTwoCommandSource);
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
            ArgumentNullException.ThrowIfNull(catalog);
            ArgumentNullException.ThrowIfNull(playerOneDeckList);
            ArgumentNullException.ThrowIfNull(playerTwoDeckList);
            cancellationToken.ThrowIfCancellationRequested();
            CardInstanceIDGenerator idGenerator = new CardInstanceIDGenerator();

            DeckBuildResult playerOneBuild = DeckBuilder.Build(playerOneDeckList, catalog, idGenerator);
            if (!playerOneBuild.IsSuccess || playerOneBuild.Deck == null)
            {
                string errors = string.Join(Environment.NewLine, playerOneBuild.Errors);
                return new MatchRunResult(MatchRunOutcome.Failed, $"Player 1 deck failed validation.{Environment.NewLine}{errors}");
            }
            DeckBuildResult playerTwoBuild = DeckBuilder.Build(playerTwoDeckList, catalog, idGenerator);
            if (!playerTwoBuild.IsSuccess || playerTwoBuild.Deck == null)
            {
                string errors = string.Join(Environment.NewLine, playerTwoBuild.Errors);
                return new MatchRunResult(MatchRunOutcome.Failed, $"Player 2 deck failed validation.{Environment.NewLine}{errors}");
            }

            PlayerState playerOne = new PlayerState(playerOneBuild.Deck);
            PlayerState playerTwo = new PlayerState(playerTwoBuild.Deck);
            GameInstance game = new GameInstance(playerOne, playerTwo, idGenerator);
            if (!game.StartGame())
            {
                return new MatchRunResult(MatchRunOutcome.Failed, "The game could not start.");
            }
            return await _runner.RunAsync(game, playerOne, playerTwo, cancellationToken);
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
}
