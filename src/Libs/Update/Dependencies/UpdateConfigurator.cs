using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Seedysoft.Libs.Update.Dependencies;

public sealed class UpdateConfigurator
{
    public static void AddMyDependencies(Microsoft.Extensions.Hosting.IHostApplicationBuilder hostApplicationBuilder)
    {
        _ = hostApplicationBuilder.Configuration
            .AddJsonFile($"appsettings.{nameof(Settings.UpdateSettings)}.json", optional: false, reloadOnChange: true);

        hostApplicationBuilder.Services.TryAddSingleton(
            hostApplicationBuilder.Configuration.GetSection(nameof(Settings.UpdateSettings)).Get<Settings.UpdateSettings>()!);

        hostApplicationBuilder.Services.TryAddSingleton(new Octokit.GitHubClient(new Octokit.ProductHeaderValue(Core.Constants.Github.RepositoryName)));

        hostApplicationBuilder.Services.TryAddSingleton<Services.UpdaterCronBackgroundService>();
    }
}
