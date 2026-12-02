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
            if (exifService.GetGpsLocation(out Libs.Core.Models.Location location))
            {
                photoDb.Location = location;

                IsSuccess = true;
            }
        }
        catch (Exception e) when (Logger.LogAndHandle(e, "Error obtaining GpsLocation from '{FullName}'", photoFile.FullName))
        {
            IsSuccess = false;
        }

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
}
