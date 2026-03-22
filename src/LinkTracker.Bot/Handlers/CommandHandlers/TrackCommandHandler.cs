using LinkTracker.Bot.Clients;
using LinkTracker.Bot.Exceptions;
using LinkTracker.Bot.Services;
using LinkTracker.Shared;
using LinkTracker.Shared.ApiModels;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace LinkTracker.Bot.Handlers.CommandHandlers;

public class TrackCommandHandler(
    ITelegramBotClient botClient,
    IScrapperApiClient scrapperApiClient,
    UserStateMachine stateMachine,
    ILogger<TrackCommandHandler> logger)
    : ICommandHandler
{
    public string Command => "/track";
    public string Description => "Начать отслеживание ссылки";

    public bool CanHandle(string command) => command.Equals(Command, StringComparison.OrdinalIgnoreCase);

    public async Task HandleAsync(Message message, CancellationToken cancellationToken)
    {
        var userId = message.From?.Id ?? 0;
        var chatId = message.Chat.Id;

        stateMachine.SetState(userId, UserStateType.AwaitingLinkForTrack);

        await botClient.SendMessage(
            chatId: chatId,
            text: "Отправьте ссылку, которую хотите отслеживать (или /cancel для отмены):",
            parseMode: ParseMode.Html,
            cancellationToken: cancellationToken);

        logger.LogInformation("User {UserId} started track flow", userId);
    }

    public async Task HandleTrackFlowAsync(Message message, CancellationToken cancellationToken)
    {
        var userId = message.From?.Id ?? 0;
        var chatId = message.Chat.Id;
        var messageText = message.Text ?? string.Empty;

        var state = stateMachine.GetState(userId);
        if (state == null)
        {
            await botClient.SendMessage(
                chatId: chatId,
                text: "Время ожидания истекло. Начните заново с /track",
                cancellationToken: cancellationToken);
            return;
        }

        switch (state.CurrentState)
        {
            case UserStateType.AwaitingLinkForTrack:
                await ProcessLinkAsync(userId, chatId, messageText, cancellationToken);
                break;

            case UserStateType.AwaitingTagsForTrack:
                await ProcessTagsAsync(userId, chatId, messageText, cancellationToken);
                break;
        }
    }

    private async Task ProcessLinkAsync(long userId, long chatId, string link, CancellationToken cancellationToken)
    {
        if (!Uri.IsWellFormedUriString(link, UriKind.Absolute) ||
            (!link.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
             !link.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
        {
            await botClient.SendMessage(
                chatId: chatId,
                text: "Пожалуйста, отправьте корректную ссылку (начинающуюся с http:// или https://)",
                cancellationToken: cancellationToken);

            return;
        }

        stateMachine.SetState(userId, UserStateType.AwaitingTagsForTrack, link);

        await botClient.SendMessage(
            chatId: chatId,
            text: "Введите теги через запятую или отправьте /skip, чтобы пропустить:\n" +
                  "Пример: работа, баг, документация",
            cancellationToken: cancellationToken);
    }

    private async Task ProcessTagsAsync(long userId, long chatId, string tagsInput, CancellationToken cancellationToken)
    {
        var state = stateMachine.GetState(userId);
        if (state?.PendingLink == null)
        {
            stateMachine.ResetState(userId);
            await botClient.SendMessage(
                chatId: chatId,
                text: "Произошла ошибка. Начните заново с /track",
                cancellationToken: cancellationToken);
            return;
        }

        List<string> tags = new List<string>();

        if (!tagsInput.Equals("/skip", StringComparison.OrdinalIgnoreCase))
        {
            tags = new List<string>(tagsInput.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(t => t.Trim())
                .Where(t => !string.IsNullOrEmpty(t))
                .ToArray());
        }

        try
        {
            var request = new AddLinkRequest { Link = state.PendingLink, Tags = tags, Filters = [] };

            var response = await scrapperApiClient.AddLinkAsync(chatId, request, cancellationToken);

            var tagsText = response.Tags.Any() ? $" с тегами: {string.Join(", ", response.Tags)}" : " без тегов";

            await botClient.SendMessage(
                chatId: chatId,
                text: $"Ссылка успешно добавлена для отслеживания{tagsText}:\n{response.Url}",
                parseMode: ParseMode.Html,
                cancellationToken: cancellationToken);

            logger.LogInformation("User {UserId} added link {Link} with tags {@Tags}",
                userId, response.Url, response.Tags);
        }
        catch (ScrapperApiException ex) when (ex.IsChatNotFound())
        {
            logger.LogWarning("Unregistered user {UserId} attempted to add link. ChatId: {ChatId}",
                userId, chatId);

            await botClient.SendMessage(
                chatId: chatId,
                text: "Вы не зарегистрированы в системе. Пожалуйста, используйте /start для регистрации.",
                parseMode: ParseMode.Html,
                cancellationToken: cancellationToken);

            stateMachine.ResetState(userId);
        }
        catch (ScrapperApiException ex) when (ex.IsLinkAlreadyTracked())
        {
            logger.LogInformation("User {UserId} attempted to add already tracked link: {Link}",
                userId, state.PendingLink);

            await botClient.SendMessage(
                chatId: chatId,
                text: "Эта ссылка уже отслеживается вами.",
                cancellationToken: cancellationToken);

            stateMachine.ResetState(userId);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error adding link for user {UserId}", userId);
            await botClient.SendMessage(
                chatId: chatId,
                text: "Не удалось добавить ссылку. Попробуйте позже.",
                cancellationToken: cancellationToken);
        }
        finally
        {
            stateMachine.ResetState(userId);
        }
    }
}