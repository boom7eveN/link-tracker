using LinkTracker.Bot.Clients;
using LinkTracker.Bot.DataAccess.Repositories.Interfaces;
using LinkTracker.Bot.Handlers.CommandHandlers;
using LinkTracker.Shared.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Telegram.Bot;
using Telegram.Bot.Requests;
using Telegram.Bot.Types;

namespace LinkTracker.Bot.UnitTests;

[TestFixture]
public class StartCommandHandlerTests
{
    private ITelegramBotClient _botClient;
    private IUserRepository _userRepository;
    private IScrapperApiClient _scrapperApiClient;
    private StartCommandHandler _handler;

    [SetUp]
    public void SetUp()
    {
        _botClient = Substitute.For<ITelegramBotClient>();
        _userRepository = Substitute.For<IUserRepository>();
        _scrapperApiClient = Substitute.For<IScrapperApiClient>();
        _handler = new StartCommandHandler(
            _botClient,
            _userRepository,
            _scrapperApiClient,
            NullLogger<StartCommandHandler>.Instance);
    }

    private Message CreateMessage(long chatId, long userId, string text)
    {
        return new Message { Text = text, Chat = new Chat { Id = chatId }, From = new User { Id = userId } };
    }

    [Test]
    public async Task StartCommand_ShouldReturnWelcomeMessage()
    {
        var chatId = 123L;
        var userId = 123L;
        var message = CreateMessage(chatId, userId, "/start");

        _userRepository.AddOrUpdateUserAsync(Arg.Any<ChatEntity>()).Returns(callInfo => callInfo.Arg<ChatEntity>());
        _scrapperApiClient.RegisterChatAsync(chatId, Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        await _handler.HandleAsync(message, CancellationToken.None);
        await _botClient.Received(1).SendRequest(
            Arg.Is<SendMessageRequest>(r =>
                r.ChatId.Identifier == chatId &&
                r.Text.Contains("Добро пожаловать")));

        await _userRepository.Received(1).AddOrUpdateUserAsync(Arg.Any<ChatEntity>());
        await _scrapperApiClient.Received(1).RegisterChatAsync(chatId, Arg.Any<CancellationToken>());
    }
}