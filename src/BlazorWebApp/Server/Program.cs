using ImageMagick;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MudBlazor.Services;
using Seedysoft.BlazorWebApp.Server.Components.Account;
using Seedysoft.Libs.Infrastructure.Base.Extensions;

namespace Seedysoft.BlazorWebApp.Server;

public class Program
{
    [STAThread]
    public static async Task Main(string[] args)
    {
        WebApplicationBuilder webApplicationBuilder = CreateWebApplicationBuilder(args);

        WebApplication webApplication = webApplicationBuilder.Build();

        // Configure the HTTP request pipeline.
        _ = webApplication.Environment.IsDevelopment()
            ? webApplication.UseMigrationsEndPoint()
            : webApplication.UseExceptionHandler("/Error");

        _ = webApplication.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
        _ = webApplication.MapStaticAssets();
        _ = webApplication.MapRazorComponents<Components.App>()
            .AddInteractiveServerRenderMode()
            .AddInteractiveWebAssemblyRenderMode()
            .AddAdditionalAssemblies([
                typeof(Libs.MapRazorClassLibrary.MapComponent).Assembly,
                typeof(Client._Imports).Assembly,
            ]);

        // Add additional endpoints required by the Identity /Account Razor components.
        _ = webApplication.MapAdditionalIdentityEndpoints();

        ConfigureMaps(webApplication);

        using (IServiceScope serviceScope = webApplication.Services.CreateScope())
        {
            serviceScope.ServiceProvider.GetRequiredService<Libs.Infrastructure.Identity.Data.IdDbCtx>().Database.Migrate();
            serviceScope.ServiceProvider.GetRequiredService<Libs.Infrastructure.Shared.Data.SharedDbCtx>().Database.Migrate();
            serviceScope.ServiceProvider.GetRequiredService<Photo.Lib.Data.PhotoDbCtx>().Database.Migrate();
        }

        //await webApplication.RunAsync();
        webApplication.Run();
    }

    private static WebApplicationBuilder CreateWebApplicationBuilder(string[] args)
    {
        Libs.Infrastructure.Base.ProgramBase.ObtainCommandLineArgs(args);

        if (Libs.Infrastructure.Base.ProgramBase.Settings.AttachDebugger)
        {
            Console.WriteLine("Awaiting debugger connection...");

            while (!System.Diagnostics.Debugger.IsAttached)
                Thread.Sleep(TimeSpan.FromSeconds(1));

            Console.WriteLine("...debugger connected!");
        }

        WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder(args);

        _ = webApplicationBuilder.SetEnvFromArgs(Libs.Infrastructure.Base.ProgramBase.Settings.Environment);

        // TODO         Learn how it works
        //_ = webApplicationBuilder.Configuration.AddInMemoryCollection(Libs.Core.Models.Config.RuntimeSettings.GetValues(Libs.Infrastructure.Base.ProgramBase.Settings));

        _ = webApplicationBuilder.AddAllMyDependencies();

        _ = webApplicationBuilder.Services
            .AddMudServices()
            .AddSystemd()
        ;

        // Add services to the container.
        _ = webApplicationBuilder.Services
            .AddRazorComponents(opts => opts.DetailedErrors = webApplicationBuilder.Environment.IsDevelopment())
            .AddInteractiveServerComponents(opts => opts.DetailedErrors = webApplicationBuilder.Environment.IsDevelopment())
            .AddInteractiveWebAssemblyComponents()
            .AddAuthenticationStateSerialization(c => { });

        _ = webApplicationBuilder.Services
            .AddCascadingAuthenticationState();
        _ = webApplicationBuilder.Services
            .AddScoped<IdentityRedirectManager>();
        _ = webApplicationBuilder.Services
            .AddScoped<Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

        _ = webApplicationBuilder.Services
            .AddAuthentication(options =>
            {
                options.DefaultScheme = IdentityConstants.ApplicationScheme;
                options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
            })
            .AddIdentityCookies();

        Libs.Infrastructure.Identity.Dependencies.InfrastructureIdentityConfigurator.AddDbContexts(webApplicationBuilder);
        Libs.Infrastructure.Shared.Dependencies.InfrastructureSharedConfigurator.AddDbContexts(webApplicationBuilder);
        Photo.Lib.Dependencies.PhotoLibConfigurator.AddDbContexts(webApplicationBuilder);
        _ = webApplicationBuilder.Services
            .AddDatabaseDeveloperPageExceptionFilter();

        _ = webApplicationBuilder.Services
            .AddIdentityCore<Libs.Infrastructure.Identity.Entities.AppUser>(static options =>
            {
                options.SignIn.RequireConfirmedAccount = true;
                options.Stores.SchemaVersion = IdentitySchemaVersions.Version3;
            })
            .AddEntityFrameworkStores<Libs.Infrastructure.Identity.Data.IdDbCtx>()
            .AddSignInManager()
            .AddDefaultTokenProviders();

        _ = webApplicationBuilder.Services.AddSingleton<IEmailSender<Libs.Infrastructure.Identity.Entities.AppUser>, IdentityNoOpEmailSender>();

//         _ = webApplicationBuilder.Services
//             .ConfigureHttpJsonOptions(static configureOptions =>
//             {
//                 configureOptions.SerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
//                 configureOptions.SerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
//                 configureOptions.SerializerOptions.ReadCommentHandling = System.Text.Json.JsonCommentHandling.Skip;
//             });

        return webApplicationBuilder;
    }

