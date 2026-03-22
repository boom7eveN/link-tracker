using Serilog;
using Serilog.Formatting.Compact;

namespace LinkTracker.Bot.IoC;

public static class SerilogConfigurator
{
    private const string ApplicationName = "LinkTracker.Bot";

    public static IHostBuilder ConfigureLogging(this IHostBuilder hostBuilder)
    {
        return hostBuilder.UseSerilog((context, configuration) =>
        {
            configuration
                .ReadFrom.Configuration(context.Configuration)
                .Enrich.FromLogContext()
                .Enrich.WithProperty("Application", ApplicationName)
                .Enrich.WithProperty("Environment", GetEnvironmentName(context))
                .WriteTo.Console(new CompactJsonFormatter());
        });
    }

    public static async Task InitializeLoggerAsync()
    {
        Log.Logger = new LoggerConfiguration()
            .WriteTo.Console(new CompactJsonFormatter())
            .Enrich.FromLogContext()
            .Enrich.WithProperty("Application", ApplicationName)
            .Enrich.WithProperty("Environment", GetEnvironmentName())
            .CreateLogger();

        await Task.CompletedTask;
    }

    public static async Task CloseAndFlushLoggerAsync()
    {
        await Log.CloseAndFlushAsync();
    }

    private static string GetEnvironmentName(HostBuilderContext? context = null)
    {
        if (context != null)
        {
            return context.HostingEnvironment.EnvironmentName;
        }

        return Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production";
    }
}