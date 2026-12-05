using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Seedysoft.Photo.Lib.Tests.Services;

public sealed class PhotoCronBackgroundServiceTests : Libs.Infrastructure.Tests.InfrastructureTestBase, IDisposable
{
    private readonly DbContextOptions<DbContexts.PhotoCtx> options;

    private Lib.Services.PhotoCronBackgroundService photoCronBackgroundService = default!;

    public PhotoCronBackgroundServiceTests()
    {
        Connection.Open();

        options = Dependencies.PhotoLibConfigurator.ConfigurePhotoCtxtOptionsBuilder(new())
            .UseSqlite(Connection)
            .Options;

        using DbContexts.PhotoCtx ctx = new(options);
        _ = ctx.Database.EnsureCreated();
    }

    //[Before(Test)]
    // TUnit0074
    // When a virtual instance hook method ([Before(Test)] / [After(Test)]) is already declared on a base class, applying the same hook attribute to an override causes the hook to be registered twice.
    // Because virtual dispatch routes both registrations to the same override, the override's body runs twice per test.
    // Remove the attribute from the override — the base class hook will still call through to the override via virtual dispatch.
    public override void SetupTest()
    {
        _ = AppBuilder.Services.AddDbContext<DbContexts.PhotoCtx>(dbContextOptionsBuilder =>
        {
            dbContextOptionsBuilder = Dependencies.PhotoLibConfigurator.ConfigurePhotoCtxtOptionsBuilder((DbContextOptionsBuilder<DbContexts.PhotoCtx>)dbContextOptionsBuilder)
                .UseSqlite(Connection);
        },
        ServiceLifetime.Transient,
        ServiceLifetime.Transient);

        base.SetupTest();

        photoCronBackgroundService = ServiceProvider.GetRequiredService<Lib.Services.PhotoCronBackgroundService>();
    }

    //[After(Test)]
    // TUnit0074
    // When a virtual instance hook method ([Before(Test)] / [After(Test)]) is already declared on a base class, applying the same hook attribute to an override causes the hook to be registered twice.
    // Because virtual dispatch routes both registrations to the same override, the override's body runs twice per test. Remove the attribute from the override — the base class hook will still call through to the override via virtual dispatch.
    public override void CleanupTest()
    {
        photoCronBackgroundService?.Dispose();

        base.CleanupTest();
    }

    [Test]
    public async Task DoWorkAsyncShouldCompleteSuccessfully()
    {
        // Arrange
        CancellationToken cancellationToken = CancellationTokenSource.Token;

        // Act & Assert (Should not throw)
        await photoCronBackgroundService.DoWorkAsync(cancellationToken);
    }

    [Test]
    public async Task DoWorkAsyncWithCancellationTokenShouldRespectCancellation()
    {
        // Arrange
        CancellationTokenSource.Cancel();
        CancellationToken cancellationToken = CancellationTokenSource.Token;

        // Act & Assert (Should not throw even with cancelled token)
        await photoCronBackgroundService.DoWorkAsync(cancellationToken);
    }

    //[Test]
    //[Arguments(@"C:\Users\amt\od\_Syncthing\Fotos\IMG_20261109_144720.jpg")]
    //public async Task TryToSetLocationTest(string photoFullPath)
    //{
    //    if (File.Exists(photoFullPath))
    //    {
    //        FileInfo photoFile = new(photoFullPath);

    //        Entities.Photo photoDb = new()
    //        {
    //            FileName = photoFile.Name,
    //        };

    //        // Read image from file
    //        using ImageMagick.MagickImage magickImage = new(photoFile.FullName);

    //        // Retrieve the exif information
    //        ImageMagick.IExifProfile? exifProfile = magickImage.GetExifProfile();

    //        // Check if image contains an exif profile
    //        if (exifProfile is not null)
    //            _ = photoCronBackgroundService.TryToSetLocation(exifProfile, photoFile, photoDb);
    //    }
    //}

    public void Dispose()
    {
        photoCronBackgroundService?.Dispose();
        Connection?.Dispose();
    }
}
