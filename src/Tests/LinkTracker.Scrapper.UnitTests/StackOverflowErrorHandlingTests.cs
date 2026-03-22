using System.Net;
using LinkTracker.Scrapper.Clients;
using Microsoft.Extensions.Logging.Abstractions;

namespace LinkTracker.Scrapper.UnitTests;

using RichardSzalay.MockHttp;

[TestFixture]
public class StackOverflowErrorHandlingTests
{
    private HttpClient _httpClient;
    private StackOverflowClient _stackOverflowClient;
    private MockHttpMessageHandler _handler;

    [SetUp]
    public void SetUp()
    {
        _handler = new MockHttpMessageHandler();

        _httpClient = _handler.ToHttpClient();
        _httpClient.BaseAddress = new Uri("https://api.stackexchange.com/2.3");

        _stackOverflowClient = new StackOverflowClient(
            _httpClient,
            NullLogger<StackOverflowClient>.Instance);
    }

    [TearDown]
    public void TearDown()
    {
        _httpClient.Dispose();
        _handler.Dispose();
    }

    [Test]
    public async Task GetQuestionLastUpdatedAsync_WhenHttpError_ReturnsNullWithoutException()
    {
        _handler.When("https://api.stackexchange.com/2.3/questions/12345?site=stackoverflow&order=desc&sort=activity")
            .Respond(HttpStatusCode.InternalServerError, new StringContent("Internal Server Error"));

        var result = await _stackOverflowClient.GetQuestionLastUpdatedAsync(12345);

        Assert.That(result, Is.Null);
    }
}