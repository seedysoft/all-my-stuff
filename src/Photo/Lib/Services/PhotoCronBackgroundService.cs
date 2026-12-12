using ImageMagick;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Seedysoft.Libs.Core.Extensions;

namespace Seedysoft.Photo.Lib.Services;

public sealed class PhotoCronBackgroundService : Libs.BackgroundServices.Cron
{
    private readonly ILogger<PhotoCronBackgroundService> Logger;
    private readonly List<string> FailedExtensions = [];

    public Settings.PhotoSettings Settings => (Settings.PhotoSettings)Config;

    public PhotoCronBackgroundService(
        IServiceProvider serviceProvider,
        Microsoft.Extensions.Hosting.IHostApplicationLifetime hostApplicationLifetime)
        : base(serviceProvider, hostApplicationLifetime)
    {
        Logger = ServiceProvider.GetRequiredService<ILogger<PhotoCronBackgroundService>>();

        Config = ServiceProvider.GetRequiredService<IConfiguration>()
            .GetSection(nameof(Lib.Settings.PhotoSettings)).Get<Settings.PhotoSettings>()!;
    }

    public override async Task DoWorkAsync(CancellationToken stoppingToken)
    {
        if (System.Diagnostics.Debugger.IsAttached)
            System.Diagnostics.Debugger.Break();

        string? AppName = GetType().FullName;

        if (Logger.IsEnabled(LogLevel.Information))
            Logger.LogInformation("Called {ApplicationName} version {Version}", AppName, System.Reflection.Assembly.GetExecutingAssembly().GetName().Version);

        try
        {
            if (!Directory.Exists(Settings.PhotoRootPath))
            {
                if (Logger.IsEnabled(LogLevel.Critical))
                    Logger.LogCritical("Principal photo directory '{PhotoRootPath}' does not exists", Settings.PhotoRootPath);

                return;
            }

            Data.PhotoDbCtx photoDbCtx = ServiceProvider.GetRequiredService<Data.PhotoDbCtx>();

            DirectoryInfo directoryInfo = new(Settings.PhotoRootPath);

            DirectoryInfo[] photoDirectories = directoryInfo.GetDirectories();

            FailedExtensions.Clear();

            for (int i = photoDirectories.Length - 1; i > 0; i--)
            {
                DirectoryInfo subDirectory = photoDirectories.ElementAt(i);

                if (Logger.IsEnabled(LogLevel.Information))
                    Logger.LogInformation("Processing directory '{Name}'", subDirectory.Name);

                if (!int.TryParse(subDirectory.Name.AsSpan(subDirectory.Name.Length - 4), out int photoYear))
                    continue;

                await photoDbCtx.Photos.Include(x => x.Tags).Where(x => x.Year == photoYear).LoadAsync(stoppingToken);

                FileInfo[] photoFileInfos = subDirectory.GetFiles(/*"*.jp*g"*/);

                for (int j = 0; j < photoFileInfos.Length; j++)
                {
                    FileInfo photoFileInfo = photoFileInfos.ElementAt(j);

                    IExifProfile? exifProfile = GetExifProfile(photoFileInfo.FullName);
                    if (exifProfile is null)
                    {
                        if (Logger.IsEnabled(LogLevel.Debug) && !FailedExtensions.Contains(photoFileInfo.Extension))
                        {
                            FailedExtensions.Add(photoFileInfo.Extension);
                            Logger.LogDebug("ExifProfile is null for '{FullName}'", photoFileInfo.Extension);
                        }

                        continue;
                    }

                    Entities.Photo? photoWithTags = await photoDbCtx.Photos
                        .Include(static x => x.Tags)
                        .FirstOrDefaultAsync(x => x.FileName == photoFileInfo.Name, stoppingToken);
                    if (photoWithTags is null)
                    {
                        photoWithTags = new Entities.Photo()
                        {
                            FileName = photoFileInfo.Name,
                            Year = photoYear,
                        };
                        _ = await photoDbCtx.AddAsync(photoWithTags, stoppingToken);
                    }

                    DateTime? photoDateTime = TryToGetDate(exifProfile, photoFileInfo.FullName);

                    int? movedToYear = TryToMoveToYearFolder(photoDateTime, photoFileInfo.FullName, photoWithTags.Year);
                    if (movedToYear.HasValue)
                        photoWithTags.Year = movedToYear.Value;

                    if (photoWithTags.Location is not null)
                        continue;

                    photoWithTags.SetLocation(TryToGetLocation(exifProfile, photoFileInfo.FullName));

                    await AddTagsToPhotoAndSaveChangesAsync(photoWithTags, photoDbCtx, stoppingToken);
                }

                _ = await photoDbCtx.SaveChangesAsync(stoppingToken);
            }

            int[] allYears = await photoDbCtx.Photos.Select(x => x.Year).Distinct().ToArrayAsync(stoppingToken);
            for (int i = 0; i < allYears.Length; i++)
            {
                int y = allYears[i];

                await foreach (Entities.Photo? p in
                    from Entities.Photo p in photoDbCtx.Photos.Where(p => p.Year == y).AsAsyncEnumerable()
                    where !File.Exists(Path.Join(Settings.PhotoRootPath, string.Format(Entities.Photo.FolderPathFormat, p.Year), p.FileName))
                    select p)
                {
                    _ = photoDbCtx.Remove(p);
                }
            }

            _ = await photoDbCtx.SaveChangesAsync(stoppingToken);
        }
        catch (Exception e) when (Logger.LogAndHandle(e, "Unexpected error")) { }
        finally { await Task.CompletedTask; }

        if (Logger.IsEnabled(LogLevel.Information))
            Logger.LogInformation("End {ApplicationName}", AppName);

        IExifProfile? GetExifProfile(string photoFullName)
        {
            IExifProfile? exifProfile = null;

            try
            {
                // Read image from file
                using MagickImage magickImage = new(photoFullName);

                // Retrieve the exif information
                exifProfile = magickImage.GetExifProfile();

                // Check if image contains an exif profile
                if (exifProfile is null)
                {
                    if (Logger.IsEnabled(LogLevel.Information))
                        Logger.LogInformation("ExifProfile is null for '{FullName}'", photoFullName);
                }
                //else
                //{
                //    for (int i = exifProfile.InvalidTags.Count - 1; i >= 0; i--)
                //        _ = exifProfile.RemoveValue(exifProfile.InvalidTags[i]);
                //}
            }
            catch (MagickErrorException m) when (Logger.LogAndHandle(m, "Error obtaining ExifProfile from '{FullName}'", photoFullName)) { }
            catch (Exception e) { _ = Logger.LogAndHandle(e, "Unexpected Error"); }

            //// Write all values to the console
            //for (int i = 0; i < exifProfile.Values.Count; i++)
            //{
            //    IExifValue? value = exifProfile.Values[i];

            //    Console.WriteLine("{0}({1}): {2}", value.Tag, value.DataType, value.ToString());
            //}

            return exifProfile; // may be null
        }

        DateTime? TryToGetDate(IExifProfile exifProfile, string photoFullName)
        {
            try
            {
                IExifValue<string>? DateTimeExifValue = exifProfile.GetValue(ExifTag.DateTime);
                if (DateTimeExifValue is not null && DateTime.TryParseExact(
                    DateTimeExifValue.Value,
                    Libs.Core.Constants.Formats.ExifTagDateTime,
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None,
                    out DateTime photoDateTime))
                {
                    return photoDateTime; // success
                }
            }
            catch (Exception e) when (Logger.LogAndHandle(e, "Error obtaining DateTime from '{FullName}'", photoFullName)) { }

            return null; // nothing to do
        }

        int? TryToMoveToYearFolder(DateTime? photoDateTime, string photoFullName, int photoYear)
        {
            if (!photoDateTime.HasValue || photoDateTime.Value.Year == photoYear)
                return null; // nothing to do

            try
            {
                string oldValue = string.Format(Entities.Photo.FolderPathFormat, photoYear);
                string newValue = string.Format(Entities.Photo.FolderPathFormat, photoDateTime.Value.Year);
                string destFileName = photoFullName.Replace(oldValue, newValue);
                File.Move(photoFullName, destFileName);

                return photoDateTime.Value.Year; // success
            }
            catch (Exception m) when (Logger.LogAndHandle(m, "Cannot move '{FullName}' to '{Year}'", photoFullName, photoDateTime.Value.Year))
            {
                return null; // fail
            }
        }

        Libs.Core.Models.Location? TryToGetLocation(IExifProfile exifProfile, string photoFullName)
        {
            try
            {
                (double? LatitudeDouble, double? LongitudeDouble) = ObtainGpsValues(exifProfile);

                if (!LatitudeDouble.HasValue || !LongitudeDouble.HasValue)
                    return null; // nothing to do

                IExifValue<Rational>? GpsAltitudeExifValue = exifProfile.GetValue(ExifTag.GPSAltitude);

                return new Libs.Core.Models.Location(
                    LatitudeDouble.Value,
                    LongitudeDouble.Value,
                    GpsAltitudeExifValue?.Value.ToDouble()); // success
            }
            catch (Exception e) when (Logger.LogAndHandle(e, "Error obtaining GpsLocation from '{FullName}'", photoFullName)) { }

            return null; // nothing to do

            static (double? LatitudeDouble, double? LongitudeDouble) ObtainGpsValues(IExifProfile exifProfile)
            {
                double? LatitudeDouble = null;

                IExifValue<Rational[]>? GPSLatitudeExifValue = exifProfile.GetValue(ExifTag.GPSLatitude);
                if (GPSLatitudeExifValue is not null && GPSLatitudeExifValue.Value is not null && GPSLatitudeExifValue.Value.Length == 3)
                {
                    double LatitudeDegree = GPSLatitudeExifValue.Value[0].ToDouble();
                    double LatitudeMinute = GPSLatitudeExifValue.Value[1].ToDouble();
                    double LatitudeSecond = GPSLatitudeExifValue.Value[2].ToDouble();

                    if (double.IsNaN(LatitudeDegree) || double.IsNaN(LatitudeMinute) || double.IsNaN(LatitudeSecond))
                        return (null, null); // fail

                    LatitudeDouble = DegreesToDouble(LatitudeDegree, LatitudeMinute, LatitudeSecond);

                    IExifValue<string>? GPSLatitudeRefExifValue = exifProfile.GetValue(ExifTag.GPSLatitudeRef);
                    switch (GPSLatitudeRefExifValue?.Value)
                    {
                        case "S":
                            LatitudeDouble *= -1;
                            break;

                        case "N":
                        default:
                            break;
                    }
                }

                double? LongitudeDouble = null;

                IExifValue<Rational[]>? GPSLongitudeExifValue = exifProfile.GetValue(ExifTag.GPSLongitude);
                if (GPSLongitudeExifValue is not null && GPSLongitudeExifValue.Value is not null && GPSLongitudeExifValue.Value.Length == 3)
                {
                    double LongitudeDegree = GPSLongitudeExifValue.Value[0].ToDouble();
                    double LongitudeMinute = GPSLongitudeExifValue.Value[1].ToDouble();
                    double LongitudeSecond = GPSLongitudeExifValue.Value[2].ToDouble();

                    if (double.IsNaN(LongitudeDegree) || double.IsNaN(LongitudeMinute) || double.IsNaN(LongitudeSecond))
                        return (null, null); // fail

                    LongitudeDouble = DegreesToDouble(LongitudeDegree, LongitudeMinute, LongitudeSecond);

                    IExifValue<string>? GPSLongitudeRefExifValue = exifProfile.GetValue(ExifTag.GPSLongitudeRef);
                    switch (GPSLongitudeRefExifValue?.Value)
                    {
                        case "W":
                            LongitudeDouble *= -1;
                            break;

                        case "E":
                        default:
                            break;
                    }
                }

                return (LatitudeDouble, LongitudeDouble);

                static double DegreesToDouble(double degrees, double minutes, double seconds)
                    => degrees + (minutes / 60) + (seconds / 3600);
            }
        }

        async Task AddTagsToPhotoAndSaveChangesAsync(Entities.Photo photoWithTags, Data.PhotoDbCtx photoDbCtx, CancellationToken cancellationToken)
        {
            if (photoWithTags.Location is null)
            {
                if (!photoWithTags.Tags.Contains(photoDbCtx.NoGeoLocationTag))
                    photoWithTags.Tags.Add(photoDbCtx.NoGeoLocationTag);
            }
            else
            {
                string[] placeDescriptions = await ServiceProvider.GetRequiredService<Libs.Travel.Interfaces.IReverseService>()
                    .ReverseAsync(photoWithTags.Location, stoppingToken);

                if (placeDescriptions.Length == 0)
                {
                    if (!photoWithTags.Tags.Contains(photoDbCtx.NoGeoLocationTag))
                        photoWithTags.Tags.Add(photoDbCtx.NoGeoLocationTag);
                }
                else
                {
                    _ = photoWithTags.Tags.Remove(photoDbCtx.NoGeoLocationTag);

                    for (int i = 0; i < placeDescriptions.Length; i++)
                    {
                        string tagText = placeDescriptions[i].Trim();

                        Entities.Tag? dataTag = await photoDbCtx.Tags.FirstOrDefaultAsync(x => x.Text == tagText, cancellationToken);
                        if (dataTag is null)
                        {
                            dataTag = new Entities.Tag() { TagGuid = Guid.NewGuid(), Text = tagText };
                            _ = await photoDbCtx.Tags.AddAsync(dataTag, cancellationToken);
                        }

                        photoWithTags.Tags.Add(dataTag);
                    }
                }
            }

            _ = await photoDbCtx.SaveChangesAsync(cancellationToken);
        }
    }
}
