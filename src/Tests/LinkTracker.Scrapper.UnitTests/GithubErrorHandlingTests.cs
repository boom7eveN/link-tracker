using System.Net;
using LinkTracker.Scrapper.Clients;
using Microsoft.Extensions.Logging.Abstractions;

namespace LinkTracker.Scrapper.UnitTests;

using RichardSzalay.MockHttp;

[TestFixture]
public class GitHubClientErrorHandlingTests
{
    private HttpClient _httpClient;
    private GitHubClient _gitHubClient;
    private MockHttpMessageHandler _handler;

    [SetUp]
    public void SetUp()
    {
        _handler = new MockHttpMessageHandler();

        _httpClient = _handler.ToHttpClient();
        _httpClient.BaseAddress = new Uri("https://api.github.com");
        _httpClient.DefaultRequestHeaders.Add("User-Agent", "LinkTracker/1.0");

        _gitHubClient = new GitHubClient(
            _httpClient,
            NullLogger<GitHubClient>.Instance);
    }

    [TearDown]
    public void TearDown()
    {
        _httpClient.Dispose();
        _handler.Dispose();
    }

    [Test]
    public async Task GetRepositoryLastUpdatedAsync_WhenHttpError_ReturnsNullWithoutException()
    {
        _handler.When("https://api.github.com/repos/owner/repo")
            .Respond(HttpStatusCode.InternalServerError, new StringContent("Internal Server Error"));

        var result = await _gitHubClient.GetRepositoryLastUpdatedAsync("owner", "repo");

        Assert.That(result, Is.Null);
    }
}