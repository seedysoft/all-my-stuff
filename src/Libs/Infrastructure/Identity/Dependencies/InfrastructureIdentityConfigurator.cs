using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Seedysoft.Libs.Infrastructure.Base.Extensions;

namespace Seedysoft.Libs.Infrastructure.Identity.Dependencies;

public sealed class InfrastructureIdentityConfigurator
{
    private static string IdDbCtxFullFilePath = default!;

    public static void AddMyDependencies(Microsoft.Extensions.Hosting.IHostApplicationBuilder hostApplicationBuilder)
    {
        _ = hostApplicationBuilder.Configuration
            .AddJsonFile($"appsettings.idConnectionString.json", optional: false, reloadOnChange: true);

        _ = hostApplicationBuilder.Services.AddDbContext<Data.IdDbCtx>(dbContextOptionsBuilder =>
        {
            if (string.IsNullOrEmpty(IdDbCtxFullFilePath))
                IdDbCtxFullFilePath = Base.Dependencies.InfrastructureBaseConfigurator.FindDatabaseFullFilePath(hostApplicationBuilder.Configuration, nameof(Data.IdDbCtx));

            dbContextOptionsBuilder = ConfigureIdDbCtxContextOptionsBuilder((DbContextOptionsBuilder<Data.IdDbCtx>)dbContextOptionsBuilder)
                .UseSqlite($"{Core.Constants.DatabaseStrings.DataSource}{IdDbCtxFullFilePath}");
        },
        ServiceLifetime.Transient,
        ServiceLifetime.Transient);

        SQLitePCL.Batteries.Init();
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE0058:Expression value is never used", Justification = "A discard has already been declared in the methods")]
    public static DbContextOptionsBuilder<Data.IdDbCtx> ConfigureIdDbCtxContextOptionsBuilder(
        DbContextOptionsBuilder<Data.IdDbCtx> dbContextOptionsBuilder)
    {
        _ = dbContextOptionsBuilder
            .ConfigureDebugOptions()
            .ConfigureWarnings(static w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning))
            .UseAsyncSeeding(static async (context, _, cancellationToken) =>
            {
                if (!await context.Set<Entities.AppRole>().AnyAsync(static r => r.Id == Entities.AppRole.AdminRole.Id, cancellationToken))
                    context.Set<Entities.AppRole>().Add(Entities.AppRole.AdminRole);

                if (!await context.Set<Entities.AppRole>().AnyAsync(static r => r.Id == Entities.AppRole.UserRole.Id, cancellationToken))
                    context.Set<Entities.AppRole>().Add(Entities.AppRole.UserRole);

                await context.SaveChangesAsync(cancellationToken);
            })
            .UseSeeding(static (context, _) =>
            {
                if (!context.Set<Entities.AppRole>().Any(static r => r.Id == Entities.AppRole.AdminRole.Id))
                    context.Set<Entities.AppRole>().Add(Entities.AppRole.AdminRole);

                if (!context.Set<Entities.AppRole>().Any(static r => r.Id == Entities.AppRole.UserRole.Id))
                    context.Set<Entities.AppRole>().Add(Entities.AppRole.UserRole);

                context.SaveChanges();
            })
            ;

        return dbContextOptionsBuilder;
    }
}
