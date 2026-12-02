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
            Entities.Tag noGeoLocationTag = await photoCtx.Tags.FirstAsync(static x => x.TagGuid == Entities.Tag.NoGeoLocation.TagGuid, stoppingToken);

            Libs.Travel.Interfaces.IReverseService reverseService = ServiceProvider.GetRequiredService<Libs.Travel.Interfaces.IReverseService>();

            DirectoryInfo directoryInfo = new(Settings.PhotoRootPath);

            //IEnumerable<DirectoryInfo> photoDirectories = directoryInfo.EnumerateDirectories(Settings.PhotoRootPath);
            DirectoryInfo[] photoDirectories = directoryInfo.GetDirectories();

            //for (int i = photoDirectories.Length - 1; i > 0; i--)
            for (int i = 0; i < photoDirectories.Length; i++)
            {
                DirectoryInfo subDirectory = photoDirectories.ElementAt(i);

                if (Logger.IsEnabled(LogLevel.Information))
                    Logger.LogInformation("Processing directory '{Name}'", subDirectory.Name);

                if (!int.TryParse(subDirectory.Name.AsSpan(subDirectory.Name.Length - 4), out int photoYear))
                    continue;

                await photoCtx.Photos
                    .Include((x) => x.Tags)
                    .Where(x => x.Year == photoYear)
                    .Where(x => !x.Tags.Any() || (x.Tags.Count == 1 && x.Tags.First().TagGuid == Entities.Tag.NoGeoLocation.TagGuid))
                    .LoadAsync(stoppingToken);

                //IEnumerable<FileInfo> photos = subDirectory.EnumerateFiles(Settings.PhotoRootPath);
                FileInfo[] photoFiles = subDirectory.GetFiles("*.jp*g");

                for (int j = 0; j < photoFiles.Length; j++)
                {
                    FileInfo photoFile = photoFiles.ElementAt(j);

                    Exif.ExifService exifService;
                    try
                    {
                        exifService = new(photoFile.FullName);
                    }
                    catch (Exception e) when (Logger.LogAndHandle(e, "Cannot obtain metadata from '{FullName}'", photoFile.FullName))
                    {
                        continue;
                    }

                    Entities.Photo? photoDb = await photoCtx.Photos.FirstOrDefaultAsync(x => x.FileName == photoFile.Name, stoppingToken);
                    if (photoDb is null)
                    {
                        photoDb = new Entities.Photo()
                        {
                            FileName = photoFile.Name,
                            Year = photoYear,
                        };
                        _ = await photoCtx.AddAsync(photoDb, stoppingToken);
                    }

                    bool IsGeoSetted = TryToSetLocation(exifService, photoFile, photoDb);
                    if (IsGeoSetted)
                    {
                        string[] placeDescriptions = await reverseService.ReverseAsync(photoDb.Location!, stoppingToken);

                        if (placeDescriptions.Length == 0)
                        {
                            if (!photoDb.Tags.Contains(noGeoLocationTag))
                                photoDb.Tags.Add(noGeoLocationTag);
                        }
                        else
                        {
                            _ = photoDb.Tags.Remove(noGeoLocationTag);
                            await AddTagsToPhotoAsync(placeDescriptions, photoCtx, photoDb, stoppingToken);
                        }
                    }
                    else
                    {
                        if (!photoDb.Tags.Contains(noGeoLocationTag))
                            photoDb.Tags.Add(noGeoLocationTag);
                    }

                    TryToSetYear(exifService, photoFile, photoDb);
                }

                _ = await photoCtx.SaveChangesAsync(stoppingToken);
            }
        }
        catch (Exception e) when (Logger.LogAndHandle(e, "Unexpected error")) { }
        finally { await Task.CompletedTask; }

        if (Logger.IsEnabled(LogLevel.Information))
            Logger.LogInformation("End {ApplicationName}", AppName);

        static async Task AddTagsToPhotoAsync(
            string[] tagsText,
            DbContexts.PhotoCtx photoCtx,
            Entities.Photo photoDb,
            CancellationToken cancellationToken)
        {
            for (int i = 0; i < tagsText.Length; i++)
            {
                string tagText = tagsText[i].Trim();

                Entities.Tag? dataTag = await photoCtx.Tags.FirstOrDefaultAsync(x => x.Text == tagText, cancellationToken: cancellationToken);
                if (dataTag is null)
                {
                    dataTag = new Entities.Tag() { TagGuid = Guid.NewGuid(), Text = tagText };
                    _ = await photoCtx.Tags.AddAsync(dataTag, cancellationToken);
                }

                photoDb.Tags.Add(dataTag);
            }

            _ = await photoCtx.SaveChangesAsync(cancellationToken);
        }
    }

    internal bool TryToSetLocation(Exif.ExifService exifService, FileInfo photoFile, Entities.Photo photoDb)
    {
        bool IsSuccess = false;

        try
        {
            // Read image from file
            using MagickImage image = new(photoFile.FullName);

            // Retrieve the exif information
            IExifProfile? profile = image.GetExifProfile();

            // Check if image contains an exif profile
            if (profile is null)
            {
                Console.WriteLine("Image does not contain exif information.");
            }
            else
            {
                //// Write all values to the console
                //for (int i = 0; i < profile.Values.Count; i++)
                //{
                //    IExifValue? value = profile.Values[i];

                //    Console.WriteLine("{0}({1}): {2}", value.Tag, value.DataType, value.ToString());
                //}

                IExifValue<string>? DateTimeExifValue = profile.GetValue(ImageMagick.ExifTag.DateTime);
                if (DateTimeExifValue is not null && DateTime.TryParseExact(
                    DateTimeExifValue.Value,
                    Libs.Core.Constants.Formats.ExifTagDateTime,
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None,
                    out DateTime photoDateTime))
                {
                    if (photoDateTime.Year != photoDb.Year)
                    {
                        try
                        {

                        }
                        catch (Exception m)
                        {
                            if (Logger.IsEnabled(LogLevel.Error))
                                Logger.LogError(m, "Cannot move '{FullName}'", photoFile.FullName);
                        }
                    }
                }

                double? LatitudeDouble = null;

                IExifValue<Rational[]>? GPSLatitudeExifValue = profile.GetValue(ImageMagick.ExifTag.GPSLatitude);
                if (GPSLatitudeExifValue is not null && GPSLatitudeExifValue.Value is not null && GPSLatitudeExifValue.Value.Length == 3)
                {
                    double LatitudeDegree = GPSLatitudeExifValue.Value[0].ToDouble();
                    double LatitudeMinute = GPSLatitudeExifValue.Value[1].ToDouble();
                    double LatitudeSecond = GPSLatitudeExifValue.Value[2].ToDouble();

                    LatitudeDouble = DegreesToDouble(LatitudeDegree, LatitudeMinute, LatitudeSecond);

                    IExifValue<string>? GPSLatitudeRefExifValue = profile.GetValue(ExifTag.GPSLatitudeRef);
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

                IExifValue<Rational[]>? GPSLongitudeExifValue = profile.GetValue(ImageMagick.ExifTag.GPSLongitude);
                if (GPSLongitudeExifValue is not null && GPSLongitudeExifValue.Value is not null && GPSLongitudeExifValue.Value.Length == 3)
                {
                    double LongitudeDegree = GPSLongitudeExifValue.Value[0].ToDouble();
                    double LongitudeMinute = GPSLongitudeExifValue.Value[1].ToDouble();
                    double LongitudeSecond = GPSLongitudeExifValue.Value[2].ToDouble();

                    LongitudeDouble = DegreesToDouble(LongitudeDegree, LongitudeMinute, LongitudeSecond);

                    IExifValue<string>? GPSLongitudeRefExifValue = profile.GetValue(ExifTag.GPSLongitudeRef);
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

                if (LatitudeDouble.HasValue && LongitudeDouble.HasValue)
                {
                    IExifValue<Rational>? GpsAltitudeExifValue = profile.GetValue(ExifTag.GPSAltitude);

                    photoDb.Location = new Libs.Core.Models.Location(
                        LatitudeDouble.Value,
                        LongitudeDouble.Value,
                        GpsAltitudeExifValue?.Value.ToDouble());

                    IsSuccess = true;
                }
            }
        }
        catch (Exception e) when (Logger.LogAndHandle(e, "Error obtaining GpsLocation from '{FullName}'", photoFile.FullName))
        {
            if (Logger.IsEnabled(LogLevel.Error))
                Logger.LogError(e, "Cannot obtain metadata from '{FullName}'", photoFile.FullName);

        return IsSuccess;
    }

    internal bool TryToSetYear(Exif.ExifService exifService, FileInfo photoFile, Entities.Photo photoDb)
    {
        bool IsSuccess = false;

        try
        {
            if (exifService.GetDateTaken(out DateTime value))
            {
                if (photoDb.Year == value.Year)
                {
                    IsSuccess = true;
                }
                else
                {
                    try
                    {
                        File.Move(photoFile.FullName, photoFile.FullName.Replace($"Photos from {photoDb.Year}", $"Photos from {value.Year}"));

                        photoDb.Year = value.Year;
                        IsSuccess = true;
                    }
                    catch (Exception m) when (Logger.LogAndHandle(m, "Cannot move '{FullName}'", photoFile.FullName))
                    {
                        IsSuccess = false;
                    }
                }
            }
        }
        catch (Exception e) when (Logger.LogAndHandle(e, "Error obtaining GetDateTaken from '{FullName}'", photoFile.FullName))
        {
            IsSuccess = false;
        }

        return IsSuccess;
    }

    public static double DegreesToDouble(double degrees, double minutes, double seconds) =>
        degrees + (minutes / 60) + (seconds / 3600);
}
