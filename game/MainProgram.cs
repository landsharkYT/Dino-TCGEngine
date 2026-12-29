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
                string firstAgentPath = args[4];
                string secondAgentPath = args[5];
                HeadlessMatchHost? host = null;
                CancellationToken token = cancellationTokenSource.Token;

                while (true)
                {
                    MatchRunResult result;
                    try
                    {
                        await using ProcessAgentActionSource firstAgent = new ProcessAgentActionSource(firstAgentPath);
                        await using ProcessAgentActionSource secondAgent = new ProcessAgentActionSource(secondAgentPath);

                        if (host == null)
                        {
                            host = new HeadlessMatchHost(firstAgent, secondAgent);
                            result = await host.RunFromFilesAsync(args[1], args[2], args[3], mappingsPath, token);
                        }
                        else
                        {
                            result = await host.ResumeAgentsAsync(firstAgent, secondAgent, token);
                        }
                    }
                    catch (Exception exception)
                    {
                        result = new MatchRunResult(MatchRunOutcome.Failed, $"Agent process failed: {exception.Message}");
                    }

                    if (token.IsCancellationRequested)
                    {
                        return 130;
                    }
                    if (result.Outcome == MatchRunOutcome.PlayerOneWon || result.Outcome == MatchRunOutcome.PlayerTwoWon || result.Outcome == MatchRunOutcome.Draw)
                    {
                        Console.WriteLine(JsonSerializer.Serialize(result, AgentProtocolJson.CreateOptions()));
                        return 0;
                    }
                    if (host == null || !host.CanResumeAgents())
                    {
                        Console.WriteLine(JsonSerializer.Serialize(result, AgentProtocolJson.CreateOptions()));
                        return 1;
                    }

                    Console.Error.WriteLine($"Match paused: {result.Outcome}. {result.Detail}");
                    Console.Error.WriteLine("Fix the agent scripts, then press Enter to restart them.");
                    Console.Error.WriteLine($"Player 1 executable [{firstAgentPath}]:");

                    string? firstInput;
                    string? secondInput;
                    try
                    {
                        firstInput = await ReadAgentExecutableAsync(token);
                        if (firstInput == null || firstInput.Equals("quit", StringComparison.OrdinalIgnoreCase))
                        {
                            Console.WriteLine(JsonSerializer.Serialize(result, AgentProtocolJson.CreateOptions()));
                            return 1;
                        }

                        Console.Error.WriteLine($"Player 2 executable [{secondAgentPath}]:");
                        secondInput = await ReadAgentExecutableAsync(token);
                        if (secondInput == null || secondInput.Equals("quit", StringComparison.OrdinalIgnoreCase))
                        {
                            Console.WriteLine(JsonSerializer.Serialize(result, AgentProtocolJson.CreateOptions()));
                            return 1;
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        return 130;
                    }

                    if (!string.IsNullOrWhiteSpace(firstInput))
                    {
                        firstAgentPath = firstInput.Trim();
                    }
                    if (!string.IsNullOrWhiteSpace(secondInput))
                    {
                        secondAgentPath = secondInput.Trim();
                    }
                }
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
    private static Task<string?> ReadAgentExecutableAsync(CancellationToken cancellationToken)
    {
        Task<string?> read = Task.Run(() => Console.In.ReadLine(), cancellationToken);
        return read.WaitAsync(cancellationToken);
    }
}
