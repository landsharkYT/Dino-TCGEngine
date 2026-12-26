using System.IO;
using System.Threading;
using System.Threading.Tasks;

public sealed class ConsolePlayerCommandSource : IPlayerCommandSource
{
    private readonly TextReader _input;
    private readonly TextWriter _output;

    public ConsolePlayerCommandSource() : this(Console.In, Console.Out)
    {
    }
    public ConsolePlayerCommandSource(TextReader input, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        _input = input;
        _output = output;
    }
    public async Task<CommandSourceResult> GetCommandAsync(string observation, string prompt, CancellationToken cancellationToken)
    {
        _output.Write(observation);
        _output.WriteLine(prompt);
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string? input = await _input.ReadLineAsync(cancellationToken);
            if (input == null)
            {
                return CommandSourceResult.EndOfInput();
            }
            if (input.Equals("quit", StringComparison.OrdinalIgnoreCase))
            {
                return CommandSourceResult.Quit();
            }
            if (!string.IsNullOrWhiteSpace(input))
            {
                return CommandSourceResult.FromCommand(input);
            }
            ReceiveFeedback("Enter a command.");
        }
    }
    public void ReceiveFeedback(string message)
    {
        _output.WriteLine(message);
    }
}
