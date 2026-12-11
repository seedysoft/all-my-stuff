using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Seedysoft.Libs.Infrastructure.Base.Extensions;

public static class IHostApplicationBuilderExtensions
{
    extension(IHostApplicationBuilder hostApplicationBuilder)
    {
        public IHostApplicationBuilder AddAllMyDependencies()
        {
            System.Reflection.Assembly entryAssembly = System.Reflection.Assembly.GetEntryAssembly()!;

            if (System.Diagnostics.Debugger.IsAttached)
            {
                _ = hostApplicationBuilder.Logging.AddConsole();
                _ = hostApplicationBuilder.Configuration.SetBasePath(Path.GetDirectoryName(entryAssembly.Location)!);
            }

            _ = hostApplicationBuilder.Configuration
                .AddEnvironmentVariables();

            IReadOnlyList<System.Reflection.Assembly> referencedAssemblies = GetAllReferencedAssembliesSorted(entryAssembly);

            Type[] typesToRegister = [..
                referencedAssemblies
                    .SelectMany(static (n) => n.GetTypes())
                    .Where(static (t) => t is not null && t.IsSubclassOf(typeof(Core.Dependencies.ConfiguratorBase)))
            ];

            foreach (Type? type in typesToRegister)
                (Activator.CreateInstance(type) as Core.Dependencies.ConfiguratorBase)?.AddDependencies(hostApplicationBuilder);

            return hostApplicationBuilder;
        }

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

    private static IReadOnlyList<System.Reflection.Assembly> GetAllReferencedAssembliesSorted(System.Reflection.Assembly source)
    {
        var results = new List<System.Reflection.Assembly> { source, };

        results.InsertRange(0, source.GetReferencedAssemblies().SelectMany(static (name) =>
        {
            var loaded = System.Reflection.Assembly.Load(name);

            return loaded.DefinedTypes.Any(static (Type t) => t is not null && t.IsSubclassOf(typeof(Core.Dependencies.ConfiguratorBase)))
                ? GetAllReferencedAssembliesSorted(loaded)
                : [];
        }).Distinct());

        return [.. results.Distinct()];
    }
}
