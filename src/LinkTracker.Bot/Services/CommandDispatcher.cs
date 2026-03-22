using LinkTracker.Bot.Handlers.CommandHandlers;

namespace LinkTracker.Bot.Services;

public class CommandDispatcher(
    IEnumerable<ICommandHandler> handlers,
    ILogger<CommandDispatcher> logger)
{
    public ICommandHandler? GetHandler(string command)
    {
        var handler = handlers.FirstOrDefault(h => h.CanHandle(command));

        if (handler != null)
        {
            logger.LogDebug("Found handler for command {@DispatchDetails}",
                new
                {
                    Command = command,
                    HandlerType = handler.GetType().Name,
                    HandlerCommand = handler.Command,
                    HandlerDescription = handler.Description,
                    AvailableHandlers = handlers.Count(),
                    FoundAt = DateTime.UtcNow
                });
        }
        else
        {
            logger.LogDebug("No specific handler found for command, using unknown handler {@DispatchDetails}",
                new
                {
                    Command = command,
                    AvailableHandlers =
                        handlers.Select(h =>
                            new { Type = h.GetType().Name, h.Command, h.Description }).ToList(),
                    UsingUnknownHandler = true,
                    Timestamp = DateTime.UtcNow
                });
            handler = handlers.LastOrDefault(h => h is UnknownCommandHandler);
        }

        return handler;
    }
}