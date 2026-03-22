using LinkTracker.Bot.Handlers.CommandHandlers;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Telegram.Bot;
using Telegram.Bot.Requests;
using Telegram.Bot.Types;

namespace LinkTracker.Bot.UnitTests;

[TestFixture]
public class HelpCommandHandlerTests
{
    private ITelegramBotClient _botClient;
    private HelpCommandHandler _handler;

    [SetUp]
    public void SetUp()
    {
        _botClient = Substitute.For<ITelegramBotClient>();
        _handler = new HelpCommandHandler(
            _botClient,
            NullLogger<HelpCommandHandler>.Instance);
    }

    private Message CreateMessage(long userId, string text)
    {
        return new Message { Text = text, Chat = new Chat { Id = userId }, From = new User { Id = userId } };
    }

    [Test]
    public async Task HelpCommand_ShouldReturnCommandsList()
    {
        var userId = 123L;
        var message = CreateMessage(userId, "/help");

        await _handler.HandleAsync(message, CancellationToken.None);

        await _botClient.Received(1).SendRequest(
            Arg.Is<SendMessageRequest>(r =>
                r.ChatId.Identifier == userId &&
                r.Text.Contains("/start") &&
                r.Text.Contains("/help")));
    }
}