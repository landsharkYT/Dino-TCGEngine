using System.Threading;
using System.Threading.Tasks;

public interface IPlayerCommandSource
{
    Task<CommandSourceResult> GetCommandAsync(string observation, string prompt, CancellationToken cancellationToken);
    void ReceiveFeedback(string message);
}
