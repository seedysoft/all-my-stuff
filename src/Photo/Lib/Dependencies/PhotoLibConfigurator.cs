using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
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

    protected override void AddDbContexts(Microsoft.Extensions.Hosting.IHostApplicationBuilder hostApplicationBuilder)
    {
        if (System.Diagnostics.Debugger.IsAttached)
            System.Diagnostics.Debugger.Break();

        string PhotoCtxFullFilePath = default!;
        _ = hostApplicationBuilder.Services.AddDbContext<DbContexts.PhotoCtx>(dbContextOptionsBuilder =>
        {
            if (string.IsNullOrEmpty(PhotoCtxFullFilePath))
                PhotoCtxFullFilePath = Libs.Infrastructure.Dependencies.InfrastructureConfigurator.FindDatabaseFullFilePath(hostApplicationBuilder.Configuration);

            dbContextOptionsBuilder = ConfigureDbContextOptionsBuilder((DbContextOptionsBuilder<DbContexts.PhotoCtx>)dbContextOptionsBuilder)
                .UseSqlite($"{Libs.Core.Constants.DatabaseStrings.DataSource}{PhotoCtxFullFilePath}");
        },
        ServiceLifetime.Transient,
        ServiceLifetime.Transient);

        SQLitePCL.Batteries.Init();
    }

    protected override void AddMyServices(Microsoft.Extensions.Hosting.IHostApplicationBuilder hostApplicationBuilder)
        => hostApplicationBuilder.Services.TryAddSingleton<Services.PhotoCronBackgroundService>();

    internal static DbContextOptionsBuilder<DbContexts.PhotoCtx> ConfigureDbContextOptionsBuilder(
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
}