    private static void ConfigureMaps(WebApplication webApplication)
    {
        _ = webApplication.MapGet("/is-time-to-charge",
            static async (Pvpc.Lib.Services.PvpcCronBackgroundService pvpcCronBackgroundService) =>
            {
                return await pvpcCronBackgroundService.IsTimeToChargeAsync(
                    timeToCheckDateTimeOffset: DateTimeOffset.Now,
                    tuyaManagerSettings: Pvpc.Lib.Settings.TuyaManagerSettings.GetDefault(chargingHoursPerDay: 4));
            });

        _ = webApplication.MapGet("/get-pvpc",
            static async (Pvpc.Lib.Services.PvpcCronBackgroundService pvpcCronBackgroundService) =>
                await pvpcCronBackgroundService.GetPvpc(DateTimeOffset.Now));

        _ = webApplication.MapGet("/get-photo-tags",
            static async (Photo.Lib.Data.PhotoDbCtx photoDbCtx, CancellationToken cancellationToken) =>
            {
                var tags = await photoDbCtx.Tags
                    .AsNoTracking()
                    .OrderBy(static tag => tag.Text)
                    .Select(static tag => new { tag.TagId, tag.Text, PhotoCount = tag.Photos.Count })
                    .ToListAsync(cancellationToken);

                return Results.Ok(tags);
            });

        _ = webApplication.MapGet("/get-photo-tags/{tagId:long}/photos",
            static async (long tagId, Photo.Lib.Data.PhotoDbCtx photoDbCtx, CancellationToken cancellationToken) =>
            {
                var photos = await photoDbCtx.Photos
                    .AsNoTracking()
                    .Where(photo => photo.Tags.Any(tag => tag.TagId == tagId))
                    .OrderByDescending(static photo => photo.Year)
                    .ThenBy(static photo => photo.FileName)
                    .Select(static photo => new { photo.PhotoId, photo.Year, photo.FileName })
                    .ToListAsync(cancellationToken);

                return Results.Ok(photos);
            });

        _ = webApplication.MapGet("/get-photos",
            static async (Photo.Lib.Data.PhotoDbCtx photoDbCtx, CancellationToken cancellationToken) =>
            {
                List<Photo.Lib.Entities.Photo> photos = await photoDbCtx.Photos
                    .Include(x => x.Tags)
                    .AsNoTracking()
                    .OrderByDescending(static photo => photo.Year)
                    .ThenBy(static photo => photo.FileName)
                    .ToListAsync(cancellationToken);

                return Results.Ok(photos.Select(static photo => new
                {
                    photo.PhotoId,
                    photo.Year,
                    photo.FileName,
                    Tags = photo.Tags.Select(static tag => tag.Text).OrderBy(static tag => tag, StringComparer.OrdinalIgnoreCase).ToList(),
                    HasLocation = photo.Latitude.HasValue && photo.Longitude.HasValue,
                }));
            });

        _ = webApplication.MapPut("/get-photos/{photoId:long}",
            static async (long photoId, Client.Models.PhotoUpdateRequest request, Photo.Lib.Data.PhotoDbCtx photoDbCtx, IConfiguration configuration, CancellationToken cancellationToken) =>
            {
                if (request.Year < 1
                    || string.IsNullOrWhiteSpace(request.FileName)
                    || Path.GetFileName(request.FileName) != request.FileName
                    || request.FileName.Contains('/')
                    || request.FileName.Contains('\\')
                    || request.Tags is null
                    || request.Tags.Any(string.IsNullOrWhiteSpace)
                    || FindPhotoPath(request.Year, request.FileName, configuration) is null)
                {
                    return Results.BadRequest();
                }

                Photo.Lib.Entities.Photo? photo = await photoDbCtx.Photos
                    .Include(x => x.Tags)
                    .FirstOrDefaultAsync(x => x.PhotoId == photoId, cancellationToken);
                if (photo is null)
                    return Results.NotFound();

                var requestedTagTexts = request.Tags.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                List<Photo.Lib.Entities.Tag> tags = await photoDbCtx.Tags
                    .Where(tag => requestedTagTexts.Contains(tag.Text))
                    .ToListAsync(cancellationToken);

                if (tags.Count != requestedTagTexts.Count)
                    return Results.BadRequest();

                photo.Year = request.Year;
                photo.FileName = request.FileName;
                photo.Tags.Clear();
                foreach (Photo.Lib.Entities.Tag tag in tags)
                    photo.Tags.Add(tag);

                _ = await photoDbCtx.SaveChangesAsync(cancellationToken);

                return Results.NoContent();
            });

        _ = webApplication.MapDelete("/get-photos/{photoId:long}",
            static async (long photoId, Photo.Lib.Data.PhotoDbCtx photoDbCtx, CancellationToken cancellationToken) =>
            {
                Photo.Lib.Entities.Photo? photo = await photoDbCtx.Photos
                    .FirstOrDefaultAsync(x => x.PhotoId == photoId, cancellationToken);
                if (photo is null)
                    return Results.NotFound();

                _ = photoDbCtx.Photos.Remove(photo);
                _ = await photoDbCtx.SaveChangesAsync(cancellationToken);

                return Results.NoContent();
            });

        _ = webApplication.MapGet("/get-photo-thumbnail/{photoId:long}",
            static async (long photoId, Photo.Lib.Data.PhotoDbCtx photoDbCtx, IConfiguration configuration, CancellationToken cancellationToken) =>
            {
                string? photoPath = await GetPhotoPathAsync(photoId, photoDbCtx, configuration, cancellationToken);
                if (photoPath is null)
                    return Results.NotFound();

                using MagickImage image = new(photoPath);
                if (image.Width > 320 || image.Height > 240)
                    image.Resize(320, 240);
                image.Quality = 75;
                image.Strip();
                byte[] thumbnail = image.ToByteArray(MagickFormat.Jpeg);

                return Results.File(thumbnail, "image/jpeg");
            });

        _ = webApplication.MapGet("/get-photo/{photoId:long}",
            static async (long photoId, Photo.Lib.Data.PhotoDbCtx photoDbCtx, IConfiguration configuration, CancellationToken cancellationToken) =>
            {
                string? photoPath = await GetPhotoPathAsync(photoId, photoDbCtx, configuration, cancellationToken);

                return photoPath is null
                    ? Results.NotFound()
                    : Results.File(photoPath, "image/jpeg");
            });
    }

