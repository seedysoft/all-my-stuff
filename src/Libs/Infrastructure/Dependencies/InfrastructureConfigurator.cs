using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Seedysoft.Libs.Infrastructure.Extensions;
using Serilog;

namespace Seedysoft.Libs.Infrastructure.Dependencies;

public sealed class InfrastructureConfigurator : Core.Dependencies.ConfiguratorBase
{
    protected override void AddJsonFiles(Microsoft.Extensions.Hosting.IHostApplicationBuilder hostApplicationBuilder)
    {
        string CurrentEnvironmentName = hostApplicationBuilder.Environment.EnvironmentName;

        _ = hostApplicationBuilder.Configuration
            .AddJsonFile($"appsettings.dbConnectionString.json", optional: false, reloadOnChange: true)
            .AddJsonFile($"appsettings.{nameof(Serilog)}.json", optional: false, reloadOnChange: true)
            .AddJsonFile($"appsettings.{nameof(Serilog)}.{CurrentEnvironmentName}.json", optional: false, reloadOnChange: true);
    }

    protected override void AddDbContexts(Microsoft.Extensions.Hosting.IHostApplicationBuilder hostApplicationBuilder)
    {
        if (System.Diagnostics.Debugger.IsAttached)
            System.Diagnostics.Debugger.Break();

        string DbCtxFullFilePath = default!;
        _ = hostApplicationBuilder.Services.AddDbContext<DbContexts.DbCtx>(dbContextOptionsBuilder =>
        {
            if (string.IsNullOrEmpty(DbCtxFullFilePath))
                DbCtxFullFilePath = FindDatabaseFullFilePath(hostApplicationBuilder.Configuration);

            dbContextOptionsBuilder = ConfigureDbContextOptionsBuilder((DbContextOptionsBuilder<DbContexts.DbCtx>)dbContextOptionsBuilder, DbCtxFullFilePath);
        },
        ServiceLifetime.Transient,
        ServiceLifetime.Transient);

        SQLitePCL.Batteries.Init();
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

    public static string FindDatabaseFullFilePath(IConfigurationManager configurationManager)
    {
        using ILoggerFactory loggerFactory = LoggerFactory.Create(static builder =>
        {
            _ = builder
                .SetMinimumLevel(LogLevel.Debug)
                .AddConsole();
        });
        Microsoft.Extensions.Logging.ILogger logger = loggerFactory.CreateLogger(nameof(FindDatabaseFullFilePath));

        string ConnectionStringName = nameof(DbContexts.DbCtx);
        string ConnectionString = configurationManager.GetConnectionString($"{ConnectionStringName}")
            ?? throw new KeyNotFoundException($"Connection string '{ConnectionStringName}' not found.");
        string FullFilePath = Path.GetFullPath(ConnectionString);

        while (!File.Exists(FullFilePath))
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

    internal static DbContextOptionsBuilder<DbContexts.DbCtx> ConfigureDbContextOptionsBuilder(
        DbContextOptionsBuilder<DbContexts.DbCtx> dbContextOptionsBuilder,
        string ctxFullFilePath)
    {
        _ = dbContextOptionsBuilder
            .ConfigureDebugOptions()
            //.UseAsyncSeeding(static async (context, _, cancellationToken) =>
            //{
            //    SeedDbCtx(context);
            //    await context.SaveChangesAsync(cancellationToken);
            //})
            //.UseSeeding(static (context, _) =>
            //{
            //    SeedDbCtx(context);
            //    context.SaveChanges();
            //})
            .UseSqlite($"{Core.Constants.DatabaseStrings.DataSource}{ctxFullFilePath}");

        return dbContextOptionsBuilder;

        //static void SeedDbCtx(DbContext context)
        //{
        //    Entities.Tag? NoGeoLocationTag = context.Set<Entities.Tag>().FirstOrDefault(static x => x.TagGuid == Entities.Tag.NoGeoLocation.TagGuid);
        //    if (NoGeoLocationTag is null)
        //        _ = context.Set<Entities.Tag>().Add(Entities.Tag.NoGeoLocation);
        //}
    }
}
