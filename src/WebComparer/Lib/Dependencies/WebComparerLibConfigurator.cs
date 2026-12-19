using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Seedysoft.WebComparer.Lib.Dependencies;

public sealed class WebComparerLibConfigurator 
{
    public static void AddMyDependencies(Microsoft.Extensions.Hosting.IHostApplicationBuilder hostApplicationBuilder)
    {
        string CurrentEnvironmentName = hostApplicationBuilder.Environment.EnvironmentName;

        _ = hostApplicationBuilder.Configuration
            .AddJsonFile($"appsettings.{nameof(Settings.WebComparerSettings)}.json", optional: false, reloadOnChange: true)
            .AddJsonFile($"appsettings.{nameof(Settings.WebComparerSettings)}.{CurrentEnvironmentName}.json", optional: false, reloadOnChange: true);

        hostApplicationBuilder.Services.TryAddSingleton<Services.WebComparerCronBackgroundService>();

        Libs.Infrastructure.Shared.Dependencies.InfrastructureSharedConfigurator.AddMyDependencies(hostApplicationBuilder);
    }
}
