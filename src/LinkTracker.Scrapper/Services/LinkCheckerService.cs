using LinkTracker.Scrapper.Clients.Abstractions;
using LinkTracker.Scrapper.Models;
using LinkTracker.Scrapper.Repositories.Interfaces;
using LinkTracker.Shared.ApiModels;

namespace LinkTracker.Scrapper.Services;

public class LinkCheckerService(
    ILinkRepository linkRepository,
    IGitHubClient gitHubClient,
    IStackOverflowClient stackOverflowClient,
    IBotApiClient botApiClient,
    ILogger<LinkCheckerService> logger)
{
    public async Task CheckAllLinksAsync(CancellationToken cancellationToken = default)
    {
        var linkEntities = await linkRepository.GetAllLinksAsync();
        var links = linkEntities.Select(e => e.ToModel()).ToList();

        logger.LogInformation("Checking {Count} links for updates", links.Count);

        foreach (var link in links)
        {
            try
            {
                await CheckLinkAsync(link, cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error checking link {LinkId}: {Url}", link.Id, link.Url);
            }
        }
    }

    private async Task CheckLinkAsync(LinkModel link, CancellationToken cancellationToken)
    {
        DateTime? lastUpdated;

        switch (link.Type)
        {
            case "github":
                lastUpdated = await CheckGitHubLinkAsync(link.Url, cancellationToken);
                break;

            case "stackoverflow":
                lastUpdated = await CheckStackOverflowLinkAsync(link.Url, cancellationToken);
                break;

            default:
                logger.LogDebug("Skipping unknown link type for {Url}", link.Url);
                return;
        }

        if (lastUpdated.HasValue && lastUpdated.Value > link.LastUpdated)
        {
            logger.LogInformation("Update detected for link {LinkId}: {Url} (from {OldDate} to {NewDate})",
                link.Id, link.Url, link.LastUpdated, lastUpdated.Value);

            await linkRepository.UpdateLinkLastUpdatedAsync(link.Id, lastUpdated.Value);

            var update = new LinkUpdate { Id = link.Id, Url = link.Url, Description = $"Обнаружены изменения на {link.Url}", TgChatIds = new List<long>(link.ChatIds) };

            await botApiClient.SendUpdateAsync(update, cancellationToken);
        }
    }

    private async Task<DateTime?> CheckGitHubLinkAsync(string url, CancellationToken cancellationToken)
    {
        var uri = new Uri(url);
        var pathParts = uri.AbsolutePath.Trim('/').Split('/');

        if (pathParts.Length >= 2)
        {
            var owner = pathParts[0];
            var repo = pathParts[1];
            return await gitHubClient.GetRepositoryLastUpdatedAsync(owner, repo, cancellationToken);
        }

        return null;
    }

    private async Task<DateTime?> CheckStackOverflowLinkAsync(string url, CancellationToken cancellationToken)
    {
        var uri = new Uri(url);
        var pathParts = uri.AbsolutePath.Trim('/').Split('/');

        if (pathParts.Length < 2 || pathParts[0] != "questions")
        {
            return null;
        }

        if (long.TryParse(pathParts[1], out var questionId))
        {
            return await stackOverflowClient.GetQuestionLastUpdatedAsync(questionId, cancellationToken);
        }

        return null;
    }
}
