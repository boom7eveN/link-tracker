using LinkTracker.Bot.Clients;
using LinkTracker.Bot.DataAccess.Repositories.Interfaces;
using LinkTracker.Bot.Exceptions;
using LinkTracker.Shared.Entities;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace LinkTracker.Bot.Handlers.CommandHandlers;

public class StartCommandHandler(
    ITelegramBotClient botClient,
    IUserRepository userRepository,
    IScrapperApiClient scrapperApiClient,
    ILogger<StartCommandHandler> logger) : ICommandHandler
{
    public string Command => "/start";
    public string Description => "Начало работы с ботом";

    public bool CanHandle(string command) => command.Equals(Command, StringComparison.OrdinalIgnoreCase);

    public async Task HandleAsync(Message message, CancellationToken cancellationToken)
    {
        var userId = message.From?.Id ?? 0;
        var username = message.From?.Username;
        var firstName = message.From?.FirstName;
        var lastName = message.From?.LastName;
        var chatId = message.Chat.Id;

        var chatEntity = new ChatEntity
        {
            Id = userId,
            Username = username,
            FirstName = firstName ?? string.Empty,
            LastName = lastName,
        };

        await userRepository.AddOrUpdateUserAsync(chatEntity);

        try
        {
            await scrapperApiClient.RegisterChatAsync(chatId, cancellationToken);

            logger.LogInformation("Chat {ChatId} registered in Scrapper service", chatId);
            const string welcomeMessage = "Добро пожаловать в LinkTracker";

            await botClient.SendMessage(
                chatId: chatId,
                text: welcomeMessage,
                parseMode: ParseMode.Html,
                cancellationToken: cancellationToken);

            logger.LogInformation("Successfully processed {Command} for user {@UserResult}",
                Command,
                new
                {
                    UserId = userId,
                    Username = username,
                    ChatId = chatId,
                    MessageSent = welcomeMessage,
                    CompletedAt = DateTime.UtcNow
                });
        }
        catch (ScrapperApiException ex) when (ex.StatusCode == System.Net.HttpStatusCode.Conflict)
        {
            logger.LogInformation("Chat {ChatId} already registered in scrapper service", chatId);

            const string alreadyRegisteredMessage = "Вы уже зарегистрированы в системе.";

            await botClient.SendMessage(
                chatId: chatId,
                text: alreadyRegisteredMessage,
                parseMode: ParseMode.Html,
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected error in StartCommand. UserId: {UserId}, ChatId: {ChatId}",
                userId, chatId);

            await botClient.SendMessage(
                chatId: chatId,
                text: "Произошла непредвиденная ошибка. Попробуйте позже.",
                cancellationToken: cancellationToken);
        }
    }
}