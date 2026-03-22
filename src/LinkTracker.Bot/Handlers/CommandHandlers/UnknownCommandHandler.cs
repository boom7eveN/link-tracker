using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace LinkTracker.Bot.Handlers.CommandHandlers;

public class UnknownCommandHandler(
    ITelegramBotClient botClient,
    ILogger<UnknownCommandHandler> logger) : ICommandHandler
{
    public string Command => "/unknown";
    public string Description => "Обработчик неизвестных команд";

    public bool CanHandle(string command) => true;

    public async Task HandleAsync(Message message, CancellationToken cancellationToken)
    {
        var userId = message.From?.Id ?? 0;
        var username = message.From?.Username;
        var commandText = message.Text ?? "unknown";
        var chatId = message.Chat.Id;

        const string errorMessage = "Неизвестная команда.\n\n";

        await botClient.SendMessage(
            chatId: chatId,
            text: errorMessage,
            parseMode: ParseMode.Html,
            cancellationToken: cancellationToken);

        logger.LogInformation("Successfully sent error response for unknown command to user {@UserResponse}",
            new
            {
                UserId = userId,
                Username = username,
                ChatId = chatId,
                OriginalCommand = commandText,
                ResponseSent = errorMessage,
                SentAt = DateTime.UtcNow
            });
    }
}