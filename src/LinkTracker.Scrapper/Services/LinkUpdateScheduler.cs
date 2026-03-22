using Quartz;

namespace LinkTracker.Scrapper.Services;

[DisallowConcurrentExecution]
public class LinkUpdateScheduler(
    LinkCheckerService linkCheckerService,
    ILogger<LinkUpdateScheduler> logger) : IJob
{
    public async Task Execute(IJobExecutionContext context)
    {
        logger.LogInformation("Starting scheduled link check");

        try
        {
            await linkCheckerService.CheckAllLinksAsync(context.CancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during scheduled link check");
        }

        logger.LogInformation("Completed scheduled link check");
    }
}