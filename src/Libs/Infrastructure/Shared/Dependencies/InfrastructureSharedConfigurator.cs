using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Seedysoft.Libs.Infrastructure.Base.Extensions;

namespace Seedysoft.Libs.Infrastructure.Shared.Dependencies;

public sealed class InfrastructureSharedConfigurator
{
    private static string SharedDbCtxFullFilePath = default!;

    public static void AddMyDependencies(Microsoft.Extensions.Hosting.IHostApplicationBuilder hostApplicationBuilder)
    {
        _ = hostApplicationBuilder.Configuration
            .AddJsonFile($"appsettings.dbConnectionString.json", optional: false, reloadOnChange: true);

        _ = hostApplicationBuilder.Services.AddDbContext<Data.SharedDbCtx>(dbContextOptionsBuilder =>
        {
            if (string.IsNullOrEmpty(SharedDbCtxFullFilePath))
                SharedDbCtxFullFilePath = Base.Dependencies.InfrastructureBaseConfigurator.FindDatabaseFullFilePath(hostApplicationBuilder.Configuration, nameof(Data.SharedDbCtx));

            _ = dbContextOptionsBuilder= ConfigureSharedDbCtxOptionsBuilder((DbContextOptionsBuilder<Data.SharedDbCtx>)dbContextOptionsBuilder)
                .UseSqlite($"{Core.Constants.DatabaseStrings.DataSource}{SharedDbCtxFullFilePath}");
        },
        ServiceLifetime.Transient,
        ServiceLifetime.Transient);

        SQLitePCL.Batteries.Init();
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE0058:Expression value is never used", Justification = "A discard has already been declared in the methods")]
    public static DbContextOptionsBuilder<Data.SharedDbCtx> ConfigureSharedDbCtxOptionsBuilder(
    DbContextOptionsBuilder<Data.SharedDbCtx> dbContextOptionsBuilder)
    {
        _ = dbContextOptionsBuilder
            .ConfigureDebugOptions()
            .UseAsyncSeeding(static async (context, _, cancellationToken) =>
            {
                //Entities.Tag? NoGeoLocationTag = await ((Data.SharedDbCtx)context).Tags.FirstOrDefaultAsync(static x => x.TagGuid == Entities.Tag.NoGeoLocation.TagGuid, cancellationToken);

                //if (NoGeoLocationTag is null)
                //{
                //    context.Set<Entities.Tag>().Add(Entities.Tag.NoGeoLocation);
                //    await context.SaveChangesAsync(cancellationToken);
                //}
            })
            .UseSeeding(static (context, _) =>
            {
                //Entities.Tag? NoGeoLocationTag = ((Data.SharedDbCtx)context).Set<Entities.Tag>().FirstOrDefault(static x => x.TagGuid == Entities.Tag.NoGeoLocation.TagGuid);

                //if (NoGeoLocationTag is null)
                //{
                //    context.Set<Entities.Tag>().Add(Entities.Tag.NoGeoLocation);
                //    context.SaveChanges();
                //}
            });

        return dbContextOptionsBuilder;
    }
}
