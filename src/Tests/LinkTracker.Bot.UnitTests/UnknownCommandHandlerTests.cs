using LinkTracker.Bot.Handlers.CommandHandlers;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Telegram.Bot;
using Telegram.Bot.Requests;
using Telegram.Bot.Types;

namespace LinkTracker.Bot.UnitTests;

[TestFixture]
public class UnknownCommandHandlerTests
{
    private ITelegramBotClient _botClient;
    private UnknownCommandHandler _handler;

    [SetUp]
    public void SetUp()
    {
        _botClient = Substitute.For<ITelegramBotClient>();
        _handler = new UnknownCommandHandler(
            _botClient,
            NullLogger<UnknownCommandHandler>.Instance);
    }

    private Message CreateMessage(long userId, string text)
    {
        return new Message { Text = text, Chat = new Chat { Id = userId }, From = new User { Id = userId } };
    }

    [Test]
    public async Task UnknownCommand_ShouldReturnErrorMessage()
    {
        var userId = 123L;
        var message = CreateMessage(userId, "valakaskek");

        await _handler.HandleAsync(message, CancellationToken.None);

        await _botClient.Received(1).SendRequest(
            Arg.Is<SendMessageRequest>(r =>
                r.ChatId.Identifier == userId &&
                r.Text.Contains("Неизвестная команда")));
    }
}