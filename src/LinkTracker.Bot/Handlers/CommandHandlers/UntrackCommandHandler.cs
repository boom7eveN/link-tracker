using LinkTracker.Bot.Clients;
using LinkTracker.Bot.Exceptions;
using LinkTracker.Bot.Services;
using LinkTracker.Shared;
using LinkTracker.Shared.ApiModels;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace LinkTracker.Bot.Handlers.CommandHandlers;

public class UntrackCommandHandler(
    ITelegramBotClient botClient,
    IScrapperApiClient scrapperApiClient,
    UserStateMachine stateMachine,
    ILogger<UntrackCommandHandler> logger)
    : ICommandHandler
{
    public string Command => "/untrack";
    public string Description => "Прекратить отслеживание ссылки";

    public bool CanHandle(string command) => command.Equals(Command, StringComparison.OrdinalIgnoreCase);

    public async Task HandleAsync(Message message, CancellationToken cancellationToken)
    {
        var userId = message.From?.Id ?? 0;
        var chatId = message.Chat.Id;

        stateMachine.SetState(userId, UserStateType.AwaitingLinkForUntrack);

        await botClient.SendMessage(
            chatId: chatId,
            text: "Отправьте ссылку, которую хотите перестать отслеживать (или /cancel для отмены):",
            parseMode: ParseMode.Html,
            cancellationToken: cancellationToken);

        logger.LogInformation("User {UserId} started untrack flow", userId);
    }

    public async Task HandleUntrackFlowAsync(Message message, CancellationToken cancellationToken)
    {
        var userId = message.From?.Id ?? 0;
        var chatId = message.Chat.Id;
        var link = message.Text ?? string.Empty;

        var state = stateMachine.GetState(userId);
        if (state == null)
        {
            await botClient.SendMessage(
                chatId: chatId,
                text: "Время ожидания истекло. Начните заново с /untrack",
                cancellationToken: cancellationToken);
            return;
        }

        if (!Uri.IsWellFormedUriString(link, UriKind.Absolute))
        {
            await botClient.SendMessage(
                chatId: chatId,
                text: "Пожалуйста, отправьте корректную ссылку (начинающуюся с http:// или https://)",
                cancellationToken: cancellationToken);
            return;
        }

        try
        {
            var request = new RemoveLinkRequest { Link = link };
            var response = await scrapperApiClient.RemoveLinkAsync(chatId, request, cancellationToken);

            await botClient.SendMessage(
                chatId: chatId,
                text: $"Отслеживание ссылки прекращено:\n{response.Url}",
                parseMode: ParseMode.Html,
                cancellationToken: cancellationToken);

            logger.LogInformation("User {UserId} removed link {Link}", userId, response.Url);
        }
        catch (ScrapperApiException ex) when (ex.IsChatNotFound())
        {
            logger.LogWarning("Unregistered user {UserId} attempted to remove link. ChatId: {ChatId}",
                userId, chatId);

            await botClient.SendMessage(
                chatId: chatId,
                text: "Вы не зарегистрированы в системе. Пожалуйста, используйте /start для регистрации.",
                parseMode: ParseMode.Html,
                cancellationToken: cancellationToken);
        }
        catch (ScrapperApiException ex) when (ex.IsLinkNotFound())
        {
            logger.LogInformation("User {UserId} attempted to remove non-existent link: {Link}",
                userId, link);

            await botClient.SendMessage(
                chatId: chatId,
                text: "Ссылка не найдена в вашем списке отслеживания.",
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error removing link for user {UserId}", userId);
            await botClient.SendMessage(
                chatId: chatId,
                text: "Не удалось удалить ссылку. Попробуйте позже.",
                cancellationToken: cancellationToken);
        }
        finally
        {
            stateMachine.ResetState(userId);
        }
    }
}