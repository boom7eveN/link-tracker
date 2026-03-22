using Serilog;
using Serilog.Events;

namespace LinkTracker.Scrapper.IoC;

public static class SerilogConfigurator
{
    public static async Task InitializeLoggerAsync()
    {
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("System", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .WriteTo.Console(
                outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}")
            .CreateLogger();

        await Task.CompletedTask;
    }

    public static IHostBuilder ConfigureLogging(this IHostBuilder hostBuilder)
    {
        return hostBuilder.UseSerilog();
    }

    public static async Task CloseAndFlushLoggerAsync()
    {
        await Log.CloseAndFlushAsync();
    }
}