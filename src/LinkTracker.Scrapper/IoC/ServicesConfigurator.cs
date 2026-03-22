using LinkTracker.Scrapper.Clients;
using LinkTracker.Scrapper.Clients.Abstractions;
using LinkTracker.Scrapper.Configuration;
using LinkTracker.Scrapper.DataAccess;
using LinkTracker.Scrapper.DataAccess.Repositories;
using LinkTracker.Scrapper.Repositories.Interfaces;
using LinkTracker.Scrapper.Services;
using Microsoft.EntityFrameworkCore;
using Quartz;

namespace LinkTracker.Scrapper.IoC;

public static class ServicesConfigurator
{
    public static IServiceCollection AddScrapperServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ScrapperConfiguration>(configuration.GetSection("ScrapperConfiguration"));

        var connectionString = configuration["Database:ConnectionString"];
        var accessType = configuration["Database:AccessType"];

        if (string.IsNullOrEmpty(connectionString))
        {
            throw new InvalidOperationException("ConnectionString not configured");
        }

        if (accessType == "SQL")
        {
            services.AddSingleton<ILinkRepository>(sp =>
                new SqlLinkRepository(connectionString));
        }
        else if (accessType == "ORM")
        {
            services.AddDbContext<LinkTrackerDbContext>(options =>
                options.UseNpgsql(connectionString));
            services.AddScoped<ILinkRepository, OrmLinkRepository>();
        }
        else
        {
            services.AddSingleton<ILinkRepository, InMemoryLinkRepository>();
        }

        var config = configuration.GetSection("ScrapperConfiguration").Get<ScrapperConfiguration>()
                     ?? new ScrapperConfiguration();

        services.AddHttpClient<IGitHubClient, GitHubClient>(client =>
        {
            client.BaseAddress = new Uri(config.GitHubBaseUrl);
            client.DefaultRequestHeaders.Add("User-Agent", "LinkTracker/1.0");

            if (!string.IsNullOrEmpty(config.GitHubToken))
            {
                client.DefaultRequestHeaders.Add("Authorization", $"Bearer {config.GitHubToken}");
            }
        });

        services.AddHttpClient<IStackOverflowClient, StackOverflowClient>(client =>
        {
            client.BaseAddress = new Uri(config.StackOverflowBaseUrl);
            client.DefaultRequestHeaders.Add("User-Agent", "LinkTracker");
        });

        services.AddHttpClient<IBotApiClient, BotApiClient>(client =>
        {
            client.BaseAddress = new Uri(config.BotApiBaseUrl);
        });

        services.AddSingleton<LinkCheckerService>();

        services.AddQuartz(q =>
        {
            var jobKey = new JobKey("LinkUpdateScheduler");

            q.AddJob<LinkUpdateScheduler>(opts => opts.WithIdentity(jobKey));

            q.AddTrigger(opts => opts
                .ForJob(jobKey)
                .WithIdentity("LinkUpdateScheduler-trigger")
                .WithSimpleSchedule(x => x
                    .WithIntervalInMinutes(config.CheckIntervalMinutes)
                    .RepeatForever()));
        });

        services.AddQuartzHostedService(q => q.WaitForJobsToComplete = true);

        return services;
    }
}
