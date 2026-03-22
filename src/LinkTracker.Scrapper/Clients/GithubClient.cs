using System.Net.Http.Json;
using LinkTracker.Scrapper.Clients.Abstractions;
using LinkTracker.Scrapper.Models;

namespace LinkTracker.Scrapper.Clients;

public class GitHubClient(HttpClient httpClient, ILogger<GitHubClient> logger) : IGitHubClient
{
    public async Task<DateTime?> GetRepositoryLastUpdatedAsync(string owner, string repo, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await httpClient.GetAsync($"/repos/{owner}/{repo}", cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("GitHub API returned {StatusCode} for {Owner}/{Repo}",
                    response.StatusCode, owner, repo);
                return null;
            }

            var result = await response.Content.ReadFromJsonAsync<GitHubRepoResponse>(cancellationToken);
            return result?.UpdatedAt;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error fetching GitHub repository {Owner}/{Repo}", owner, repo);
            return null;
        }
    }
}
