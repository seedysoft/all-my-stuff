using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Seedysoft.Outbox.Lib.Dependencies;

public sealed class OutboxLibConfigurator
{
    public static void AddMyDependencies(Microsoft.Extensions.Hosting.IHostApplicationBuilder hostApplicationBuilder)
    {
        string CurrentEnvironmentName = hostApplicationBuilder.Environment.EnvironmentName;

        _ = hostApplicationBuilder.Configuration
            .AddJsonFile($"appsettings.{nameof(Settings.OutboxSettings)}.json", optional: false, reloadOnChange: true)
            .AddJsonFile($"appsettings.{nameof(Settings.OutboxSettings)}.{CurrentEnvironmentName}.json", optional: false, reloadOnChange: true);

        hostApplicationBuilder.Services.TryAddSingleton<Services.OutboxCronBackgroundService>();

        Libs.Infrastructure.Shared.Dependencies.InfrastructureSharedConfigurator.AddMyDependencies(hostApplicationBuilder);

        Libs.SmtpService.Dependencies.SmtpServiceConfigurator.AddMyDependencies(hostApplicationBuilder);
    }
}
