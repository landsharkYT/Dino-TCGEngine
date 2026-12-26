using System.Threading;
using System.Threading.Tasks;

public class MainProgram
{
    public static async Task<int> Main(string[] args)
    {
        if (args.Length > 0 && args[0].Equals("deck", StringComparison.OrdinalIgnoreCase))
        {
            DeckCli deckCli = new DeckCli();
            string[] deckArguments = args.Skip(1).ToArray();
            return deckCli.Run(deckArguments);
        }

        using CancellationTokenSource cancellationTokenSource = new CancellationTokenSource();
        ConsoleCancelEventHandler cancelHandler = (sender, eventArgs) =>
        {
            eventArgs.Cancel = true;
            cancellationTokenSource.Cancel();
        };
        Console.CancelKeyPress += cancelHandler;
        try
        {
            ConsolePlayerCommandSource consoleSource = new ConsolePlayerCommandSource();
            DelegatePlayerCommandSource cancellableConsoleSource = new DelegatePlayerCommandSource(
                (observation, prompt, token) =>
                {
                    Task<CommandSourceResult> read = Task.Run(() => consoleSource.GetCommandAsync(observation, prompt, token), token);
                    return read.WaitAsync(token);
                },
                consoleSource.ReceiveFeedback);
            if (args.Length > 0 && args[0].Equals("match", StringComparison.OrdinalIgnoreCase))
            {
                MatchCli matchCli = new MatchCli(cancellableConsoleSource, cancellableConsoleSource);
                string[] matchArguments = args.Skip(1).ToArray();
                int exitCode = await matchCli.RunAsync(matchArguments, cancellationTokenSource.Token);
                if (cancellationTokenSource.IsCancellationRequested)
                {
                    return 130;
                }
                return exitCode;
            }

            GameEngine engine = new GameEngine(cancellableConsoleSource, cancellableConsoleSource);
            await engine.RunInteractiveAsync(args, cancellationTokenSource.Token);
            if (cancellationTokenSource.IsCancellationRequested)
            {
                return 130;
            }
            return 0;
        }
        finally
        {
            Console.CancelKeyPress -= cancelHandler;
        }
    }
}
