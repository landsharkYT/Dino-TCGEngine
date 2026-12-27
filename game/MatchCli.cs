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
        MatchInputFiles inputFiles;
        PreparedMatch match;
        try
        {
            string? mappingsFilePath = null;
            if (args.Length == 4)
            {
                mappingsFilePath = args[3];
            }
            inputFiles = MatchInputLoader.Load(args[0], args[1], args[2], mappingsFilePath);
            MatchSetupResult setup = MatchSetup.Create(inputFiles.Catalog, inputFiles.PlayerOneDeckFile.ToDeckList(), inputFiles.PlayerTwoDeckFile.ToDeckList());
            if (setup.Match == null)
            {
                if (setup.FailedPlayer == 0)
                {
                    _output.WriteLine("Game failed to start.");
                }
                else
                {
                    _output.WriteLine($"Player {setup.FailedPlayer}'s deck failed validation.");
                    foreach (string error in setup.Errors)
                    {
                        _output.WriteLine($"- {error}");
                    }
                }
                return 1;
            }
            match = setup.Match;
        }
        catch (Exception exception)
        {
            _output.WriteLine($"Match setup failed: {exception.Message}");
            return 2;
        }
        _output.WriteLine($"Starting match: {inputFiles.PlayerOneDeckFile.Name} vs {inputFiles.PlayerTwoDeckFile.Name}");
        GameCliRunner runner = new GameCliRunner(_playerOneCommandSource, _playerTwoCommandSource);
        MatchRunResult result = await runner.RunAsync(match.Game, match.PlayerOne, match.PlayerTwo, cancellationToken);
        MatchResultPrinter.Print(result, _output);
        if (result.Outcome is MatchRunOutcome.PlayerOneWon or MatchRunOutcome.PlayerTwoWon or MatchRunOutcome.Draw)
        {
            return 0;
        }
        return 1;
    }
    private void PrintUsage()
    {
        _output.WriteLine("Usage: DinoTCG Engine match <catalog-v3.json> <player1-deck.json> <player2-deck.json> [mappings.json]");
    }
}
