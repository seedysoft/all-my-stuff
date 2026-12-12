using EFCore.BulkExtensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Seedysoft.Libs.Core.Extensions;

namespace Seedysoft.Outbox.Lib.Services;

public sealed class OutboxCronBackgroundService : Libs.BackgroundServices.Cron
{
    private readonly ILogger<OutboxCronBackgroundService> Logger;
    //private Settings.OutboxSettings Settings => (Settings.OutboxSettings)Config;

    public OutboxCronBackgroundService(
        IServiceProvider serviceProvider,
        Microsoft.Extensions.Hosting.IHostApplicationLifetime hostApplicationLifetime)
        : base(serviceProvider, hostApplicationLifetime)
    {
        Logger = ServiceProvider.GetRequiredService<ILogger<OutboxCronBackgroundService>>();

        Config = ServiceProvider.GetRequiredService<IConfiguration>()
            .GetSection(nameof(Settings.OutboxSettings)).Get<Settings.OutboxSettings>()!;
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
            Libs.Infrastructure.Shared.Data.SharedDbCtx sharedDbCtx = ServiceProvider.GetRequiredService<Libs.Infrastructure.Shared.Data.SharedDbCtx>();

            Libs.Infrastructure.Shared.Entities.Outbox[] PendingMessages = await sharedDbCtx.Outbox.Where(x => !x.SentAtDateTimeOffset.HasValue).ToArrayAsync(stoppingToken);

            if (PendingMessages.Length == 0)
            {
                if (Logger.IsEnabled(LogLevel.Information))
                    Logger.LogInformation("NO pending messages");
            }
            else
            {
                if (Logger.IsEnabled(LogLevel.Information))
                    Logger.LogInformation("Obtained {PendingMessages} pending messages", PendingMessages.Length);

                Libs.Infrastructure.Shared.Entities.Subscriber[]? AllSubscribers = await sharedDbCtx.Subscribers
                    .Include(x => x.Subscriptions)
                    .AsNoTracking()
                    .ToArrayAsync(stoppingToken);
                if (Logger.IsEnabled(LogLevel.Information))
                    Logger.LogInformation("Obtained {AllSubscribers} subscribers", AllSubscribers.Length);

                Libs.TelegramBot.Services.TelegramHostedService telegramHostedService =
                    ServiceProvider.GetRequiredService<Libs.TelegramBot.Services.TelegramHostedService>();

                Libs.SmtpService.Services.SmtpService smtpService =
                    ServiceProvider.GetRequiredService<Libs.SmtpService.Services.SmtpService>();

                for (int i = 0; i < PendingMessages.Length; i++)
                {
                    Libs.Infrastructure.Shared.Entities.Outbox PendingMessage = PendingMessages[i];

                    Libs.Infrastructure.Shared.Entities.Subscriber[] Subscribers = [.. AllSubscribers
                        .Where(x => x.Subscriptions.Any(s => s.SubscriptionName == PendingMessage.SubscriptionName))
                        .Where(x => PendingMessage.SubscriptionId is null || x.Subscriptions.Any(y => y.SubscriptionId == PendingMessage.SubscriptionId))];

                    for (int j = 0; j < Subscribers.Length; j++)
                    {
                        Libs.Infrastructure.Shared.Entities.Subscriber subscriber = Subscribers[j];

                        if (subscriber.TelegramUserId.HasValue)
                            await telegramHostedService.SendMessageToSubscriberAsync(PendingMessage, subscriber.TelegramUserId.Value, stoppingToken);

                        if (!string.IsNullOrEmpty(subscriber.MailAddress))
                        {
                            string Message = PendingMessage.SubscriptionName switch
                            {
                                Libs.Infrastructure.Shared.Entities.Subscription.Name.electricidad => GetHtmlBodyMail(PendingMessage.Payload),

                                Libs.Infrastructure.Shared.Entities.Subscription.Name.webComparer => PendingMessage.Payload,

                                //Subscription.Name.amazon => ,

                                _ => throw new ApplicationException($"Unexpected SubscriptionName: '{PendingMessage.SubscriptionName}'"),
                            };

                            await smtpService.SendMailAsync(
                                to: subscriber.MailAddress,
                                subject: PendingMessage.SubscriptionName.ToString(),
                                body: Message,
                                isBodyHtml: Libs.Infrastructure.Shared.Entities.Subscription.Name.electricidad == PendingMessage.SubscriptionName || Message.ContainsHtml(),
                                cancellationToken: stoppingToken);
                        }
                    }

                    PendingMessage.SentAtDateTimeOffset = DateTimeOffset.Now;

                    _ = await sharedDbCtx.SaveChangesAsync(stoppingToken);
                }
            }

            try
            {
                const int KeepDays = 20;
                DateTimeOffset dateTimeOffset = DateTimeOffset.UtcNow.AddDays(-KeepDays);
                await sharedDbCtx.BulkDeleteAsync(sharedDbCtx.Outbox.Where(x => x.SentAtDateTimeOffset < dateTimeOffset), cancellationToken: stoppingToken);
                if (Logger.IsEnabled(LogLevel.Debug))
                    Logger.LogDebug("Removed {Entities} old entities", await sharedDbCtx.SaveChangesAsync(stoppingToken));
            }
            catch (Exception BulkDeleteAsyncException) when (Logger.LogAndHandle(BulkDeleteAsyncException, "Error deleting old outbox messages")) { }
        }
        catch (Exception e) when (Logger.LogAndHandle(e, "Unexpected error")) { }
        finally { await Task.CompletedTask; }

