using LinkTracker.Bot.Clients;
using LinkTracker.Bot.Handlers.CommandHandlers;
using LinkTracker.Shared;
using LinkTracker.Shared.ApiModels;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Telegram.Bot;
using Telegram.Bot.Requests;
using Telegram.Bot.Types;

namespace LinkTracker.Bot.UnitTests;

[TestFixture]
public class ListCommandHandlerTests
{
    private ITelegramBotClient _botClient;
    private IScrapperApiClient _scrapperApiClient;
    private ListCommandHandler _handler;

    [SetUp]
    public void SetUp()
    {
        _botClient = Substitute.For<ITelegramBotClient>();
        _scrapperApiClient = Substitute.For<IScrapperApiClient>();
        _handler = new ListCommandHandler(
            _botClient,
            _scrapperApiClient,
            NullLogger<ListCommandHandler>.Instance);
    }

    private Message CreateMessage(long chatId, long userId, string text)
    {
        return new Message { Text = text, Chat = new Chat { Id = chatId }, From = new User { Id = userId } };
    }

    [Test]
    public async Task ListCommand_UserHasActiveSubscriptions_ReturnsLinksList()
    {
        var chatId = 123L;
        var userId = 123L;
        var message = CreateMessage(chatId, userId, "/list");

        var links = new LinkResponse[]
        {
            new() { Id = 1, Url = "https://github.com/user/repo1", Tags = ["work", "important"] }, new() { Id = 2, Url = "https://stackoverflow.com/questions/12345", Tags = new List<string>() }, new() { Id = 3, Url = "https://github.com/user/repo2", Tags = ["personal"] }
        };

        _scrapperApiClient.GetLinksAsync(chatId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ListLinksResponse { Links = links, Size = links.Length }));

        await _handler.HandleAsync(message, CancellationToken.None);

        await _botClient.Received(1).SendRequest(
            Arg.Is<SendMessageRequest>(r =>
                r.ChatId.Identifier == chatId &&
                r.Text.Contains("Ваши отслеживаемые ссылки") &&
                r.Text.Contains("repo1") &&
                r.Text.Contains("stackoverflow") &&
                r.Text.Contains("repo2") &&
                r.Text.Contains("work") &&
                r.Text.Contains("important") &&
                r.Text.Contains("personal")));
    }

    [Test]
    public async Task ListCommand_UserHasNoActiveSubscriptions_ShowsEmptyMessage()
    {
        var chatId = 123L;
        var userId = 123L;
        var message = CreateMessage(chatId, userId, "/list");

        _scrapperApiClient.GetLinksAsync(chatId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ListLinksResponse { Links = [], Size = 0 }));

        await _handler.HandleAsync(message, CancellationToken.None);

        await _botClient.Received(1).SendRequest(
            Arg.Is<SendMessageRequest>(r =>
                r.ChatId.Identifier == chatId &&
                r.Text.Contains("нет отслеживаемых ссылок")));
    }

    [Test]
    public async Task ListCommand_WithTagFilter_ReturnsFilteredLinks()
    {
        var chatId = 123L;
        var userId = 123L;
        var message = CreateMessage(chatId, userId, "/list work");

        var links = new LinkResponse[]
        {
            new() { Id = 1, Url = "https://github.com/user/repo1", Tags = ["work", "important"] }, new() { Id = 2, Url = "https://stackoverflow.com/questions/12345", Tags = ["personal"] }, new() { Id = 3, Url = "https://github.com/user/repo2", Tags = ["work"] },
            new() { Id = 4, Url = "https://github.com/user/repo3", Tags = ["bug"] }
        };

        _scrapperApiClient.GetLinksAsync(chatId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ListLinksResponse { Links = links, Size = links.Length }));

        await _handler.HandleAsync(message, CancellationToken.None);

        await _botClient.Received(1).SendRequest(
            Arg.Is<SendMessageRequest>(r =>
                r.ChatId.Identifier == chatId &&
                r.Text.Contains("Ссылки с тегом \"work\"") &&
                r.Text.Contains("repo1") &&
                r.Text.Contains("repo2") &&
                !r.Text.Contains("personal") &&
                !r.Text.Contains("bug")));
    }
}