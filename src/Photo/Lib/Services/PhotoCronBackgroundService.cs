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

            DbContexts.PhotoCtx photoCtx = ServiceProvider.GetRequiredService<DbContexts.PhotoCtx>();

            await photoCtx.Tags.LoadAsync(stoppingToken);

            Entities.Tag noGeoLocationTag = await photoCtx.Tags.FirstAsync(static x => x.TagGuid == Entities.Tag.NoGeoLocation.TagGuid, stoppingToken);

            Libs.Travel.Interfaces.IReverseService reverseService = ServiceProvider.GetRequiredService<Libs.Travel.Interfaces.IReverseService>();

            DirectoryInfo directoryInfo = new(Settings.PhotoRootPath);

            //IEnumerable<DirectoryInfo> photoDirectories = directoryInfo.EnumerateDirectories(Settings.PhotoRootPath);
            DirectoryInfo[] photoDirectories = directoryInfo.GetDirectories();

            for (int i = photoDirectories.Length - 1; i > 0; i--)
            //for (int i = 0; i < photoDirectories.Length; i++)
            {
                DirectoryInfo subDirectory = photoDirectories.ElementAt(i);

                if (Logger.IsEnabled(LogLevel.Information))
                    Logger.LogInformation("Processing directory '{Name}'", subDirectory.Name);

                if (!int.TryParse(subDirectory.Name.AsSpan(subDirectory.Name.Length - 4), out int photoYear))
                    continue;

                await photoCtx.PhotosWithTags
                    .Where(x => x.Year == photoYear)
                    .LoadAsync(stoppingToken);

                //IEnumerable<FileInfo> photoFileInfos = subDirectory.EnumerateFiles(Settings.PhotoRootPath);
                FileInfo[] photoFileInfos = subDirectory.GetFiles(/*"*.jp*g"*/);

                for (int j = 0; j < photoFileInfos.Length; j++)
                {
                    FileInfo photoFileInfo = photoFileInfos.ElementAt(j);

                    IExifProfile? exifProfile = GetExifProfile(photoFileInfo);
                    if (exifProfile is null)
                        continue;

                    Entities.Photo? photoWithTags = await photoCtx.PhotosWithTags
                        .Where(x => x.FileName == photoFileInfo.Name)
                        .FirstOrDefaultAsync(stoppingToken);
                    if (photoWithTags is null)
                    {
                        photoWithTags = new Entities.Photo()
                        {
                            FileName = photoFileInfo.Name,
                            Year = photoYear,
                        };
                        _ = await photoCtx.AddAsync(photoWithTags, stoppingToken);
                    }

                    DateTime? photoDateTime = TryToGetDate(exifProfile, photoFileInfo);

                    bool? isMoved = photoDateTime.HasValue && TryToMove(photoDateTime.Value, photoFileInfo, photoWithTags).GetValueOrDefault();

                    if (photoWithTags.Location is not null)
                        continue;

                    Libs.Core.Models.Location? location = TryToGetLocation(exifProfile, photoFileInfo, photoWithTags);
                    if (location is null)
                    {
                        if (!photoWithTags.Tags.Contains(noGeoLocationTag))
                            photoWithTags.Tags.Add(noGeoLocationTag);
                    }
                    else
                    {
                        photoWithTags.Location = location;
                        string[] placeDescriptions = await reverseService.ReverseAsync(photoWithTags.Location!, stoppingToken);

                        if (placeDescriptions.Length == 0)
                        {
                            if (!photoWithTags.Tags.Contains(noGeoLocationTag))
                                photoWithTags.Tags.Add(noGeoLocationTag);
                        }
                        else
                        {
                            _ = photoWithTags.Tags.Remove(noGeoLocationTag);
                            await AddTagsToPhotoAsync(placeDescriptions, photoCtx, photoWithTags, stoppingToken);
                        }
                    }
                }

                _ = await photoCtx.SaveChangesAsync(stoppingToken);
            }
        }
        catch (Exception e) when (Logger.LogAndHandle(e, "Unexpected error")) { }
        finally { await Task.CompletedTask; }

        if (Logger.IsEnabled(LogLevel.Information))
            Logger.LogInformation("End {ApplicationName}", AppName);

        IExifProfile? GetExifProfile(FileInfo photoFileInfo)
        {
            IExifProfile? exifProfile = null;

            try
            {
                // Read image from file
                using MagickImage magickImage = new(photoFileInfo.FullName);

                // Retrieve the exif information
                exifProfile = magickImage.GetExifProfile();

                // Check if image contains an exif profile
                if (exifProfile is null)
                {
                    if (Logger.IsEnabled(LogLevel.Information))
                        Logger.LogInformation("ExifProfile is null for '{FullName}'", photoFileInfo.FullName);
                }
            }
            catch (MagickErrorException m) when (Logger.LogAndHandle(m, "Error obtaining ExifProfile from '{FullName}'", photoFileInfo.FullName)) { }
            catch (Exception e) { _ = Logger.LogAndHandle(e, "Unexpected Error"); }

            //// Write all values to the console
            //for (int i = 0; i < exifProfile.Values.Count; i++)
            //{
            //    IExifValue? value = exifProfile.Values[i];

            //    Console.WriteLine("{0}({1}): {2}", value.Tag, value.DataType, value.ToString());
            //}

            return exifProfile;
        }

        DateTime? TryToGetDate(IExifProfile exifProfile, FileInfo photoFileInfo)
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
                    return photoDateTime;
                }
            }
            catch (Exception e) when (Logger.LogAndHandle(e, "Error obtaining DateTime from '{FullName}'", photoFileInfo.FullName)) { }

            return null;
        }

        bool? TryToMove(DateTime photoDateTime, FileInfo photoFileInfo, Entities.Photo photoWithTags)
        {
            if (photoDateTime.Year == photoWithTags.Year)
                return null;

            try
            {
                File.Move(photoFileInfo.FullName, photoFileInfo.FullName.Replace($"Photos from {photoWithTags.Year}", $"Photos from {photoDateTime.Year}"));

                photoWithTags.Year = photoDateTime.Year;

                return true;
            }
            catch (Exception m) when (Logger.LogAndHandle(m, "Cannot move '{FullName}' to '{Year}'", photoFileInfo.FullName, photoDateTime.Year))
            {
                return false;
            }
        }

        Libs.Core.Models.Location? TryToGetLocation(IExifProfile exifProfile, FileInfo photoFileInfo, Entities.Photo photoWithTags)
        {
            try
            {
                (double? LatitudeDouble, double? LongitudeDouble) = ObtainGpsValues(exifProfile);

                if (!LatitudeDouble.HasValue || !LongitudeDouble.HasValue)
                    return null;

                IExifValue<Rational>? GpsAltitudeExifValue = exifProfile.GetValue(ExifTag.GPSAltitude);

                return new Libs.Core.Models.Location(
                    LatitudeDouble.Value,
                    LongitudeDouble.Value,
                    GpsAltitudeExifValue?.Value.ToDouble());
            }
            catch (Exception e) when (Logger.LogAndHandle(e, "Error obtaining GpsLocation from '{FullName}'", photoFileInfo.FullName)) { }

            return null;

            static (double? LatitudeDouble, double? LongitudeDouble) ObtainGpsValues(IExifProfile exifProfile)
            {
                double? LatitudeDouble = null;

                IExifValue<Rational[]>? GPSLatitudeExifValue = exifProfile.GetValue(ExifTag.GPSLatitude);
                if (GPSLatitudeExifValue is not null && GPSLatitudeExifValue.Value is not null && GPSLatitudeExifValue.Value.Length == 3)
                {
                    double LatitudeDegree = GPSLatitudeExifValue.Value[0].ToDouble();
                    double LatitudeMinute = GPSLatitudeExifValue.Value[1].ToDouble();
                    double LatitudeSecond = GPSLatitudeExifValue.Value[2].ToDouble();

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

        static async Task AddTagsToPhotoAsync(string[] tagsText, DbContexts.PhotoCtx photoCtx, Entities.Photo photoWithTags, CancellationToken cancellationToken)
        {
            for (int i = 0; i < tagsText.Length; i++)
            {
                string tagText = tagsText[i].Trim();

                Entities.Tag? dataTag = await photoCtx.Tags.FirstOrDefaultAsync(x => x.Text == tagText, cancellationToken);
                if (dataTag is null)
                {
                    dataTag = new Entities.Tag() { TagGuid = Guid.NewGuid(), Text = tagText };
                    _ = await photoCtx.Tags.AddAsync(dataTag, cancellationToken);
                }

                photoWithTags.Tags.Add(dataTag);
            }

            _ = await photoCtx.SaveChangesAsync(cancellationToken);
        }
    }
}
