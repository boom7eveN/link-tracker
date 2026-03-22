namespace LinkTracker.Bot.Configuration;

public class ScrapperApiConfiguration
{
    public string BaseUrl { get; init; } = string.Empty;
    public int TimeoutSeconds { get; init; } = 30;
}