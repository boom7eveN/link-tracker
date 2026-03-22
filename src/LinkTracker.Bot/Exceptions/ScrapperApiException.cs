using System.Net;

namespace LinkTracker.Bot.Exceptions;

public class ScrapperApiException(
    HttpStatusCode statusCode,
    string message)
    : Exception(message)
{
    public HttpStatusCode StatusCode { get; } = statusCode;

    public bool IsChatNotFound() =>
        StatusCode == HttpStatusCode.NotFound;

    public bool IsLinkAlreadyTracked() =>
        StatusCode == HttpStatusCode.Conflict;

    public bool IsLinkNotFound() =>
        StatusCode == HttpStatusCode.NotFound;
}