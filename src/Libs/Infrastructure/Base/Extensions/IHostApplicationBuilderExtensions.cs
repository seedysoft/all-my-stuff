using Microsoft.Extensions.Hosting;

namespace Seedysoft.Libs.Infrastructure.Base.Extensions;

public static class IHostApplicationBuilderExtensions
{
    extension(IHostApplicationBuilder hostApplicationBuilder)
    {
        public IHostApplicationBuilder SetEnvFromArgs(Core.Models.Config.RuntimeSettings.Envs? env)
        {
            switch (env)
            {
                case Core.Models.Config.RuntimeSettings.Envs.dev:
                    if (!hostApplicationBuilder.Environment.IsDevelopment())
                        hostApplicationBuilder.Environment.EnvironmentName = "Development";
                    break;

                case Core.Models.Config.RuntimeSettings.Envs.PRO:
                    if (!hostApplicationBuilder.Environment.IsProduction())
                        hostApplicationBuilder.Environment.EnvironmentName = "Production";
                    break;

                case null:
                default:
                    break;
            }

            return hostApplicationBuilder;
        }
    }
}
