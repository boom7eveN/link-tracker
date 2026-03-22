using LinkTracker.Scrapper.Clients.Abstractions;
using LinkTracker.Shared;
using LinkTracker.Shared.ApiModels;

namespace LinkTracker.Scrapper.Clients;

public class BotApiClient(HttpClient httpClient, ILogger<BotApiClient> logger) : IBotApiClient
{
    public async Task SendUpdateAsync(LinkUpdate update, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await httpClient.PostAsJsonAsync("/updates", update, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync(cancellationToken);
                logger.LogError("Bot API returned {StatusCode} for update {UpdateId}: {Error}",
                    response.StatusCode, update.Id, error);
            }
            else
            {
                logger.LogDebug("Successfully sent update {UpdateId} to bot", update.Id);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send update {UpdateId} to bot", update.Id);
        }
    }
}