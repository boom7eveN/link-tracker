using DotNetEnv;
using LinkTracker.Scrapper.IoC;
using Serilog;

namespace LinkTracker.Scrapper;

public static class Program
{
    public static async Task Main(string[] args)
    {
        try
        {
            Env.Load();

            var gitHubToken = Environment.GetEnvironmentVariable("GITHUB_TOKEN");

            await SerilogConfigurator.InitializeLoggerAsync();

            Log.Information("Starting scrapper");

            var builder = WebApplication.CreateBuilder(args);

            builder.Configuration.AddJsonFile("appsettings.json", optional: false);
            builder.Configuration.AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true);
            builder.Configuration.AddEnvironmentVariables();

            if (!string.IsNullOrEmpty(gitHubToken))
            {
                builder.Configuration["ScrapperConfiguration:GitHubToken"] = gitHubToken;
            }

            builder.Services.AddControllers();
            builder.Services.AddScrapperServices(builder.Configuration);


            builder.Host.ConfigureLogging();

            var app = builder.Build();

            app.Urls.Add("http://localhost:5206");

            app.UseRouting();
            app.MapControllers();


            await app.RunAsync();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Application terminated unexpectedly");
        }
        finally
        {
            await SerilogConfigurator.CloseAndFlushLoggerAsync();
        }
    }
}