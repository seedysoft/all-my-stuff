namespace Seedysoft.Libs.Core.Models.Config;

public partial record class RuntimeSettings
{
    public short SecondsToDelayWebApplicationStart { get; init; }

    public Envs? Environment { get; set; }

    public bool AttachDebugger { get; set; }

    //public string? ClientOverride { get; set; }

    //public string GetDataFolder()
    //{
    //    return string.IsNullOrWhiteSpace(CustomDataFolder)
    //        ? Environment.OSVersion.Platform == PlatformID.Unix
    //            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify), "Jackett")
    //            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData, Environment.SpecialFolderOption.DoNotVerify), "Jackett")
    //        : CustomDataFolder;
    //}

    public static Dictionary<string, string?> GetValues(RuntimeSettings obj)
    {
        return obj
            .GetType()
            .GetProperties()
            .ToDictionary(p => "RuntimeSettings:" + p.Name, p => p.GetValue(obj)?.ToString());
    }
}
