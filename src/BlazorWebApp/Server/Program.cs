using Microsoft.EntityFrameworkCore;
using Seedysoft.Libs.Infrastructure.Extensions;

namespace Seedysoft.BlazorWebApp.Server;

public class Program
{
    [STAThread]
    public static async Task Main(string[] args)
    {
        WebApplicationBuilder webApplicationBuilder = CreateHostBuilder(args);

        WebApplication webApplication = webApplicationBuilder.Build();

        // Configure the HTTP request pipeline.
        if (!webApplication.Environment.IsDevelopment())
            _ = webApplication.UseExceptionHandler("/Error");

        // https://learn.microsoft.com/en-us/aspnet/core/fundamentals/servers/kestrel/security-considerations?view=aspnetcore-10.0#security-checklist
        _ = webApplication.UseHostFiltering();      // Validate Host header
        _ = webApplication.UseHttpsRedirection();   // Redirect HTTP -> HTTPS
        _ = webApplication.UseHsts();               // Add Strict-Transport-Security
        _ = webApplication.UseRateLimiter();        // Rate limiting
        //_ = webApplication.UseCors();               // CORS (if needed)
        //_ = webApplication.UseAuthentication();
        //_ = webApplication.UseAuthorization();

        _ = webApplication
            .UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true)
            .UseAntiforgery();

        _ = webApplication.MapStaticAssets();

        _ = webApplication.MapRazorComponents<Components.App>()
            .AddInteractiveServerRenderMode()
            .AddInteractiveWebAssemblyRenderMode()
            .AddAdditionalAssemblies([
                typeof(Libs.MapRazorClassLibrary.MapComponent).Assembly,
                typeof(Client._Imports).Assembly,
            ]);

        ConfigureMaps(webApplication);

        using (IServiceScope serviceScope = webApplication.Services.CreateScope())
        {
            serviceScope.ServiceProvider.GetRequiredService<Libs.Infrastructure.DbContexts.DbCtx>().Database.Migrate();
            serviceScope.ServiceProvider.GetRequiredService<Photo.Lib.DbContexts.PhotoCtx>().Database.Migrate();
        }

