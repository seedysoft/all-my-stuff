namespace Seedysoft.Pvpc.Lib.Extensions;

public static class PvpcLibExtensions
{
    extension(Libs.Core.Entities.TuyaDevice self)
    {
        internal Libs.TuyaDeviceControl.TuyaDeviceBase ToTuyaDeviceBase() =>
            new(self.Id, self.Address, self.LocalKey, version: self.Version);
    }
}
