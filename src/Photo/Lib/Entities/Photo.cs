namespace Seedysoft.Photo.Lib.Entities;

[System.Diagnostics.DebuggerDisplay($"{{{nameof(GetDebuggerDisplay)}(),nq}}")]
public partial class Photo
{
    public const string FolderPathFormat = "Photos from {0}";

    public long PhotoId { get; set; }

    public int Year { get; set; }

    public required string FileName { get; set; }

    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public double? Altitude { get; set; }
    public Libs.Core.Models.Location? Location
    {
        get
        {
            return Latitude.HasValue && Longitude.HasValue
                ? new(Latitude.Value, Longitude.Value, Altitude)
                : null;
        }
    }
    internal void SetLocation(Libs.Core.Models.Location? location)
    {
        Latitude = location?.Latitude;
        Longitude = location?.Longitude;
        Altitude = location?.Altitude;
    }

    public ICollection<Tag> Tags { get; set; } = [];

    private string GetDebuggerDisplay() => string.Format(FolderPathFormat + "/{1}", Year, FileName);
}
