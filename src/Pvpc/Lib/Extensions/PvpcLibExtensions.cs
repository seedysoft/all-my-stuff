namespace Seedysoft.Pvpc.Lib.Extensions;

public static class PvpcLibExtensions
{
    extension(Libs.Infrastructure.Shared.Entities.TuyaDevice self)
    {
        internal Libs.TuyaDeviceControl.TuyaDeviceBase ToTuyaDeviceBase() =>
            new(self.Id, self.Address, self.LocalKey, version: self.Version);
    }
}
