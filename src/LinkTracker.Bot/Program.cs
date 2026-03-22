using DotNetEnv;
using LinkTracker.Bot.IoC;
using Serilog;

namespace LinkTracker.Bot;

public class Program
{
    public static async Task Main(string[] args)
    {
        try
        {
            Env.Load();

            var tokenFromEnv = Environment.GetEnvironmentVariable("BOT_TOKEN");

            await SerilogConfigurator.InitializeLoggerAsync();


            var builder = WebApplication.CreateBuilder(args);

            builder.Configuration.AddJsonFile("appsettings.json", optional: false);
            builder.Configuration.AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true);
            builder.Configuration.AddEnvironmentVariables();

            if (!string.IsNullOrEmpty(tokenFromEnv))
            {
                builder.Configuration["BotConfiguration:BotToken"] = tokenFromEnv;
            }


            builder.Services.AddControllers();
            builder.Services.AddBotServices(builder.Configuration);

            builder.Host.ConfigureLogging();

            var app = builder.Build();

            app.Urls.Add("http://localhost:5205");
            app.UseRouting();
            app.MapControllers();

            Log.Information("Bot started on {Urls}", string.Join(", ", app.Urls));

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