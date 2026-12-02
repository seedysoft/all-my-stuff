namespace Seedysoft.Libs.MapRazorClassLibrary.Extensions;

public static class ModelExtensions
{
    extension(MapModels.Basic.LatLngBounds latLngBounds)
    {
        public Travel.Models.Bounds ToBounds() => new(
            new Core.Models.Location(latLngBounds.NorthEast.Lat, latLngBounds.NorthEast.Lng),
            new Core.Models.Location(latLngBounds.SouthWest.Lat, latLngBounds.SouthWest.Lng));
    }

    extension(MapModels.Basic.LatLng latLng)
    {
        public Core.Models.Location ToLocation() => new(latLng.Lat, latLng.Lng);
    }
}
