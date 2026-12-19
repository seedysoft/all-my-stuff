using Microsoft.Extensions.DependencyInjection;

namespace Seedysoft.Libs.Update.Tests.Services;

public sealed class UpdaterCronBackgroundServiceTests : Infrastructure.Base.Tests.InfrastructureTestBase
{
    private Update.Services.UpdaterCronBackgroundService updaterCronBackgroundService = default!;

    //[Before(Test)]
    // TUnit0074
    // When a virtual instance hook method ([Before(Test)] / [After(Test)]) is already declared on a base class, applying the same hook attribute to an override causes the hook to be registered twice.
    // Because virtual dispatch routes both registrations to the same override, the override's body runs twice per test.
    // Remove the attribute from the override — the base class hook will still call through to the override via virtual dispatch.
    public override void SetupTest()
    {
        Dependencies.UpdateConfigurator.AddMyDependencies(AppBuilder);

        base.SetupTest();

        updaterCronBackgroundService = ServiceProvider.GetRequiredService<Update.Services.UpdaterCronBackgroundService>();
    }
    //[After(Test)]
    // TUnit0074
    // When a virtual instance hook method ([Before(Test)] / [After(Test)]) is already declared on a base class, applying the same hook attribute to an override causes the hook to be registered twice.
    // Because virtual dispatch routes both registrations to the same override, the override's body runs twice per test. Remove the attribute from the override — the base class hook will still call through to the override via virtual dispatch.
    public override void CleanupTest()
    {
        updaterCronBackgroundService?.Dispose();

        base.CleanupTest();
    }

    [Test]
    public async Task GetLatestReleaseFromGithubAsyncTest()
    {
        try
        {
            Octokit.Release? release = await updaterCronBackgroundService.GetLatestReleaseFromGithubAsync();
            _ = await Assert.That(release).IsNotNull();

            var RelaseVersion = new Version(release.Name);
            _ = await Assert.That(RelaseVersion < new Version(DateTime.UtcNow.ToString("yy.Mdd.Hmm.ss"))).IsTrue();
        }
        catch (Octokit.RateLimitExceededException ex)
        {
            _ = await Assert.That(ex.Message.Contains("API rate limit exceeded", StringComparison.InvariantCultureIgnoreCase)).IsTrue();
        }
    }

    //[Fact]
    //public async Task DownloadLatestReleaseAssetTest()
    //{
    //    Enums.UpdateResults updateResult = await updaterCronBackgroundService.DownloadLatestReleaseAsset(TestContext.Current?.Execution.CancellationToken??CancellationToken.None);
    //    Assert.Equal(Enums.UpdateResults.Ok, updateResult);
    //}
}
