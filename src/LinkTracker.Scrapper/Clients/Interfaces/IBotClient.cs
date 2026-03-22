using LinkTracker.Shared.ApiModels;

namespace LinkTracker.Scrapper.Clients.Abstractions;

public interface IBotApiClient
{
    Task SendUpdateAsync(LinkUpdate update, CancellationToken cancellationToken = default);
}