    private static async Task<string?> GetPhotoPathAsync(
        long photoId,
        Photo.Lib.Data.PhotoDbCtx photoDbCtx,
        IConfiguration configuration,
        CancellationToken cancellationToken)
    {
        var photo = await photoDbCtx.Photos
            .AsNoTracking()
            .Where(photo => photo.PhotoId == photoId)
            .Select(static photo => new { photo.Year, photo.FileName })
            .FirstOrDefaultAsync(cancellationToken);

        return photo is null ? null : FindPhotoPath(photo.Year, photo.FileName, configuration);
    }

    private static string? FindPhotoPath(
        int year,
        string fileName,
        IConfiguration configuration)
    {
        if (Path.GetFileName(fileName) != fileName || fileName.Contains('/') || fileName.Contains('\\'))
            return null;

        Photo.Lib.Settings.PhotoSettings photoSettings = configuration
            .GetSection(nameof(Photo.Lib.Settings.PhotoSettings))
            .Get<Photo.Lib.Settings.PhotoSettings>()
            ?? throw new InvalidOperationException("Photo settings are not configured.");

        DirectoryInfo photoRoot = new(photoSettings.PhotoRootPath);

        return photoRoot.Exists
            ? photoRoot.GetDirectories()
                .Where(directory => directory.Name.Length >= 4
                    && int.TryParse(directory.Name.AsSpan(directory.Name.Length - 4), out int directoryYear)
                    && directoryYear == year)
                .Select(directory => Path.Combine(directory.FullName, fileName))
                .FirstOrDefault(File.Exists)
            : throw new DirectoryNotFoundException($"Photo directory '{photoRoot.FullName}' does not exist.");
    }
}
