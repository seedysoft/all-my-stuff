using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Seedysoft.Libs.Infrastructure.Base.Extensions;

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
        _ = hostApplicationBuilder.Services.AddDbContext<Data.PhotoCtx>(dbContextOptionsBuilder =>
        {
            if (string.IsNullOrEmpty(PhotoCtxFullFilePath))
                PhotoCtxFullFilePath = Libs.Infrastructure.Base.Dependencies.InfrastructureBaseConfigurator.FindDatabaseFullFilePath(hostApplicationBuilder.Configuration, nameof(Data.PhotoCtx));

            dbContextOptionsBuilder = ConfigurePhotoCtxtOptionsBuilder((DbContextOptionsBuilder<Data.PhotoCtx>)dbContextOptionsBuilder)
                .UseSqlite($"{Libs.Core.Constants.DatabaseStrings.DataSource}{PhotoCtxFullFilePath}");
        },
        ServiceLifetime.Transient,
        ServiceLifetime.Transient);

        SQLitePCL.Batteries.Init();
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE0058:Expression value is never used", Justification = "A discard has already been declared in the methods")]
    public static DbContextOptionsBuilder<Data.PhotoCtx> ConfigurePhotoCtxtOptionsBuilder(
        DbContextOptionsBuilder<Data.PhotoCtx> dbContextOptionsBuilder)
    {
        _ = dbContextOptionsBuilder
            .ConfigureDebugOptions()
            .UseAsyncSeeding(static async (context, _, cancellationToken) =>
            {
                Entities.Tag? NoGeoLocationTag = await ((Data.PhotoCtx)context).Tags.FirstOrDefaultAsync(static x => x.TagGuid == Entities.Tag.NoGeoLocation.TagGuid, cancellationToken);

                if (NoGeoLocationTag is null)
                {
                    context.Set<Entities.Tag>().Add(Entities.Tag.NoGeoLocation);
                    await context.SaveChangesAsync(cancellationToken);
                }
            })
            .UseSeeding(static (context, _) =>
            {
                Entities.Tag? NoGeoLocationTag = ((Data.PhotoCtx)context).Set<Entities.Tag>().FirstOrDefault(static x => x.TagGuid == Entities.Tag.NoGeoLocation.TagGuid);

                if (NoGeoLocationTag is null)
                {
                    context.Set<Entities.Tag>().Add(Entities.Tag.NoGeoLocation);
                    context.SaveChanges();
                }
            });

        return dbContextOptionsBuilder;
    }
}
