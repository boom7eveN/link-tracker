using Telegram.Bot.Types;

namespace LinkTracker.Bot.Handlers.CommandHandlers;

public interface ICommandHandler
{
    bool CanHandle(string command);
    Task HandleAsync(Message message, CancellationToken cancellationToken);
    string Command { get; }
    string Description { get; }
}