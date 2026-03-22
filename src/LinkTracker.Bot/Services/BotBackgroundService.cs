using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LinkTracker.Bot.Services;

public class BotBackgroundService(
    IServiceScopeFactory serviceScopeFactory,
    ILogger<BotBackgroundService> logger) : BackgroundService
{
    private IServiceScope? _scope;
    private ITelegramBotService? _botService;

    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("Starting bot background service...");
        
        _scope = serviceScopeFactory.CreateScope();
        _botService = _scope.ServiceProvider.GetRequiredService<ITelegramBotService>();
        
        await base.StartAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (_botService == null)
        {
            logger.LogError("Bot service not initialized");
            return;
        }

        try
        {
            await _botService.StartAsync(stoppingToken);
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (TaskCanceledException)
        {
            logger.LogInformation("Bot background service execution cancelled");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error starting bot service");
            throw;
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("Stopping bot background service...");
        
        try
        {
            if (_botService != null)
            {
                await _botService.StopAsync(cancellationToken);
            }
        }
        finally
        {
            _scope?.Dispose();
        }
        
        await base.StopAsync(cancellationToken);
    }
}