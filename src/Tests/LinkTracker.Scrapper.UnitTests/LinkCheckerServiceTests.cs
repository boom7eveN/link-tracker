using LinkTracker.Scrapper.Clients.Abstractions;
using LinkTracker.Scrapper.Repositories.Interfaces;
using LinkTracker.Scrapper.Services;
using LinkTracker.Shared.ApiModels;
using LinkTracker.Shared.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace LinkTracker.Scrapper.UnitTests;

[TestFixture]
public class LinkCheckerServiceTests
{
    private ILinkRepository _repository;
    private IGitHubClient _gitHubClient;
    private IStackOverflowClient _stackOverflowClient;
    private IBotApiClient _botApiClient;
    private LinkCheckerService _service;

    [SetUp]
    public void SetUp()
    {
        _repository = Substitute.For<ILinkRepository>();
        _gitHubClient = Substitute.For<IGitHubClient>();
        _stackOverflowClient = Substitute.For<IStackOverflowClient>();
        _botApiClient = Substitute.For<IBotApiClient>();

        _service = new LinkCheckerService(
            _repository,
            _gitHubClient,
            _stackOverflowClient,
            _botApiClient,
            NullLogger<LinkCheckerService>.Instance);
    }

    [Test]
    public async Task CheckAllLinksAsync_WhenLinkHasUpdate_SendsNotificationOnlyToSubscribers()
    {
        var oldDate = DateTime.UtcNow.AddDays(-1);
        var newDate = DateTime.UtcNow;

        var link1 = new LinkEntity
        {
            Id = 1,
            Url = "https://github.com/owner/repo1",
            Type = "github",
            LastUpdated = oldDate,
            Subscriptions = new List<SubscriptionEntity>
            {
                new() { Id = 1, ChatId = 123, LinkId = 1 },
                new() { Id = 2, ChatId = 456, LinkId = 1 }
            }
        };

        var link2 = new LinkEntity
        {
            Id = 2,
            Url = "https://stackoverflow.com/questions/12345",
            Type = "stackoverflow",
            LastUpdated = oldDate,
            Subscriptions = new List<SubscriptionEntity>
            {
                new() { Id = 3, ChatId = 789, LinkId = 2 }
            }
        };

        var links = new List<LinkEntity> { link1, link2 };

        _repository.GetAllLinksAsync().Returns(links.AsEnumerable());

        _gitHubClient.GetRepositoryLastUpdatedAsync("owner", "repo1", Arg.Any<CancellationToken>())
            .Returns(newDate);

        _stackOverflowClient.GetQuestionLastUpdatedAsync(12345, Arg.Any<CancellationToken>())
            .Returns(oldDate);

        await _service.CheckAllLinksAsync();


        await _botApiClient.Received(1).SendUpdateAsync(
            Arg.Is<LinkUpdate>(u =>
                u.Id == 1 &&
                u.Url == "https://github.com/owner/repo1" &&
                u.TgChatIds.Count == 2 &&
                u.TgChatIds.Contains(123) &&
                u.TgChatIds.Contains(456) &&
                !u.TgChatIds.Contains(789)),
            Arg.Any<CancellationToken>());

        await _botApiClient.DidNotReceive().SendUpdateAsync(
            Arg.Is<LinkUpdate>(u => u.Id == 2),
            Arg.Any<CancellationToken>());
    }
}
