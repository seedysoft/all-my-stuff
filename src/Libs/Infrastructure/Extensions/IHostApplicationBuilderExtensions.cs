using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Seedysoft.Libs.Infrastructure.Extensions;

public static class IHostApplicationBuilderExtensions
{
    extension(Microsoft.Extensions.Hosting.IHostApplicationBuilder hostApplicationBuilder)
    {
        public Microsoft.Extensions.Hosting.IHostApplicationBuilder AddAllMyDependencies()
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