        if (Logger.IsEnabled(LogLevel.Information))
            Logger.LogInformation("End {ApplicationName}", AppName);

        static string GetHtmlBodyMail(string payload)
        {
            IEnumerable<Libs.Infrastructure.Shared.Entities.Pvpc> entities = payload.FromJson<IEnumerable<Libs.Infrastructure.Shared.Entities.Pvpc>>()!;
            if (!entities.Any())
                return string.Empty;

            System.Text.StringBuilder sb = new(10_000);

            decimal Avg = entities.Average(x => x.KWhPriceInEuros);
            sb = sb.Append("<!DOCTYPE html><html><body><div>");
            sb = sb.Append($"<h2>Día: {entities.First().AtDateTimeOffset.Date.ToString("dd-MM-yy (dddd)", Libs.Core.Constants.Globalization.CultureInfoES.DateTimeFormat)}</h2>");
            sb = sb.Append($"<h3>Precio medio: {Avg:N5} € / Kwh</h3>");

            for (int h = 0; h < 3; h++)
            {
                sb = sb.Append("<table style='background-color:#000;padding:10px;'>");

                var RangoMediaPair = entities
                    .Where(x => x.AtDateTimeOffset.Hour < 24 - h)
                    .Select((x, i) => new
                    {
                        Rango = $"{x.AtDateTimeOffset.Hour:00}+{h + 1:0}",
                        Media = entities.Skip(i).Take(h + 1).Average(x => x.KWhPriceInEuros),
                    })
                    .OrderBy(x => x.Rango)
                    .ToArray();

                const int HowMany = 6;
                decimal Min = entities.OrderBy(x => x.KWhPriceInEuros).Take(HowMany).Max(x => x.KWhPriceInEuros);
                decimal Max = entities.OrderByDescending(x => x.KWhPriceInEuros).Take(HowMany).Min(x => x.KWhPriceInEuros);

                const int Rows = 6;
                const int Cols = 4;
                for (int row = 0; row < Rows; row++)
                {
                    sb = sb.Append("<tr>");

                    for (int col = 0; col < Cols; col++)
                    {
                        int CurrentIndex = (col * Rows) + row;
                        if (CurrentIndex >= RangoMediaPair.Length)
                        {
                            sb = sb.Append("<td></td>");
                            continue;
                        }

                        var CurrentPair = RangoMediaPair[CurrentIndex];

                        string CellPriceColor =
                            CurrentPair.Media >= Max ? "#F00" :
                            CurrentPair.Media <= Min ? "#0F0" :
                            CurrentPair.Media <= Avg ? "#FF0" : "#F90";

                        sb = sb.Append($"<td style='color:#FFF;padding:5px 5px 0px {(col == 0 ? "0" : " 20")}px;'>{CurrentPair.Rango}</td>");
                        sb = sb.Append($"<td style='color:{CellPriceColor};padding:5px 5px 0px 0px;text-align:right;'>{CurrentPair.Media:N5}</td>");
                        /*
                         * padding:10px 5px 15px 20px;
                         *      top padding is 10px
                         *      right padding is 5px
                         *      bottom padding is 15px
                         *      left padding is 20px
                         */
                    }

                    sb = sb.Append("</tr>");
                }

                sb = sb.Append("</table>");
            }

            sb = sb.Append("</div></body></html>");

            return sb.ToString();
        }
    }
}
