namespace LinkTracker.Scrapper.Configuration;

public class ScrapperConfiguration
{
    public string BotApiBaseUrl { get; init; } = "http://localhost:5205";
    public string GitHubBaseUrl { get; init; } = "https://api.github.com";
    public string GitHubToken { get; init; } = string.Empty;
    public string StackOverflowBaseUrl { get; init; } = "https://api.stackexchange.com/2.3";
    public int CheckIntervalMinutes { get; init; } = 5;
}
