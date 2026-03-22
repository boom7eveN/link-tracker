namespace LinkTracker.Scrapper.Clients.Abstractions;

public interface IGitHubClient
{
    Task<DateTime?> GetRepositoryLastUpdatedAsync(string owner, string repo, CancellationToken cancellationToken = default);
}