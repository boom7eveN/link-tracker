using Telegram.Bot.Types;

namespace LinkTracker.Bot.Services;

public interface ITelegramBotService
{
    Task StartAsync(CancellationToken cancellationToken);
    Task StopAsync(CancellationToken cancellationToken);
    Task HandleUpdateAsync(Update update);
}