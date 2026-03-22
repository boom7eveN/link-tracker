namespace LinkTracker.Scrapper.Clients.Abstractions;

public interface IStackOverflowClient
{
    Task<DateTime?> GetQuestionLastUpdatedAsync(long questionId, CancellationToken cancellationToken = default);
}