using LinkTracker.Bot.Clients;
using LinkTracker.Bot.Exceptions;
using LinkTracker.Shared;
using LinkTracker.Shared.ApiModels;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace LinkTracker.Bot.Handlers.CommandHandlers;

public class ListCommandHandler(
    ITelegramBotClient botClient,
    IScrapperApiClient scrapperApiClient,
    ILogger<ListCommandHandler> logger) : ICommandHandler
{
    public string Command => "/list";
    public string Description => "Показать список отслеживаемых ссылок";

    public bool CanHandle(string command) => command.Equals(Command, StringComparison.OrdinalIgnoreCase);

    public async Task HandleAsync(Message message, CancellationToken cancellationToken)
    {
        var userId = message.From?.Id ?? 0;
        var chatId = message.Chat.Id;
        var messageParts = message.Text?.Split(' ', StringSplitOptions.RemoveEmptyEntries) ?? [];

        var filterTag = messageParts.Length > 1 ? messageParts[1] : null;

        try
        {
            var response = await scrapperApiClient.GetLinksAsync(chatId, cancellationToken);

            if (response.Links.Length == 0)
            {
                await botClient.SendMessage(
                    chatId: chatId,
                    text: "У вас пока нет отслеживаемых ссылок.\nИспользуйте /track, чтобы добавить первую ссылку.",
                    parseMode: ParseMode.Html,
                    cancellationToken: cancellationToken);
                return;
            }

            var links = response.Links.ToList();

            if (!string.IsNullOrEmpty(filterTag))
            {
                links = new List<LinkResponse>(links.Where(l => l.Tags.Contains(filterTag, StringComparer.OrdinalIgnoreCase)));

                if (links.Count == 0)
                {
                    await botClient.SendMessage(
                        chatId: chatId,
                        text: $"Ссылок с тегом \"{filterTag}\" не найдено.",
                        cancellationToken: cancellationToken);
                    return;
                }
            }

            var messageText = BuildLinksMessage(links.ToArray(), filterTag);

            await botClient.SendMessage(
                chatId: chatId,
                text: messageText,
                parseMode: ParseMode.Html,
                cancellationToken: cancellationToken);

            logger.LogInformation("User {UserId} requested links list with filter {FilterTag}",
                userId, filterTag ?? "none");
        }
        catch (ScrapperApiException ex) when (ex.IsChatNotFound())
        {
            logger.LogWarning("Unregistered user {UserId} attempted to list links. ChatId: {ChatId}",
                userId, chatId);

            await botClient.SendMessage(
                chatId: chatId,
                text: "Вы не зарегистрированы в системе. Пожалуйста, используйте /start для регистрации.",
                parseMode: ParseMode.Html,
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting links for user {UserId}", userId);
            await botClient.SendMessage(
                chatId: chatId,
                text: "Не удалось получить список ссылок. Попробуйте позже.",
                cancellationToken: cancellationToken);
        }
    }

    private static string BuildLinksMessage(LinkResponse[] links, string? filterTag)
    {
        var header = filterTag == null
            ? "Ваши отслеживаемые ссылки:\n\n"
            : $"Ссылки с тегом \"{filterTag}\":\n\n";

        var linksText = string.Join("\n\n", links.Select((link, index) =>
        {
            var tags = link.Tags.Any()
                ? $"Теги: {string.Join(", ", link.Tags)}"
                : "Без тегов";

            return $"{index + 1}. <a href=\"{link.Url}\">{link.Url}</a>\n{tags}";
        }));

        return header + linksText;
    }
}