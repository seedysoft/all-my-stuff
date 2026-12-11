using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Seedysoft.Pvpc.Lib.Tests.Services;

public sealed class PvpcCronBackgroundServiceTests : Libs.Infrastructure.Shared.Tests.InfrastructureTestBase, IDisposable
{
    private readonly Lib.Services.PvpcCronBackgroundService pvpcCronBackgroundService = default!;
    private readonly Libs.Infrastructure.Shared.Entities.Pvpc[] Prices = default!;
    private readonly DateTimeOffset TimeToQuery = default!;
    private readonly decimal MinPriceAllowed = default!;
    private bool disposedValue;

    public PvpcCronBackgroundServiceTests()
    {
        Settings.PvpcSettings pvpcSettings = new()
        {
            CronExpression = "* * 30 2 *", /* Every minute, on the 30th of the month, in February. Day 30 does not exist in the selected months, so this expression never runs. */
            DelayBetweenExecutionsTimeSpan = TimeSpan.FromSeconds(1),
            TimeZoneInfo = TimeZoneInfo.Local,
            DataUrlTemplate = @"https://apidatos.ree.es/es/datos/mercados/precios-mercados-tiempo-real?start_date={0:yyyy-MM-dd}T00:00&end_date={0:yyyy-MM-dd}T23:59&time_trunc=hour&geo_limit=peninsular",
            PvpcId = "1001",
        };

        // TODO                     Maybe a Console logger????
        IServiceCollection services = new ServiceCollection();
        _ = services
            .AddSingleton(pvpcSettings)
            .AddSingleton<Microsoft.Extensions.Logging.ILogger<Lib.Services.PvpcCronBackgroundService>>(new NullLogger<Lib.Services.PvpcCronBackgroundService>());

        //AddDbContext(services);

        //PvpcService = new(
        //    services.BuildServiceProvider(),
        //    new ApplicationLifetime(new NullLogger<ApplicationLifetime>()));

        TimeToQuery = DateTimeOffset.UtcNow;
        MinPriceAllowed = 0.07M;
        Prices = [.. Enumerable.Range(0, 24)
            .Select(i => new Libs.Infrastructure.Shared.Entities.Pvpc(
                TimeToQuery.UtcDateTime.AddHours(i),
                decimal.Divide(Random.Shared.Next(40_000, 220_000), 1_000M)))];
        Prices.Last(x => x.AtDateTimeOffset <= TimeToQuery).MWhPriceInEuros = 49M; // 0.049 KWhPriceInEuros
    }

    [Test]
    public async Task IsTimeToChargeNoPricesTest()
    {
        Settings.TuyaManagerSettings tuyaManagerSettings = new()
        {
            CronExpression = Cronos.CronExpression.Hourly.ToString(),
            DelayBetweenExecutionsTimeSpan = TimeSpan.FromSeconds(1),
            TimeZoneInfo = TimeZoneInfo.Local,
            AllowChargeWhenKWhPriceInEurosIsBelowThan = decimal.MaxValue,
            ChargingHoursPerDay = 4,
        };

        bool res = Lib.Services.PvpcCronBackgroundService.IsTimeToCharge(
            [],
            TimeToQuery,
            tuyaManagerSettings,
            new NullLogger<PvpcCronBackgroundServiceTests>());

        _ = await Assert.That(res).IsFalse();
    }

    [Test]
    public async Task IsTimeToChargeAllowBelowDecimalMaxValueTest()
    {
        Settings.TuyaManagerSettings tuyaManagerSettings = new()
        {
            CronExpression = Cronos.CronExpression.Hourly.ToString(),
            DelayBetweenExecutionsTimeSpan = TimeSpan.FromSeconds(1),
            TimeZoneInfo = TimeZoneInfo.Local,
            AllowChargeWhenKWhPriceInEurosIsBelowThan = decimal.MaxValue,
            ChargingHoursPerDay = 4,
        };

        bool res = Lib.Services.PvpcCronBackgroundService.IsTimeToCharge(
            Prices,
            TimeToQuery,
            tuyaManagerSettings,
            new NullLogger<PvpcCronBackgroundServiceTests>());

        _ = await Assert.That(res).IsTrue();
    }

    [Test]
    public async Task IsTimeToChargeIfAnyPriceBelowTest()
    {
        Settings.TuyaManagerSettings tuyaManagerSettings = new()
        {
            CronExpression = Cronos.CronExpression.Hourly.ToString(),
            DelayBetweenExecutionsTimeSpan = TimeSpan.FromSeconds(1),
            TimeZoneInfo = TimeZoneInfo.Local,
            AllowChargeWhenKWhPriceInEurosIsBelowThan = MinPriceAllowed,
            ChargingHoursPerDay = 4,
        };
        bool res = Lib.Services.PvpcCronBackgroundService.IsTimeToCharge(
            Prices,
            TimeToQuery,
            tuyaManagerSettings,
            new NullLogger<PvpcCronBackgroundServiceTests>());

        _ = await Assert.That(Prices.Any(x => x.KWhPriceInEuros <= MinPriceAllowed)).IsEqualTo(res);
    }

    private void Dispose(bool disposing)
    {
        if (!disposedValue)
        {
            if (disposing)
                // dispose managed state (managed objects)
                pvpcCronBackgroundService?.Dispose();

            // free unmanaged resources (unmanaged objects) and override finalizer
            // set large fields to null
            disposedValue = true;
        }
    }

    // // override finalizer only if 'Dispose(bool disposing)' has code to free unmanaged resources
    // ~PvpcCronBackgroundServiceTests()
    // {
    //     // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
    //     Dispose(disposing: false);
    // }

    public void Dispose()
    {
        // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }
}
