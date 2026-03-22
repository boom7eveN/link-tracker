using FluentMigrator;
using FluentMigrator.Runner;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace LinkTracker.Migrations;

class Program
{
    static void Main()
    {
        var connectionString = "Host=localhost;Port=5432;Database=linktracker;Username=postgres;Password=P@ssw0rd";
        using var serviceProvider = new ServiceCollection()
            .AddFluentMigratorCore()
            .ConfigureRunner(rb => rb
                .AddPostgres()
                .WithGlobalConnectionString(connectionString)
                .ScanIn(typeof(Program).Assembly).For.Migrations())
            .AddLogging(lb => lb.AddFluentMigratorConsole())
            .BuildServiceProvider();

        using var scope = serviceProvider.CreateScope();
        var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();
        runner.MigrateUp();
    }
}

[Migration(1)]
public class InitialMigration : Migration
{
    public override void Up()
    {
        var sqlPath = Path.Combine(Directory.GetCurrentDirectory(), "../../migrations/001_init_migration.sql");
        if (File.Exists(sqlPath))
        {
            var sql = File.ReadAllText(sqlPath);
            Execute.Sql(sql);
        }
        else
        {
            Console.WriteLine($"Файл не найден");
        }
    }

    public override void Down()
    {
        Execute.Sql("DROP TABLE IF EXISTS subscription_tags CASCADE;");
        Execute.Sql("DROP TABLE IF EXISTS tags CASCADE;");
        Execute.Sql("DROP TABLE IF EXISTS subscriptions CASCADE;");
        Execute.Sql("DROP TABLE IF EXISTS links CASCADE;");
        Execute.Sql("DROP TABLE IF EXISTS chats CASCADE;");
    }
}