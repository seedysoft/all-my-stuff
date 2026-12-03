using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Seedysoft.Pvpc.Lib.Dependencies;

public sealed class PvpcLibConfigurator : Libs.Core.Dependencies.ConfiguratorBase
{
    protected override void AddJsonFiles(Microsoft.Extensions.Hosting.IHostApplicationBuilder hostApplicationBuilder)
    {
        string CurrentEnvironmentName = hostApplicationBuilder.Environment.EnvironmentName;

        _ = hostApplicationBuilder.Configuration
            .AddJsonFile($"appsettings.{nameof(Settings.PvpcSettings)}.json", optional: false, reloadOnChange: true)
            .AddJsonFile($"appsettings.{nameof(Settings.PvpcSettings)}.{CurrentEnvironmentName}.json", optional: false, reloadOnChange: true)
            .AddJsonFile($"appsettings.{nameof(Settings.TuyaManagerSettings)}.json", optional: false, reloadOnChange: true);
    }

    //protected override void AddDbContexts(Microsoft.Extensions.Hosting.IHostApplicationBuilder hostApplicationBuilder) { /* No DbContexts */ }

    protected override void AddMyServices(Microsoft.Extensions.Hosting.IHostApplicationBuilder hostApplicationBuilder)
    {
        hostApplicationBuilder.Services.TryAddSingleton(
            hostApplicationBuilder.Configuration.GetSection(nameof(Settings.PvpcSettings)).Get<Settings.PvpcSettings>()!);

        hostApplicationBuilder.Services.TryAddSingleton(
            hostApplicationBuilder.Configuration.GetSection(nameof(Settings.TuyaManagerSettings)).Get<Settings.TuyaManagerSettings>()!);

        hostApplicationBuilder.Services.TryAddSingleton<Services.PvpcCronBackgroundService>();
        hostApplicationBuilder.Services.TryAddSingleton<Services.TuyaManagerCronBackgroundService>();
    }
}
