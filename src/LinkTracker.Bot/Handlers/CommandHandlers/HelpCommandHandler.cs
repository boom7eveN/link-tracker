namespace LinkTracker.Bot.Handlers.CommandHandlers;

using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

public class HelpCommandHandler(
    ITelegramBotClient botClient,
    ILogger<HelpCommandHandler> logger) : ICommandHandler
{
    public string Command => "/help";
    public string Description => "Показать список доступных команд";

    public bool CanHandle(string command) => command.Equals(Command, StringComparison.OrdinalIgnoreCase);

    public async Task HandleAsync(Message message, CancellationToken cancellationToken)
    {
        var userId = message.From?.Id ?? 0;
        var chatId = message.Chat.Id;


        var helpMessage = BuildHelpMessage();

        await botClient.SendMessage(
            chatId: message.Chat.Id,
            text: helpMessage,
            parseMode: ParseMode.Html,
            cancellationToken: cancellationToken);

        logger.LogInformation("Successfully sent help message. {@ResponseDetails}",
            new
            {
                UserId = userId,
                Command,
                ChatId = chatId,
                MessageLength = helpMessage.Length,
                SentAt = DateTime.UtcNow,
                ProcessingTimeMs = (DateTime.UtcNow - message.Date.ToUniversalTime()).TotalMilliseconds
            });
    }

    private static string BuildHelpMessage()
    {
        return "📋 Доступные команды:\n\n" +
               "• /start - Начало работы с ботом\n" +
               "• /track - Начать отслеживание ссылки (с возможностью добавить теги)\n" +
               "• /untrack - Прекратить отслеживание ссылки\n" +
               "• /list - Показать все отслеживаемые ссылки\n" +
               "• /list (тег) - Показать ссылки с указанным тегом\n" +
               "• /cancel - Отменить текущую операцию\n" +
               "• /help - Показать список доступных команд\n\n";
    }
}