        await webApplication.RunAsync();
    }

    private static WebApplicationBuilder CreateHostBuilder(string[] args)
    {
        Libs.Infrastructure.ProgramBase.ObtainCommandLineArgs(args);

        WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder(args);

        // TODO         Learn how it works
        _ = webApplicationBuilder.Configuration.AddInMemoryCollection(Libs.Core.Models.Config.RuntimeSettings.GetValues(Libs.Infrastructure.ProgramBase.Settings));

        _ = webApplicationBuilder.AddAllMyDependencies();
        Libs.Infrastructure.Dependencies.InfrastructureConfigurator.AddDbContexts(webApplicationBuilder);
        Photo.Lib.Dependencies.PhotoLibConfigurator.AddDbContexts(webApplicationBuilder);

        // Add services to the container.
        _ = webApplicationBuilder.Services.AddRazorComponents()
            .AddInteractiveServerComponents()
            .AddInteractiveWebAssemblyComponents();

        _ = webApplicationBuilder.Services.ConfigureHttpJsonOptions(static configureOptions =>
        {
            configureOptions.SerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
            configureOptions.SerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
            configureOptions.SerializerOptions.ReadCommentHandling = System.Text.Json.JsonCommentHandling.Skip;
        });

        /*
         * It would be great if the code below could be accomplished by configuration. I do not know how. Now it is hard-coded.
         */
        _ = webApplicationBuilder.WebHost.ConfigureKestrel(static kestrelServerOptions =>
        {
            kestrelServerOptions.ConfigureHttpsDefaults(static httpsConnectionAdapterOptions =>
            {
                /*
                    If we want to check or customize client-certificate validation we can use the callback below.
                */
                //httpsConnectionAdapterOptions.ClientCertificateValidation = (certificate, chain, sslPolicyErrors) =>
                //{
                //	return sslPolicyErrors == SslPolicyErrors.None;
                //};

                //httpsConnectionAdapterOptions.OnAuthenticate = static (_, sslServerAuthenticationOptions) =>
                //{
                //    if (!sslServerAuthenticationOptions.ClientCertificateRequired)
                //        return;

                //    if (sslServerAuthenticationOptions.ServerCertificate is not X509Certificate2 serverCertificate)
                //        throw new InvalidOperationException("The server-certificate is invalid.");

                //    sslServerAuthenticationOptions.CertificateChainPolicy = new X509ChainPolicy
                //    {
                //        /*
                //            RevocationMode = X509RevocationMode.NoCheck
                //            We only set this value because we are using certificates created by ourselves. The default value for RevocationMode is X509RevocationMode.Online
                //            and that value should be used when using "real" certificates. If we use X509RevocationMode.Online when using the certificates in this solution we
                //            will get client-certificate validation errors.
                //        */
                //        RevocationMode = X509RevocationMode.NoCheck,
                //        /*
                //            TrustMode = X509ChainTrustMode.System
                //            We use the system for trust. As we have imported the intermediate- and root-certificates to the container it should work. The other value
                //            is X509ChainTrustMode.CustomRootTrust. I do not know what is required to do when using that value. But using the system-trust feels more safe.
                //        */
                //        TrustMode = X509ChainTrustMode.System
                //    };

                //    SslCertificateTrust? sslCertificateTrust;
                //    if (OperatingSystem.IsWindows())
                //    {
                //        /*
                //            On Windows we can only set the SSL-certificate-trust to the LocalMachine store. If not we get an exception.

                //            System.PlatformNotSupportedException: 'Only LocalMachine stores are supported on Windows.':

                //            #if TARGET_WINDOWS
                //                if (sendTrustInHandshake && store.Location != StoreLocation.LocalMachine)
                //                {
                //                    throw new PlatformNotSupportedException(SR.net_ssl_trust_store);
                //                }
                //            #endif
                //        */
                //        using var store = new X509Store("Store-bc8fd192-bb7a-41a1-b470-b2c356aac15b", StoreLocation.LocalMachine);
                //        // This store must have been set up in the Windows Certificate Manager. You can set it upp with .windows-certificate-management/Setup in this solution.
                //        store.Open(OpenFlags.ReadOnly);

                //        sslCertificateTrust = SslCertificateTrust.CreateForX509Store(store, true);
                //    }
                //    else
                //    {
                //        var certificates = new X509Certificate2Collection();
                //        certificates.ImportFromPemFile("/etc/ssl/certs/intermediate-1.crt");
                //        certificates.ImportFromPemFile("/etc/ssl/certs/intermediate-2.crt");

                //        sslCertificateTrust = SslCertificateTrust.CreateForX509Collection(certificates, true);
                //    }

                //    sslServerAuthenticationOptions.ServerCertificateContext = SslStreamCertificateContext.Create(serverCertificate, null, false, sslCertificateTrust);
                //};
            });
            /*
                The commented code below is another way to set the trust list. But then we have to build the whole SslServerAuthenticationOptions-instance and the
                configuration from appsettings.json will not work.
            */
            //kestrelServerOptions.ConfigureEndpointDefaults(listenOptions =>
            //{
            //	listenOptions.UseHttps((sslStream, sslClientHelloInfo, state, cancellationToken) =>
            //	{
            //		var sslServerAuthenticationOptions = new SslServerAuthenticationOptions();

            //		// ... build the SslServerAuthenticationOptions-instance as you like.

            //		return new ValueTask<SslServerAuthenticationOptions>(sslServerAuthenticationOptions);
            //	}, null);
            //});
        });

        return webApplicationBuilder;
    }

    private static void ConfigureMaps(WebApplication webApplication)
    {
        _ = webApplication
            .MapGet("/is-time-to-charge", static async (Pvpc.Lib.Services.PvpcCronBackgroundService pvpcCronBackgroundService) =>
            {
                return await pvpcCronBackgroundService.IsTimeToChargeAsync(
                    timeToCheckDateTimeOffset: DateTimeOffset.Now,
                    tuyaManagerSettings: Pvpc.Lib.Settings.TuyaManagerSettings.GetDefault(chargingHoursPerDay: 4));
            });

        _ = webApplication
            .MapGet("/get-pvpc", static async (Pvpc.Lib.Services.PvpcCronBackgroundService pvpcCronBackgroundService) =>
                await pvpcCronBackgroundService.GetPvpc(DateTimeOffset.Now));

        _ = webApplication
            .MapGet("/get-photo-tags", static async (Photo.Lib.DbContexts.PhotoCtx photoCtx, CancellationToken cancellationToken) =>
            {
                var tags = await photoCtx.Tags
                    .OrderBy(static tag => tag.Text)
                    .Select(static tag => new { tag.TagId, tag.Text, PhotoCount = tag.Photos.Count })
                    .ToListAsync(cancellationToken);

                return Results.Ok(tags);
            });

        _ = webApplication
            .MapGet("/get-photo-tags/{tagId:long}/photos", static async (long tagId, Photo.Lib.DbContexts.PhotoCtx photoCtx, CancellationToken cancellationToken) =>
            {
                var photos = await photoCtx.Photos
                    .AsNoTracking()
                    .Where(photo => photo.Tags.Any(tag => tag.TagId == tagId))
                    .OrderByDescending(static photo => photo.Year)
                    .ThenBy(static photo => photo.FileName)
                    .Select(static photo => new { photo.PhotoId, photo.Year, photo.FileName })
                    .ToListAsync(cancellationToken);

                return Results.Ok(photos);
            });

        _ = webApplication
            .MapGet("/get-photo/{photoId:long}", static async (long photoId, Photo.Lib.DbContexts.PhotoCtx photoCtx, IConfiguration configuration, CancellationToken cancellationToken) =>
            {
                var photo = await photoCtx.Photos
                    .AsNoTracking()
                    .Where(photo => photo.PhotoId == photoId)
                    .Select(static photo => new { photo.Year, photo.FileName })
                    .FirstOrDefaultAsync(cancellationToken);

                if (photo is null || Path.GetFileName(photo.FileName) != photo.FileName || photo.FileName.Contains('/') || photo.FileName.Contains('\\'))
                    return Results.NotFound();

                Photo.Lib.Settings.PhotoSettings photoSettings = configuration
                    .GetSection(nameof(Photo.Lib.Settings.PhotoSettings))
                    .Get<Photo.Lib.Settings.PhotoSettings>()
                    ?? throw new InvalidOperationException("Photo settings are not configured.");

                DirectoryInfo photoRoot = new(photoSettings.PhotoRootPath);
                if (!photoRoot.Exists)
                    throw new DirectoryNotFoundException($"Photo directory '{photoRoot.FullName}' does not exist.");

                string? photoPath = photoRoot.GetDirectories()
                    .Where(directory => directory.Name.Length >= 4
                        && int.TryParse(directory.Name.AsSpan(directory.Name.Length - 4), out int directoryYear)
                        && directoryYear == photo.Year)
                    .Select(directory => Path.Combine(directory.FullName, photo.FileName))
                    .FirstOrDefault(File.Exists);

                return photoPath is null
                    ? Results.NotFound()
                    : Results.File(photoPath, "image/jpeg");
            });
    }
}
