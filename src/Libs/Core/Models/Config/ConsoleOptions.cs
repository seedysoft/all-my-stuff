namespace Seedysoft.Libs.Core.Models.Config;

public class ConsoleOptions
{
    [CommandLine.Option(shortName: 'd', longName: "delay", HelpText = "Time in seconds that the web application will wait until it starts")]
    public short DelayStart { get; set; }

    [CommandLine.Option(shortName: 'e', longName: "environment", HelpText = "Overrides configured Environment")]
    public string? Environment { get; set; }

    [CommandLine.Option(shortName: 'a', longName: "attach", HelpText = "Wait execution until debugger is attached")]
    public bool Attach { get; set; }

    //[CommandLine.Option('p', "Port", HelpText = "Web server port")]
    //public int Port { get; set; }

    public RuntimeSettings ToRunTimeSettings()
    {
        ConsoleOptions options = this;
        RuntimeSettings runtimeSettings = new()
        {
            AttachDebugger = options.Attach,
            Environment = options.Environment?.ToLowerInvariant() switch
            {
                "d" or "debug" or "dev" or "development" => (RuntimeSettings.Envs?)RuntimeSettings.Envs.dev,
                "p" or "pro" or "production" or "r" or "release" => (RuntimeSettings.Envs?)RuntimeSettings.Envs.PRO,
                _ => null,
            },
            SecondsToDelayWebApplicationStart = options.DelayStart,
        };

        //if (options.ListenPublic && options.ListenPrivate)
        //{
        //    Console.WriteLine("You can only use listen private OR listen publicly.");
        //    Environment.Exit(1);
        //}

        return runtimeSettings;
    }
}
