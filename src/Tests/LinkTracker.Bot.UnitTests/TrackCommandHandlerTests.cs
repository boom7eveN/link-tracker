using LinkTracker.Bot.Clients;
using LinkTracker.Bot.Exceptions;
using LinkTracker.Bot.Handlers.CommandHandlers;
using LinkTracker.Bot.Services;
using LinkTracker.Shared;
using LinkTracker.Shared.ApiModels;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Telegram.Bot;
using Telegram.Bot.Requests;
using Telegram.Bot.Types;

namespace LinkTracker.Bot.UnitTests;

[TestFixture]
public class TrackCommandHandlerTests
{
    private ITelegramBotClient _botClient;
    private IScrapperApiClient _scrapperApiClient;
    private UserStateMachine _stateMachine;
    private TrackCommandHandler _handler;

    [SetUp]
    public void SetUp()
    {
        _botClient = Substitute.For<ITelegramBotClient>();
        _scrapperApiClient = Substitute.For<IScrapperApiClient>();
        _stateMachine = new UserStateMachine();
        _handler = new TrackCommandHandler(
            _botClient,
            _scrapperApiClient,
            _stateMachine,
            NullLogger<TrackCommandHandler>.Instance);
    }

    private Message CreateMessage(long chatId, long userId, string text)
    {
        return new Message { Text = text, Chat = new Chat { Id = chatId }, From = new User { Id = userId } };
    }

    [Test]
    public async Task TrackFlow_InvalidLink_ShowsErrorMessage()
    {
        var chatId = 123L;
        var userId = 123L;
        var invalidLink = "tbank://github.com/user/repo";
        var message = CreateMessage(chatId, userId, invalidLink);

        _stateMachine.SetState(userId, UserStateType.AwaitingLinkForTrack);

        await _handler.HandleTrackFlowAsync(message, CancellationToken.None);

        var state = _stateMachine.GetState(userId);
        Assert.That(state!.CurrentState, Is.EqualTo(UserStateType.AwaitingLinkForTrack));

        await _botClient.Received(1).SendRequest(
            Arg.Is<SendMessageRequest>(r =>
                r.ChatId.Identifier == chatId &&
                r.Text.Contains("корректную ссылку")));
    }

    [Test]
    public async Task TrackFlow_ValidTags_SavesLinkToRepository()
    {
        var chatId = 123L;
        var userId = 123L;
        var link = "https://github.com/user/repo";
        var tags = "work, zzz";
        var message = CreateMessage(chatId, userId, tags);

        _stateMachine.SetState(userId, UserStateType.AwaitingTagsForTrack, link);

        var expectedResponse = new LinkResponse { Id = 1, Url = link, Tags = ["work", "bug", "documentation"] };

        _scrapperApiClient.AddLinkAsync(chatId, Arg.Any<AddLinkRequest>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(expectedResponse));

        await _handler.HandleTrackFlowAsync(message, CancellationToken.None);

        await _scrapperApiClient.Received(1).AddLinkAsync(
            chatId,
            Arg.Is<AddLinkRequest>(r =>
                r.Link == link &&
                r.Tags.SequenceEqual(new List<string> { "work", "zzz" })),
            Arg.Any<CancellationToken>());

        await _botClient.Received(1).SendRequest(
            Arg.Is<SendMessageRequest>(r =>
                r.ChatId.Identifier == chatId &&
                r.Text.Contains("успешно добавлена") &&
                r.Text.Contains(link)));

        var state = _stateMachine.GetState(userId);
        Assert.That(state, Is.Null);
    }

    [Test]
    public async Task TrackFlow_AlreadyTrackedLink_ShowsErrorMessage()
    {
        var chatId = 123L;
        var userId = 123L;
        var link = "https://github.com/user/repo";
        var tags = "work, bug";
        var message = CreateMessage(chatId, userId, tags);

        _stateMachine.SetState(userId, UserStateType.AwaitingTagsForTrack, link);

        var apiException = new ScrapperApiException(
            System.Net.HttpStatusCode.Conflict,
            "Link already tracked"
        );

        _scrapperApiClient.AddLinkAsync(chatId, Arg.Any<AddLinkRequest>(),
                Arg.Any<CancellationToken>())
            .Throws(apiException);

        await _handler.HandleTrackFlowAsync(message, CancellationToken.None);

        await _botClient.Received(1).SendRequest(
            Arg.Is<SendMessageRequest>(r =>
                r.ChatId.Identifier == chatId &&
                r.Text.Contains("уже отслеживается")));

        var state = _stateMachine.GetState(userId);
        Assert.That(state, Is.Null);
    }
}