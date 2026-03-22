using LinkTracker.Bot.Clients;
using LinkTracker.Bot.Configuration;
using LinkTracker.Bot.DataAccess;
using LinkTracker.Bot.DataAccess.Repositories;
using LinkTracker.Bot.DataAccess.Repositories.Interfaces;
using LinkTracker.Bot.Handlers.CommandHandlers;
using LinkTracker.Bot.Services;
using Microsoft.EntityFrameworkCore;
using Telegram.Bot;

namespace LinkTracker.Bot.IoC;

public static class ServicesConfigurator
{
    public static IServiceCollection AddBotServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<BotConfiguration>(configuration.GetSection("BotConfiguration"));
        services.Configure<ScrapperApiConfiguration>(configuration.GetSection("ScrapperApi"));
        
        services.AddSingleton<ITelegramBotClient>(_ =>
        {
            var botToken = configuration.GetSection("BotConfiguration:BotToken").Value;
            return string.IsNullOrEmpty(botToken)
                ? throw new InvalidOperationException("Bot token is not configured.")
                : new TelegramBotClient(botToken);
        });

        services.AddHttpClient<IScrapperApiClient, ScrapperApiClient>();
        
        var connectionString = configuration["Database:ConnectionString"];
        var accessType = configuration["Database:AccessType"];

        if (string.IsNullOrEmpty(connectionString))
        {
            throw new InvalidOperationException("ConnectionString not configured");
        }

        if (accessType == "SQL")
        {
            services.AddSingleton<IUserRepository>(sp =>
                new SqlUserRepository(connectionString));
        }
        else if (accessType == "ORM")
        {
            services.AddDbContext<LinkTrackerDbContext>(options =>
                options.UseNpgsql(connectionString));
            services.AddScoped<IUserRepository, OrmUserRepository>();
        }
        else
        {
            services.AddSingleton<IUserRepository, InMemoryUserRepository>();
        }

        services.AddScoped<UserStateMachine>();
        services.AddScoped<ICommandHandler, StartCommandHandler>();
        services.AddScoped<ICommandHandler, HelpCommandHandler>();
        services.AddScoped<ICommandHandler, TrackCommandHandler>();
        services.AddScoped<ICommandHandler, UntrackCommandHandler>();
        services.AddScoped<ICommandHandler, ListCommandHandler>();
        services.AddScoped<ICommandHandler, CancelCommandHandler>();
        services.AddScoped<ICommandHandler, UnknownCommandHandler>();
        services.AddScoped<CommandDispatcher>();
        services.AddScoped<ITelegramBotService, TelegramBotService>();
        services.AddHostedService<BotBackgroundService>();

        return services;
    }
}