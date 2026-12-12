using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Seedysoft.Libs.Infrastructure.Base.Extensions;
using Serilog;

namespace Seedysoft.Libs.Infrastructure.Base.Dependencies;

public sealed class InfrastructureBaseConfigurator : Core.Dependencies.ConfiguratorBase
{
    protected override void AddJsonFiles(Microsoft.Extensions.Hosting.IHostApplicationBuilder hostApplicationBuilder)
    {
        string CurrentEnvironmentName = hostApplicationBuilder.Environment.EnvironmentName;

        _ = hostApplicationBuilder.Configuration
            .AddJsonFile($"appsettings.{nameof(Serilog)}.json", optional: false, reloadOnChange: true)
            .AddJsonFile($"appsettings.{nameof(Serilog)}.{CurrentEnvironmentName}.json", optional: false, reloadOnChange: true);
    }

    protected override void AddMyServices(Microsoft.Extensions.Hosting.IHostApplicationBuilder hostApplicationBuilder)
    {
        _ = hostApplicationBuilder.Services
            .AddLogging(iLoggingBuilder =>
            {
                IConfigurationSection configurationSection =
                    hostApplicationBuilder.Configuration.GetRequiredSection("Serilog:WriteTo:1:Args:path");

                configurationSection.Value =
                    Path.GetFullPath(configurationSection.Value!.Replace("{ApplicationName}", hostApplicationBuilder.Environment.ApplicationName));

                _ = iLoggingBuilder.AddSerilog(new LoggerConfiguration()
                    .ReadFrom.Configuration(hostApplicationBuilder.Configuration)
                    .CreateLogger());
            });
    }

    public static void AddDbContexts(Microsoft.Extensions.Hosting.IHostApplicationBuilder hostApplicationBuilder) { }

    public static string FindDatabaseFullFilePath(IConfigurationManager configurationManager, string connectionStringName)
    {
        using ILoggerFactory loggerFactory = LoggerFactory.Create(static builder =>
        {
            _ = builder
                .SetMinimumLevel(LogLevel.Debug)
                .AddConsole();
        });
        Microsoft.Extensions.Logging.ILogger logger = loggerFactory.CreateLogger(nameof(FindDatabaseFullFilePath));

        string ConnectionString = configurationManager.GetConnectionString($"{connectionStringName}")
            ?? throw new KeyNotFoundException($"Connection string '{connectionStringName}' not found.");
        string FullFilePath = Path.GetFullPath(ConnectionString);

        short MaxTries = 10;
        while (!File.Exists(FullFilePath) && --MaxTries > 0)
        {
            if (logger.IsEnabled(LogLevel.Debug))
                logger.LogDebug("Database file {FullFilePath} does not exists", FullFilePath);

            FullFilePath = Path.GetFullPath(ConnectionString = ConnectionString.Insert(0, "../"));
        }

        if (!File.Exists(FullFilePath))
            throw new FileNotFoundException("Database file not found.", FullFilePath);

        if (logger.IsEnabled(LogLevel.Information))
            logger.LogInformation("Using database file {FullFilePath}", FullFilePath);

        return FullFilePath;
    }

#if DEBUG
    public static DbContextOptionsBuilder<T> ConfigureDb<T>(DbContextOptionsBuilder<T>? optionsBuilder, string databasePath)
        where T : DbContext
    {
        optionsBuilder ??= new();

        if (!optionsBuilder.IsConfigured)
        {
            string FullFilePath = Path.GetFullPath(databasePath);

            while (!File.Exists(FullFilePath))
            {
                FullFilePath = Path.GetFullPath(databasePath = databasePath.Insert(0, "../"));
                Console.Write("{0,-200}", $"\rTry to find '{FullFilePath}'");
                Thread.Sleep(TimeSpan.FromSeconds(1));
            }

            if (!File.Exists(FullFilePath))
                throw new FileNotFoundException("Database file not found.", FullFilePath);

            string ConnectionString = $"{Core.Constants.DatabaseStrings.DataSource}{FullFilePath}";
            Console.WriteLine(ConnectionString);

            _ = optionsBuilder
                .ConfigureDebugOptions()
                .UseSqlite(ConnectionString);
        }

        return optionsBuilder;
    }

    //public static DbContextOptionsBuilder<DbContext> ConfigureDb(DbContextOptionsBuilder<DbContext>? optionsBuilder, string databasePath)
    //{
    //    optionsBuilder ??= new();

    //    if (!optionsBuilder.IsConfigured)
    //    {
    //        string FullFilePath = Path.GetFullPath(databasePath);

    //        while (!File.Exists(FullFilePath))
    //        {
    //            FullFilePath = Path.GetFullPath(databasePath = databasePath.Insert(0, "../"));
    //            Console.Write("{0,-200}", $"\rTry to find '{FullFilePath}'");
    //            Thread.Sleep(TimeSpan.FromSeconds(1));
    //        }

    //        if (!File.Exists(FullFilePath))
    //            throw new FileNotFoundException("Database file not found.", FullFilePath);

    //        string ConnectionString = $"{Core.Constants.DatabaseStrings.DataSource}{FullFilePath}";
    //        Console.WriteLine(ConnectionString);

    //        _ = optionsBuilder
    //            .ConfigureDebugOptions()
    //            .UseSqlite(ConnectionString);
    //    }

    //    return optionsBuilder;
    //}
#endif
}
