using System.Net.Http.Json;
using LinkTracker.Scrapper.Clients.Abstractions;
using LinkTracker.Scrapper.Models;

namespace LinkTracker.Scrapper.Clients;

public class StackOverflowClient(HttpClient httpClient, ILogger<StackOverflowClient> logger) : IStackOverflowClient
{
    public async Task<DateTime?> GetQuestionLastUpdatedAsync(long questionId, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await httpClient.GetAsync(
                $"/questions/{questionId}?site=stackoverflow&order=desc&sort=activity", cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("StackOverflow API returned {StatusCode} for question {QuestionId}",
                    response.StatusCode, questionId);
                return null;
            }

            var result = await response.Content.ReadFromJsonAsync<StackOverflowResponse>(cancellationToken);
            var timestamp = result?.Items.FirstOrDefault()?.LastActivityDate;

            return timestamp.HasValue
                ? DateTimeOffset.FromUnixTimeSeconds(timestamp.Value).UtcDateTime
                : null;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error fetching StackOverflow question {QuestionId}", questionId);
            return null;
        }
    }
}
