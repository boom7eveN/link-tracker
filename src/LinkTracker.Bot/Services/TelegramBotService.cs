using LinkTracker.Bot.Handlers.CommandHandlers;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace LinkTracker.Bot.Services;

public class TelegramBotService(
    ITelegramBotClient botClient,
    IServiceScopeFactory serviceScopeFactory,
    ILogger<TelegramBotService> logger)
    : ITelegramBotService
{
    private CancellationTokenSource? _cancellationTokenSource;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        _cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        logger.LogInformation("Starting Telegram bot");

        await SetupBotCommandsAsync(_cancellationTokenSource.Token);

        var receiverOptions = new ReceiverOptions { AllowedUpdates = [UpdateType.Message] };

        botClient.StartReceiving(
            updateHandler: HandleUpdateAsync,
            errorHandler: HandlePollingErrorAsync,
            receiverOptions: receiverOptions,
            cancellationToken: _cancellationTokenSource.Token
        );

        logger.LogInformation("Bot started successfully");
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("Stopping Telegram bot...");

        if (_cancellationTokenSource != null)
        {
            await _cancellationTokenSource.CancelAsync();
        }

        logger.LogInformation("Bot stopped");
    }

    private async Task SetupBotCommandsAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = serviceScopeFactory.CreateScope();
            var commandHandlers = scope.ServiceProvider.GetRequiredService<IEnumerable<ICommandHandler>>();

            var commands = commandHandlers
                .Where(h => h.Command != "/unknown" && h.Command != "/cancel")
                .Select(h =>
                    new BotCommand { Command = h.Command.TrimStart('/'), Description = h.Description })
                .ToArray();

            await botClient.SetMyCommands(commands, cancellationToken: cancellationToken);

            logger.LogInformation("Bot commands configured successfully. Commands: {Commands}",
                string.Join(", ", commands.Select(c => $"/{c.Command}")));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to setup bot commands");
        }
    }

    private async Task HandleUpdateAsync(ITelegramBotClient telegramBotClient, Update update,
        CancellationToken cancellationToken)
    {
        if (update.Message is not { } message)
        {
            return;
        }

        if (message.Text is not { } messageText)
        {
            return;
        }

        var chatId = message.Chat.Id;
        var userId = message.From?.Id ?? 0;

        logger.LogInformation("Received message {@MessageDetails}", new
        {
            UserId = userId,
            message.From?.Username,
            ChatId = chatId,
            MessageText = messageText,
            message.MessageId,
            Timestamp = DateTime.UtcNow
        });
        
        using var scope = serviceScopeFactory.CreateScope();
        
        var commandDispatcher = scope.ServiceProvider.GetRequiredService<CommandDispatcher>();
        var commandHandlers = scope.ServiceProvider.GetRequiredService<IEnumerable<ICommandHandler>>();
        var stateMachine = scope.ServiceProvider.GetRequiredService<UserStateMachine>();

        try
        {
            var currentState = stateMachine.GetState(userId);

            if (currentState != null && currentState.CurrentState != UserStateType.None)
            {
                if (messageText.Equals("/cancel", StringComparison.OrdinalIgnoreCase))
                {
                    var cancelHandler = commandHandlers.FirstOrDefault(h => h is CancelCommandHandler);
                    if (cancelHandler != null)
                    {
                        await cancelHandler.HandleAsync(message, cancellationToken);
                        return;
                    }
                }

                if (!messageText.StartsWith('/') || messageText.Equals("/skip", StringComparison.OrdinalIgnoreCase))
                {
                    switch (currentState.CurrentState)
                    {
                        case UserStateType.AwaitingLinkForTrack:
                        case UserStateType.AwaitingTagsForTrack:
                            var trackHandler = commandHandlers.OfType<TrackCommandHandler>().FirstOrDefault();
                            if (trackHandler != null)
                            {
                                await trackHandler.HandleTrackFlowAsync(message, cancellationToken);
                                return;
                            }

                            break;

                        case UserStateType.AwaitingLinkForUntrack:
                            var untrackHandler = commandHandlers.OfType<UntrackCommandHandler>().FirstOrDefault();
                            if (untrackHandler != null)
                            {
                                await untrackHandler.HandleUntrackFlowAsync(message, cancellationToken);
                                return;
                            }

                            break;
                    }
                }
                else
                {
                    stateMachine.ResetState(userId);
                    logger.LogInformation("User {UserId} interrupted flow with command {Command}",
                        userId, messageText);
                }
            }

            if (messageText.StartsWith('/'))
            {
                var command = messageText.Split(' ')[0];
                var handler = commandDispatcher.GetHandler(command);

                if (handler != null)
                {
                    logger.LogDebug("Dispatching command {Command} to handler {HandlerType}",
                        command, handler.GetType().Name);

                    await handler.HandleAsync(message, cancellationToken);
                }
            }
            else
            {
                var unknownHandler = commandHandlers.FirstOrDefault(h => h is UnknownCommandHandler);
                if (unknownHandler != null)
                {
                    await unknownHandler.HandleAsync(message, cancellationToken);
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error handling message from user {UserId}", userId);

            await telegramBotClient.SendMessage(
                chatId: chatId,
                text: "Произошла внутренняя ошибка. Пожалуйста, попробуйте позже.",
                cancellationToken: cancellationToken);
        }
    }

    private Task HandlePollingErrorAsync(ITelegramBotClient telegramBotClient, Exception exception,
        CancellationToken cancellationToken)
    {
        logger.LogError(exception, "Polling error occurred");
        return Task.CompletedTask;
    }

    public async Task HandleUpdateAsync(Update update)
    {
        await HandleUpdateAsync(botClient, update, CancellationToken.None);
    }
}