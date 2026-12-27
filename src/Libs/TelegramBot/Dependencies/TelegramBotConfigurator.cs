using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Seedysoft.Libs.TelegramBot.Dependencies;

public sealed class TelegramBotConfigurator
{
    public static void AddMyDependencies(Microsoft.Extensions.Hosting.IHostApplicationBuilder hostApplicationBuilder)
    {
        string CurrentEnvironmentName = hostApplicationBuilder.Environment.EnvironmentName;

        _ = hostApplicationBuilder.Configuration
            .AddJsonFile($"appsettings.{nameof(Settings.TelegramBotSettings)}.json", optional: false, reloadOnChange: true)
            .AddJsonFile($"appsettings.{nameof(Settings.TelegramBotSettings)}.{CurrentEnvironmentName}.json", optional: false, reloadOnChange: true);

        hostApplicationBuilder.Services.TryAddSingleton<Services.TelegramHostedService>();

        SmtpService.Dependencies.SmtpServiceConfigurator.AddMyDependencies(hostApplicationBuilder);
    }
}
