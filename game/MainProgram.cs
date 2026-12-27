using System.Text.Json;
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
            if (args.Length > 0 && args[0].Equals("agent-queue", StringComparison.OrdinalIgnoreCase))
            {
                if (args.Length != 4 && args.Length != 5)
                {
                    Console.Error.WriteLine("Usage: agent-queue <socket-path> <catalog.json> <results.jsonl> [mappings.json]");
                    return 2;
                }
                string? mappingsPath = null;
                if (args.Length == 5)
                {
                    mappingsPath = args[4];
                }
                AgentQueueServer server = new AgentQueueServer(args[1], args[2], args[3], mappingsPath);
                await server.RunAsync(cancellationTokenSource.Token);
                if (cancellationTokenSource.IsCancellationRequested)
                {
                    return 130;
                }
                return 0;
            }
            if (args.Length > 0 && args[0].Equals("agent-match", StringComparison.OrdinalIgnoreCase))
            {
                if (args.Length != 6 && args.Length != 7)
                {
                    Console.Error.WriteLine("Usage: agent-match <catalog.json> <deck1.json> <deck2.json> <agent1-executable> <agent2-executable> [mappings.json]");
                    return 2;
                }
                string? mappingsPath = null;
                if (args.Length == 7)
                {
                    mappingsPath = args[6];
                }
                await using ProcessAgentActionSource firstAgent = new ProcessAgentActionSource(args[4]);
                await using ProcessAgentActionSource secondAgent = new ProcessAgentActionSource(args[5]);
                HeadlessMatchHost host = new HeadlessMatchHost(firstAgent, secondAgent);
                MatchRunResult result = await host.RunFromFilesAsync(args[1], args[2], args[3], mappingsPath, cancellationTokenSource.Token);
                Console.WriteLine(JsonSerializer.Serialize(result, AgentProtocolJson.CreateOptions()));
                if (cancellationTokenSource.IsCancellationRequested)
                {
                    return 130;
                }
                if (result.Outcome == MatchRunOutcome.PlayerOneWon || result.Outcome == MatchRunOutcome.PlayerTwoWon || result.Outcome == MatchRunOutcome.Draw)
                {
                    return 0;
                }
                return 1;
            }

            ConsolePlayerCommandSource consoleSource = new ConsolePlayerCommandSource();
            DelegatePlayerCommandSource cancellableConsoleSource = new DelegatePlayerCommandSource((observation, prompt, token) =>
            {
                Task<CommandSourceResult> read = Task.Run(() => consoleSource.GetCommandAsync(observation, prompt, token), token);
                return read.WaitAsync(token);
            }, consoleSource.ReceiveFeedback);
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
