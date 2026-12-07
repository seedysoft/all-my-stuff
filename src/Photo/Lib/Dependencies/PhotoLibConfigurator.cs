using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Seedysoft.Libs.Infrastructure.Extensions;

namespace Seedysoft.Photo.Lib.Dependencies;

public sealed class PhotoLibConfigurator : Libs.Core.Dependencies.ConfiguratorBase
{
    protected override void AddJsonFiles(Microsoft.Extensions.Hosting.IHostApplicationBuilder hostApplicationBuilder)
    {
        string CurrentEnvironmentName = hostApplicationBuilder.Environment.EnvironmentName;

        _ = hostApplicationBuilder.Configuration
            .AddJsonFile($"appsettings.photoConnectionString.json", optional: false, reloadOnChange: true)
            .AddJsonFile($"appsettings.{nameof(Settings.PhotoSettings)}.json", optional: false, reloadOnChange: true)
            .AddJsonFile($"appsettings.{nameof(Settings.PhotoSettings)}.{CurrentEnvironmentName}.json", optional: false, reloadOnChange: true);
    }

    protected override void AddMyServices(Microsoft.Extensions.Hosting.IHostApplicationBuilder hostApplicationBuilder)
        => hostApplicationBuilder.Services.TryAddSingleton<Services.PhotoCronBackgroundService>();

    public static void AddDbContexts(Microsoft.Extensions.Hosting.IHostApplicationBuilder hostApplicationBuilder)
    {
        string PhotoCtxFullFilePath = default!;
        _ = hostApplicationBuilder.Services.AddDbContext<DbContexts.PhotoCtx>(dbContextOptionsBuilder =>
        {
            if (string.IsNullOrEmpty(PhotoCtxFullFilePath))
                PhotoCtxFullFilePath = FindDatabaseFullFilePath(hostApplicationBuilder.Configuration);

            dbContextOptionsBuilder = ConfigurePhotoCtxtOptionsBuilder((DbContextOptionsBuilder<DbContexts.PhotoCtx>)dbContextOptionsBuilder)
                .UseSqlite($"{Libs.Core.Constants.DatabaseStrings.DataSource}{PhotoCtxFullFilePath}");
        },
        ServiceLifetime.Transient,
        ServiceLifetime.Transient);

        SQLitePCL.Batteries.Init();
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE0058:Expression value is never used", Justification = "Cannot fix")]
    public static DbContextOptionsBuilder<DbContexts.PhotoCtx> ConfigurePhotoCtxtOptionsBuilder(
        DbContextOptionsBuilder<DbContexts.PhotoCtx> dbContextOptionsBuilder)
    {
        _ = dbContextOptionsBuilder
            .ConfigureDebugOptions()
            .UseAsyncSeeding(static async (context, _, cancellationToken) =>
            {
                SeedPhotoCtx(context);
                await context.SaveChangesAsync(cancellationToken);
            })
            .UseSeeding(static (context, _) =>
            {
                SeedPhotoCtx(context);
                context.SaveChanges();
            });

        return dbContextOptionsBuilder;

        static void SeedPhotoCtx(DbContext context)
        {
            Entities.Tag? NoGeoLocationTag = context.Set<Entities.Tag>().FirstOrDefault(static x => x.TagGuid == Entities.Tag.NoGeoLocation.TagGuid);
            if (NoGeoLocationTag is null)
                _ = context.Set<Entities.Tag>().Add(Entities.Tag.NoGeoLocation);
        }
    }

    public static string FindDatabaseFullFilePath(IConfigurationManager configurationManager)
    {
        using ILoggerFactory loggerFactory = LoggerFactory.Create(static builder =>
        {
            _ = builder
                .SetMinimumLevel(LogLevel.Debug)
                .AddConsole();
        });
        ILogger logger = loggerFactory.CreateLogger(nameof(FindDatabaseFullFilePath));

        string ConnectionStringName = nameof(DbContexts.PhotoCtx);
        string ConnectionString = configurationManager.GetConnectionString($"{ConnectionStringName}")
            ?? throw new KeyNotFoundException($"Connection string '{ConnectionStringName}' not found.");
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
}
