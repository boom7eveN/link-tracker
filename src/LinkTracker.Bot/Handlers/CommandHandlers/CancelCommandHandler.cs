using LinkTracker.Bot.Services;
using Telegram.Bot;
using Telegram.Bot.Types;

namespace LinkTracker.Bot.Handlers.CommandHandlers;

public class CancelCommandHandler(
    ITelegramBotClient botClient,
    UserStateMachine stateMachine,
    ILogger<CancelCommandHandler> logger) : ICommandHandler
{
    public string Command => "/cancel";
    public string Description => "Отменить текущую операцию";

    public bool CanHandle(string command) => command.Equals(Command, StringComparison.OrdinalIgnoreCase);

    public async Task HandleAsync(Message message, CancellationToken cancellationToken)
    {
        var userId = message.From?.Id ?? 0;
        var chatId = message.Chat.Id;

        var state = stateMachine.GetState(userId);

        if (state == null || state.CurrentState == UserStateType.None)
        {
            await botClient.SendMessage(
                chatId: chatId,
                text: "Нет активной операции для отмены.",
                cancellationToken: cancellationToken);
            return;
        }

        stateMachine.ResetState(userId);

        await botClient.SendMessage(
            chatId: chatId,
            text: "Текущая операция отменена.",
            cancellationToken: cancellationToken);

        logger.LogInformation("User {UserId} cancelled operation", userId);
    }
}