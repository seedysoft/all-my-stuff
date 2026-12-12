using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Seedysoft.Libs.Core.Extensions;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.InlineQueryResults;
using Telegram.Bot.Types.ReplyMarkups;

namespace Seedysoft.Libs.TelegramBot.Services;

public class TelegramHostedService : Core.NonBackgroundServiceBase, Microsoft.Extensions.Hosting.IHostedService
{
    private readonly ILogger<TelegramHostedService> Logger;
    private readonly TelegramBotClient LocalTelegramBotClient;

    public Settings.TelegramBotSettings Settings { get; private init; }

    public TelegramHostedService(IServiceProvider serviceProvider) : base(serviceProvider)
    {
        Logger = ServiceProvider.GetRequiredService<ILogger<TelegramHostedService>>();

        Settings = ServiceProvider.GetRequiredService<IConfiguration>()
            .GetSection(nameof(TelegramBot.Settings.TelegramBotSettings)).Get<Settings.TelegramBotSettings>()!;

        TelegramBotClientOptions telegramBotClientOptions = new(Settings.CurrentBot.FullToken);

        LocalTelegramBotClient = new TelegramBotClient(telegramBotClientOptions);
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (System.Diagnostics.Debugger.IsAttached)
            System.Diagnostics.Debugger.Break();

        if (Logger.IsEnabled(LogLevel.Information))
            Logger.LogInformation("Called {ApplicationName} version {Version}", GetType().FullName, System.Reflection.Assembly.GetExecutingAssembly().GetName().Version);

        BotCommand[] Commands = GetMyCommands();

        _ = StartReceivingAsync(Commands, cancellationToken);

        await Task.CompletedTask;

        static BotCommand[] GetMyCommands()
        {
            return [.. Enum.GetValues<Enums.BotActionName>().
                Select(static x => new BotCommand()
                {
                    Command = x.ToString(),
                    Description = x.GetEnumDescription(),
                })];
        }
    }
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (Logger.IsEnabled(LogLevel.Information))
            Logger.LogInformation("End {ApplicationName}", GetType().FullName);

        await Task.CompletedTask;
    }

    private async Task StartReceivingAsync(
        IReadOnlyList<BotCommand>? myCommands,
        CancellationToken stoppingToken)
    {
        Settings.CurrentBot.SetMe(await LocalTelegramBotClient.GetMe(stoppingToken));

        if (myCommands is not null)
        {
            //TelegramBotClient.DeleteMyCommandsAsync
            await LocalTelegramBotClient.SetMyCommands(
                commands: myCommands,
                cancellationToken: stoppingToken);
        }

        // StartReceiving does not block the caller thread. Receiving is done on the ThreadPool.
        ReceiverOptions OptionsReceiver = new()
        {
            AllowedUpdates = default,
            DropPendingUpdates = default,
            Limit = default,
            Offset = default,
        };
        //Enums.UpdateType[] UpdatesAllowed = { Enums.UpdateType.Message | Enums.UpdateType.Unknown };
        //receiverOptions.AllowedUpdates = UpdatesAllowed;

        LocalTelegramBotClient.StartReceiving(
            updateHandler: HandleUpdateAsync,
            errorHandler: HandleErrorAsync,
            receiverOptions: OptionsReceiver,
            cancellationToken: stoppingToken);
    }

    private async Task HandleErrorAsync(
        ITelegramBotClient botClient,
        Exception exception,
        HandleErrorSource handleErrorSource,
        CancellationToken cancellationToken)
    {
        // TODO         Cuando se cae la conexión, evitar que llene los logs

        switch (exception)
        {
            case ApiRequestException apiRequestException:
                if (Logger.IsEnabled(LogLevel.Error))
                    Logger.LogError("Telegram API Error:\n[{ErrorCode}]\n{Message}", apiRequestException.ErrorCode, apiRequestException.Message);
                break;

            case RequestException requestException:
                if (Logger.IsEnabled(LogLevel.Error))
                    Logger.LogError("Telegram API Error:\n[{HttpStatusCode}]\n{Message}", requestException.HttpStatusCode.GetValueOrDefault(), requestException.Message);
                break;

            default:
                if (Logger.IsEnabled(LogLevel.Error))
                    Logger.LogError("{ex}", exception);
                break;
        }

        await Task.CompletedTask;
    }

    private async Task HandleUpdateAsync(
        ITelegramBotClient botClient,
        Update update,
        CancellationToken cancellationToken)
    {
        try
        {
            Task handler = update.Type switch
            {
                UpdateType.CallbackQuery => BotOnCallbackQueryReceivedAsync(botClient, update.CallbackQuery!, cancellationToken),

                UpdateType.ChannelPost => BotOnMessageReceivedAsync(update.ChannelPost!, cancellationToken),

                UpdateType.ChosenInlineResult => BotOnChosenInlineResultReceivedAsync(botClient, update.ChosenInlineResult!, cancellationToken),

                UpdateType.EditedChannelPost => BotOnMessageReceivedAsync(update.EditedChannelPost!, cancellationToken),

                UpdateType.EditedMessage => BotOnMessageReceivedAsync(update.EditedMessage!, cancellationToken),

                UpdateType.InlineQuery => BotOnInlineQueryReceivedAsync(botClient, update.InlineQuery!, cancellationToken),

                UpdateType.Message => BotOnMessageReceivedAsync(update.Message!, cancellationToken),

                _ => throw new NotImplementedException(update.Type.ToString()),
            };

            await handler;
        }
        catch (Exception e) when (Logger.LogAndHandle(e, "Unexpected Error")) { }
    }

    private async Task<Message> MessageSendSimpleTextAsync(
        long to,
        string text,
        CancellationToken cancellationToken) =>
        await MessageSendTextAsync(to, text, null, cancellationToken);

    private async Task<Message> MessageSendQueryAsync(
        long to,
        string text,
        ReplyMarkup replyMarkup,
        CancellationToken cancellationToken)
    {
        if (System.Diagnostics.Debugger.IsAttached && to != Settings.KnownUserForTest.IdAsLong)
        {
            System.Diagnostics.Debugger.Break();
            to = Settings.KnownUserForTest.IdAsLong;
        }

        text = text[..Math.Min(text.Length, Core.Constants.Telegram.MessageLengthLimit)];
        ChatId ToChatId = new(to);

        try
        {
            return await LocalTelegramBotClient.SendMessage(
                chatId: ToChatId,
                text: text,
                replyMarkup: replyMarkup,
                cancellationToken: cancellationToken);
        }
        catch (ApiRequestException e) when (e.Message?.StartsWith("Bad Request: can't parse entities:", StringComparison.InvariantCultureIgnoreCase) ?? false)
        {
            // Sample:
            //  "Telegram.Bot.Exceptions.ApiRequestException: Bad Request: can't parse entities: Unexpected end tag at byte offset 4120"
            //  +  Descargar Modelo 790
            //  =  Ver más
            //  =  </form>
            // Retry without HTML
            return await LocalTelegramBotClient.SendMessage(
                chatId: ToChatId,
                text: text,
                cancellationToken: cancellationToken);
        }
    }

    internal async Task<Message> MessageSendTextAsync(
        long to,
        string text,
        ParseMode? parseMode,
        CancellationToken cancellationToken)
    {
        if (System.Diagnostics.Debugger.IsAttached && to != Settings.KnownUserForTest.IdAsLong)
        {
            System.Diagnostics.Debugger.Break();
            to = Settings.KnownUserForTest.IdAsLong;
        }

        text = text[..Math.Min(text.Length, Core.Constants.Telegram.MessageLengthLimit)];
        ChatId ToChatId = new(to);

        try
        {
            return await LocalTelegramBotClient.SendMessage(
                chatId: ToChatId,
                text: text,
                parseMode: parseMode ?? (text.ContainsHtml() ? ParseMode.Html : ParseMode.None),
                cancellationToken: cancellationToken);
        }
        catch (ApiRequestException e) when (e.Message?.StartsWith("Bad Request: can't parse entities:", StringComparison.InvariantCultureIgnoreCase) ?? false)
        {
            // Sample:
            //  "Telegram.Bot.Exceptions.ApiRequestException: Bad Request: can't parse entities: Unexpected end tag at byte offset 4120"
            //  +  Descargar Modelo 790
            //  =  Ver más
            //  =  </form>
            // Retry without HTML
            return await LocalTelegramBotClient.SendMessage(
                chatId: ToChatId,
                text: text,
                cancellationToken: cancellationToken);
        }
    }

    private static async Task<Infrastructure.Shared.Entities.Subscriber> SubscriberWithSubscriptionsGetOrCreateAsync(
        Infrastructure.Shared.Data.SharedDbCtx sharedDbCtx,
        User user,
        CancellationToken cancellationToken)
    {
        Infrastructure.Shared.Entities.Subscriber? SubscriberWithSubscriptions = await sharedDbCtx.GetSubscriberWithSubscriptionsAsync(user.Id, cancellationToken);
        if (SubscriberWithSubscriptions is null)
        {
            SubscriberWithSubscriptions = new Infrastructure.Shared.Entities.Subscriber()
            {
                Firstname = user.Username ?? user.FirstName,
                TelegramUserId = user.Id,
            };
            _ = await sharedDbCtx.Subscribers.AddAsync(SubscriberWithSubscriptions, cancellationToken);
        }

        return SubscriberWithSubscriptions;
    }

    // Process Inline Keyboard callback data
    private async Task BotOnCallbackQueryReceivedAsync(
        ITelegramBotClient botClient,
        CallbackQuery callbackQuery,
        CancellationToken cancellationToken)
    {
        if (Logger.IsEnabled(LogLevel.Debug))
            Logger.LogDebug("Received CallbackQuery: {Data}", callbackQuery.Data);

        var CallbackQueryDatas = CallbackData.Parse(callbackQuery.Data);
        string? ResponseText = (CallbackQueryDatas?.BotActionName) switch
        {
            Enums.BotActionName.email_edit => await ParseResponseTextAsync(callbackQuery, cancellationToken),

            _ => null,
        };

        _ = await botClient.EditMessageReplyMarkup(
            chatId: callbackQuery.Message!.Chat.Id,
            messageId: callbackQuery.Message!.MessageId,
            replyMarkup: InlineKeyboardMarkup.Empty(),
            cancellationToken: cancellationToken);

        //await botClient.AnswerCallbackQueryAsync(
        //    callbackQueryId: callbackQuery.Id,
        //    text: ResponseText ?? $"No he podido saber qué hacer con {callbackQuery.Data ?? "Nulo"}",
        //    showAlert: false,
        //    cancellationToken: cancellationToken);

        _ = await botClient.SendMessage(
            chatId: callbackQuery.Message!.Chat.Id,
            text: ResponseText ?? $"No he podido saber qué hacer con {callbackQuery.Data ?? "Nulo"}",
            cancellationToken: cancellationToken);

        async Task<string?> ParseResponseTextAsync(CallbackQuery callbackQuery, CancellationToken cancellationToken)
        {
            await SubscriberSetEmailAsync(ServiceProvider.GetRequiredService<Infrastructure.Shared.Data.SharedDbCtx>(), callbackQuery.Message!, null, cancellationToken);

            return "Se ha borrado su correo electrónico";
        }
    }

    private static async Task SubscriberSetEmailAsync(
        Infrastructure.Shared.Data.SharedDbCtx sharedDbCtx,
        Message message,
        System.Net.Mail.MailAddress? mailAddress,
        CancellationToken cancellationToken)
    {
        Infrastructure.Shared.Entities.Subscriber TheSubscriber = await SubscriberWithSubscriptionsGetOrCreateAsync(sharedDbCtx, message.From!, cancellationToken);

        TheSubscriber.MailAddress = mailAddress?.Address;

        _ = await sharedDbCtx.SaveChangesAsync(cancellationToken);
    }

    private async Task BotOnChosenInlineResultReceivedAsync(
        ITelegramBotClient botClient,
        ChosenInlineResult chosenInlineResult,
        CancellationToken cancellationToken)
    {
        if (Logger.IsEnabled(LogLevel.Debug))
            Logger.LogDebug("Received ChosenInlineResult: {ResultId}", chosenInlineResult.ResultId);

        _ = await botClient.SendMessage(
            chatId: chosenInlineResult.From.Id,
            text: $"Recibido {chosenInlineResult.ResultId}",
            cancellationToken: cancellationToken);
    }

    private async Task BotOnInlineQueryReceivedAsync(
        ITelegramBotClient botClient,
        InlineQuery inlineQuery,
        CancellationToken cancellationToken)
    {
        if (Logger.IsEnabled(LogLevel.Debug))
            Logger.LogDebug("Received inline query from: {Id}", inlineQuery.From.Id);

        // displayed result
        InlineQueryResult[] results = [
            new InlineQueryResultArticle(
                id: "3",
                title: "TgBots",
                inputMessageContent: new InputTextMessageContent("hello"))
            ];

        await botClient.AnswerInlineQuery(
            inlineQueryId: inlineQuery.Id,
            results: results,
            isPersonal: true,
            cacheTime: 0,
            cancellationToken: cancellationToken);
    }

    private Task BotOnMessageAutoDeleteTimerChangedReceived(
        Message message)
    {
        if (Logger.IsEnabled(LogLevel.Information))
            Logger.LogInformation("Establecido tiempo de autoborrado en {MessageAutoDeleteTime} segundos", message.MessageAutoDeleteTimerChanged!.MessageAutoDeleteTime);

        return Task.CompletedTask;
    }

    private async Task BotOnMessageDocumentReceivedAsync(
        Message message,
        CancellationToken cancellationToken)
    {
        await ChatActionSendAsync(message, ChatAction.Typing, cancellationToken);

        // TODO         Manejar todos los tipos de documentos
        //await ProcesarDocumentoConsumosAsync(message, cancellationToken);

        Task<Message>? handler = message.Caption switch
        {
            //BotCommandNames.SubirConsumos => ProcesarDocumentoConsumos(),
            _ => MessageSendTextAsync(message.Chat.Id, "No sé qué hacer con eso...", null, cancellationToken)
        };

        Message sentMessage = await handler;

        if (Logger.IsEnabled(LogLevel.Debug))
            Logger.LogDebug("The message was sent with Id: {MessageId}", sentMessage.MessageId);
    }

    private async Task BotOnMessageReceivedAsync(
        Message message,
        CancellationToken cancellationToken)
    {
        if (Logger.IsEnabled(LogLevel.Debug))
            Logger.LogDebug("Receive message type: {Type}", message.Type);

        Task handler = message.Type switch
        {
            MessageType.Document => BotOnMessageDocumentReceivedAsync(message, cancellationToken),

            MessageType.MessageAutoDeleteTimerChanged => BotOnMessageAutoDeleteTimerChangedReceived(message),

            MessageType.Text => BotOnMessageTextReceivedAsync(message, cancellationToken),

            _ => throw new NotImplementedException(message.Type.ToString()),
        };

        try
        {
            await handler;
        }
        catch (Exception e) when (Logger.LogAndHandle(e, "Unexpected Error")) { }
    }

    private async Task BotOnMessageTextReceivedAsync(
        Message message,
        CancellationToken cancellationToken)
    {
        await ChatActionSendAsync(message, ChatAction.Typing, cancellationToken);

        string FirstWordReceived = message.Text!.Split(' ').First();

        if (FirstWordReceived.StartsWith('/') &&
            Enum.TryParse(FirstWordReceived[1..].ToLowerInvariant(), out Enums.BotActionName ReceivedCommand))
        {
            await ManageCommandReceivedAsync(ServiceProvider.GetRequiredService<Infrastructure.Shared.Data.SharedDbCtx>(), message, ReceivedCommand, cancellationToken);
        }
        else if (FirstWordReceived.StartsWith("http", StringComparison.InvariantCultureIgnoreCase))
        {
            await ManageNewSubscriptionAsync(ServiceProvider.GetRequiredService<Infrastructure.Shared.Data.SharedDbCtx>(), message, FirstWordReceived, cancellationToken);
        }
        else
        {
            await ManageNoCommandReceivedAsync(message, cancellationToken);
        }
    }

    private async Task<Message> PvpcGetAsync(
        Infrastructure.Shared.Data.SharedDbCtx sharedDbCtx,
        Message message,
        CancellationToken cancellationToken)
    {
        string[]? data = message.Text!.Split(' ');
        if (data.Length < 2 || !DateTime.TryParseExact(
            data[1],
            Core.Constants.Formats.YearMonthDay,
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None,
            out DateTime dateTimeToObtain))
        {
            // Si pedimos después de las 20:30, nos devolverá los datos del día siguiente.
            dateTimeToObtain = DateTime.Now.TimeOfDay > new TimeSpan(20, 30, 00)
                ? DateTime.Today.AddDays(1) // Tomorrow
                : DateTime.Today;           // Today
        }

        await ServiceProvider.GetRequiredService<Pvpc.Lib.Services.PvpcCronBackgroundService>()
            .GetPvpcFromReeForDateAsync(dateTimeToObtain, cancellationToken);

        Infrastructure.Shared.Entities.Pvpc[]? Prices = await sharedDbCtx.Pvpcs.AsNoTracking()
            .Where(x => x.AtDateTimeOffset >= dateTimeToObtain)
            .Where(x => x.AtDateTimeOffset < dateTimeToObtain.AddDays(1))
            .ToArrayAsync(cancellationToken);

        return await MessageSendTextAsync(
            to: message.Chat.Id,
            text: MessageGetMarkdownTextForPrices(Prices),
            parseMode: ParseMode.Markdown,
            cancellationToken: cancellationToken);
    }

    private async Task<Message> MailSetAsync(
        Infrastructure.Shared.Data.SharedDbCtx sharedDbCtx,
        Message message,
        CancellationToken cancellationToken)
    {
        string ResponseText;

        string[]? data = message.Text!.Split(' ');
        if (data.Length < 2 || string.IsNullOrWhiteSpace(data[1]))
        {
            CallbackData RemoveEmailCallbackData = new(Enums.BotActionName.email_edit);
            InlineKeyboardMarkup ReplyKeyboard = new(
                InlineKeyboardButton.WithCallbackData("Sí", RemoveEmailCallbackData.ToString()));
            ResponseText = "¿Realmente quiere quitar su correo electrónico asociado?";

            return await MessageSendQueryAsync(message.Chat.Id, ResponseText, ReplyKeyboard, cancellationToken);
        }
        else
        {
            // TODO         MailSetAsync
            long TelegramUserId = message.From!.Id;
            Infrastructure.Shared.Entities.Subscriber? SubscriberWithSubscriptions = await sharedDbCtx.GetSubscriberWithSubscriptionsAsync(TelegramUserId, cancellationToken);
            if (SubscriberWithSubscriptions is null)
                return await MessageSendUsageAsync(TelegramUserId, cancellationToken);

            //Entities.Subscription? Subscription = SubscriberWithSubscriptions.Subscriptions.FirstOrDefault(x => x.Id == subscriptionId);
            //if (Subscription is null)
            //{
            //    ResponseText = $"{Constants.Emojis.FaceWithRaisedEyebrow} No estás suscrito a {subscriptionId}";
            //}
            //else
            //{
            //    _ = SubscriberWithSubscriptions.Subscriptions.Remove(Subscription);

            //    _ = await sharedDbCtx.SaveChangesAsync(cancellationToken);

            ResponseText = $"Usted se ha dado de baja correctamente";
            //}
        }

        return await MessageSendTextAsync(message.Chat.Id, ResponseText, null, cancellationToken);
    }

    private async Task<Message> MailShowAsync(
        Infrastructure.Shared.Data.SharedDbCtx sharedDbCtx,
        Message message,
        CancellationToken cancellationToken)
    {
        long TelegramUserId = message.From!.Id;

        Infrastructure.Shared.Entities.Subscriber? Subscriber = await sharedDbCtx.Subscribers.FirstOrDefaultAsync(x => x.TelegramUserId == TelegramUserId, cancellationToken);

        if (Subscriber is null)
            return await MessageSendUsageAsync(message.Chat.Id, cancellationToken);

        string TextToSend = string.IsNullOrEmpty(Subscriber.MailAddress) ? "No tiene usted correo electrónico asociado" : Subscriber.MailAddress;

        return await MessageSendTextAsync(TelegramUserId, TextToSend, null, cancellationToken);
    }

    private async Task ManageCommandReceivedAsync(
        Infrastructure.Shared.Data.SharedDbCtx sharedDbCtx,
        Message message,
        Enums.BotActionName receivedCommand,
        CancellationToken cancellationToken)
    {
        Task<Message> NextAction = receivedCommand switch
        {
            Enums.BotActionName.start => StartAsync(sharedDbCtx, message, cancellationToken),
            Enums.BotActionName.version => ShowVersionAsync(message, cancellationToken),

            Enums.BotActionName.email_show => MailShowAsync(sharedDbCtx, message, cancellationToken),
            Enums.BotActionName.email_edit => MailSetAsync(sharedDbCtx, message, cancellationToken),

            Enums.BotActionName.pvpc_fill => PvpcGetAsync(sharedDbCtx, message, cancellationToken),

            Enums.BotActionName.amaz_find => AmazFindAsync(sharedDbCtx, message, cancellationToken),

            Enums.BotActionName.subs_list => SubscriptionsListAsync(sharedDbCtx, message, cancellationToken),
            Enums.BotActionName.subs_quit => UnsubscribeAsync(sharedDbCtx, message, cancellationToken),

            _ => MessageSendUsageAsync(message.Chat.Id, cancellationToken)
        };

        Message sentMessage = await NextAction;

        if (Logger.IsEnabled(LogLevel.Debug))
            Logger.LogDebug("The message was sent with Id: {MessageId}", sentMessage.MessageId);
    }

    private Task<Message> AmazFindAsync(
        Infrastructure.Shared.Data.SharedDbCtx sharedDbCtx,
        Message message,
        CancellationToken cancellationToken)
    {
#pragma warning disable IDE0022 // Use expression body for method
        throw new NotImplementedException();
#pragma warning restore IDE0022 // Use expression body for method
    }

    private async Task ManageNewSubscriptionAsync(
        Infrastructure.Shared.Data.SharedDbCtx sharedDbCtx,
        Message message,
        string FirstWordReceived,
        CancellationToken cancellationToken)
    {
        long SenderChatId = message.Chat.Id;

        Infrastructure.Shared.Entities.WebData? webData = await sharedDbCtx.WebDatas.FirstOrDefaultAsync(x => x.WebUrl == FirstWordReceived, cancellationToken);
        if (webData is null)
        {
            webData = new Infrastructure.Shared.Entities.WebData(FirstWordReceived, $"{Core.Constants.Strings.TextForNewSubscription}{message.Date}");
            _ = await sharedDbCtx.WebDatas.AddAsync(webData, cancellationToken);

            _ = await MessageSendSimpleTextAsync(SenderChatId, "Añadida URL para seguimiento", cancellationToken);
        }

        _ = await sharedDbCtx.SaveChangesAsync(cancellationToken);

        Infrastructure.Shared.Entities.Subscriber TheSubscriber = await SubscriberWithSubscriptionsGetOrCreateAsync(sharedDbCtx, message.From!, cancellationToken);
        if (sharedDbCtx.ChangeTracker.Entries().FirstOrDefault(x => x.Entity == TheSubscriber)?.State == EntityState.Added)
            _ = await MessageSendSimpleTextAsync(SenderChatId, "Gracias por usar este bot", cancellationToken);

        Infrastructure.Shared.Entities.Subscription? TheSubscription =
            await sharedDbCtx.Subscriptions
            .FirstOrDefaultAsync(x => x.SubscriptionId == webData.SubscriptionId && x.SubscriptionName == Infrastructure.Shared.Entities.Subscription.Name.webComparer, cancellationToken);
        if (TheSubscription is null)
        {
            TheSubscription = new Infrastructure.Shared.Entities.Subscription(Infrastructure.Shared.Entities.Subscription.Name.webComparer) { SubscriptionId = webData.SubscriptionId };
            _ = await sharedDbCtx.Subscriptions.AddAsync(TheSubscription, cancellationToken);
        }

        if (!TheSubscriber!.Subscriptions.Any(x => x.SubscriptionId == webData.SubscriptionId))
        {
            TheSubscriber!.Subscriptions.Add(TheSubscription);

            _ = await MessageSendSimpleTextAsync(SenderChatId, "Recibirá actualizaciones cuando se produzcan", cancellationToken);
        }
        else
        {
            _ = await MessageSendSimpleTextAsync(SenderChatId, "Usted ya está recibiendo actualizaciones", cancellationToken);
        }

        _ = await sharedDbCtx.SaveChangesAsync(cancellationToken);
    }

    private async Task ManageNoCommandReceivedAsync(
        Message message,
        CancellationToken cancellationToken)
    {
        if (Logger.IsEnabled(LogLevel.Information))
            Logger.LogInformation("{Text}", message.Text);

        await Task.Delay(TimeSpan.FromSeconds(0.1), cancellationToken);
    }

    private async Task ChatActionSendAsync(
        Message message,
        ChatAction action,
        CancellationToken cancellationToken)
        => await LocalTelegramBotClient.SendChatAction(
            chatId: message.Chat.Id,
            action: action,
            cancellationToken: cancellationToken);

    private async Task<Message> StartAsync(
        Infrastructure.Shared.Data.SharedDbCtx sharedDbCtx,
        Message message,
        CancellationToken cancellationToken)
    {
        string[]? data = message.Text!.Split(' ');
        if (data.Length < 2 || !System.Net.Mail.MailAddress.TryCreate(data[1], out System.Net.Mail.MailAddress? mailAddress))
            mailAddress = null;

        await SubscriberSetEmailAsync(sharedDbCtx, message, mailAddress, cancellationToken);

        string responseText = $"Bienvenid@ {message.From!.Username ?? message.From!.FirstName}";

        return await MessageSendTextAsync(message.Chat.Id, responseText, null, cancellationToken);
    }

    private async Task<Message> SubscriptionsListAsync(
        Infrastructure.Shared.Data.SharedDbCtx sharedDbCtx,
        Message message,
        CancellationToken cancellationToken)
    {
        long TelegramUserId = message.From!.Id;

        string[]? Subscriptions = await SubscriberGetWebUrlsAsync(sharedDbCtx, TelegramUserId, cancellationToken);
        if (Subscriptions is null)
            return await MessageSendUsageAsync(TelegramUserId, cancellationToken);

        string TextToSend = Subscriptions.Length != 0
            ? "Estás suscrit@ a:\n" + string.Join("\n", Subscriptions.Select(static x => $"{x}"))
            : "Usted no tiene suscripciones";

        return await MessageSendTextAsync(TelegramUserId, TextToSend, null, cancellationToken);

        static async Task<string[]?> SubscriberGetWebUrlsAsync(
            Infrastructure.Shared.Data.SharedDbCtx sharedDbCtx,
            long telegramUserId,
            CancellationToken cancellationToken)
        {
            Infrastructure.Shared.Entities.Subscriber? SubscriberWithSubscriptions = await sharedDbCtx.GetSubscriberWithSubscriptionsAsync(telegramUserId, cancellationToken);
            if (SubscriberWithSubscriptions is null)
                return null;

            string[]? WebUrls = await sharedDbCtx.WebDatas
                .Where(x => SubscriberWithSubscriptions.Subscriptions.Select(y => y.SubscriptionId).Contains(x.SubscriptionId))
                .OrderBy(x => x.SubscriptionId)
                .Select(x => $"{x.SubscriptionId} ({x.WebUrl})")
                .ToArrayAsync(cancellationToken);

            return WebUrls;
        }
    }

    private async Task<Message> MessageSendUsageAsync(
        long to,
        CancellationToken cancellationToken)
    {
        BotCommand[] MyCommands = await LocalTelegramBotClient.GetMyCommands(cancellationToken: cancellationToken);

        // TODO                 Cambiar el mensaje de ayuda, incluyendo que pueden enviar direcciones http[s].
        return await MessageSendTextAsync(
            to,
            "Comandos disponibles:\n" + string.Join("\n", MyCommands.Select(static x => $"/{x.Command} {x.Description}")),
            null,
            cancellationToken);
    }

    private async Task<Message> UnsubscribeAsync(
        Infrastructure.Shared.Data.SharedDbCtx sharedDbCtx,
        Message message,
        CancellationToken cancellationToken)
    {
        string ResponseText;

        string[]? data = message.Text!.Split(' ');
        if (data.Length < 2 || !int.TryParse(data[1], out int subscriptionId))
        {
            ResponseText = $"No sé de qué suscripción quiere darse de baja {Constants.Emojis.PersonShrugging}";
        }
        else
        {
            long TelegramUserId = message.From!.Id;
            Infrastructure.Shared.Entities.Subscriber? SubscriberWithSubscriptions = await sharedDbCtx.GetSubscriberWithSubscriptionsAsync(TelegramUserId, cancellationToken);
            if (SubscriberWithSubscriptions is null)
                return await MessageSendUsageAsync(TelegramUserId, cancellationToken);

            Infrastructure.Shared.Entities.Subscription? Subscription = SubscriberWithSubscriptions.Subscriptions.FirstOrDefault(x => x.SubscriptionId == subscriptionId);
            if (Subscription is null)
            {
                ResponseText = $"{Constants.Emojis.FaceWithRaisedEyebrow} No estás suscrit@ a {subscriptionId}";
            }
            else
            {
                _ = SubscriberWithSubscriptions.Subscriptions.Remove(Subscription);

                _ = await sharedDbCtx.SaveChangesAsync(cancellationToken);

                ResponseText = $"Usted se ha dado de baja correctamente";
            }
        }

        return await MessageSendTextAsync(message.Chat.Id, ResponseText, null, cancellationToken);
    }

    //private async Task ProcesarDocumentoConsumosAsync(
    //  Message message,
    //  CancellationToken cancellationToken)
    //{
    //    using MemoryStream memoryStream = new();

    //    File? file = await _TelegramBotClient.GetInfoAndDownloadFileAsync(message.Document!.FileId, memoryStream, cancellationToken);

    //    byte[] fileBytes = memoryStream.ToArray();

    //    string[]? FileLines = System.Text.Encoding.UTF8.GetString(fileBytes).Split("\n");

    //    await GuardarConsumosEnBaseDatosAsync(FileLines!, cancellationToken);
    //}

    //public async Task GuardarConsumosEnBaseDatosAsync(
    //  string[] fileLines,
    //  CancellationToken cancellationToken)
    //{
    //    ElectricidadLib.ConsumoEnergiaActivaExportado[] Consumos = ElectricidadLib.ConsumoEnergiaActivaExportado.ParseLineas(fileLines);

    //    ElectricidadLib.ElectricidadDbContext electricidadDbContext = new();

    //    await electricidadDbContext.Consumos
    //        .Where(x => Consumos.Select(y => y.Dia).Distinct().Contains(x.Dia))
    //        .LoadAsync(cancellationToken);

    //    for (int i = 0; i < Consumos.Length; i++)
    //    {
    //        ElectricidadLib.ConsumoEnergiaActivaExportado? Consumo = Consumos[i];
    //        ElectricidadLib.ConsumoEnergiaActivaExportado? ConsumoEnBd =
    //            await electricidadDbContext.Consumos.FindAsync(new object?[] { Consumo.Cups, Consumo.Dia, Consumo.Hora }, cancellationToken);

    //        if (ConsumoEnBd is null)
    //            ConsumoEnBd = (await electricidadDbContext.Consumos.AddAsync(Consumo, cancellationToken)).Entity;

    //        ConsumoEnBd.KWh = Consumo.KWh;

    //        if (electricidadDbContext.Entry(ConsumoEnBd).State == EntityState.Modified)
    //            _ = electricidadDbContext.Update(ConsumoEnBd);
    //    }

    //    _ = await electricidadDbContext.SaveChangesAsync(cancellationToken);
    //}

    public async Task SendMessageToSubscriberAsync(
        Infrastructure.Shared.Entities.Outbox pendingMessage,
        long telegramUserId,
        CancellationToken stoppingToken)
    {
        _ = pendingMessage.SubscriptionName switch
        {
            Infrastructure.Shared.Entities.Subscription.Name.electricidad => await MessageSendTextAsync(
                to: telegramUserId,
                text: MessageGetMarkdownTextForPrices(pendingMessage.Payload.FromJson<Infrastructure.Shared.Entities.Pvpc[]>()!),
                parseMode: ParseMode.Markdown,
                cancellationToken: stoppingToken),

            Infrastructure.Shared.Entities.Subscription.Name.webComparer => await MessageSendTextAsync(
                to: telegramUserId,
                text: pendingMessage.Payload[new Range(0, Math.Min(Core.Constants.Telegram.MessageLengthLimit, pendingMessage.Payload.Length))],
                parseMode: null,
                cancellationToken: stoppingToken),

            //Subscription.Name.amazon => await TelegramService.MessageSendTextAsync(
            //    subscriber.TelegramUserId.Value,
            //    null,
            //    stoppingToken),

            _ => throw new ApplicationException($"Unexpected SubscriptionName: '{pendingMessage.SubscriptionName}?"),
        };
    }

    private static string MessageGetMarkdownTextForPrices(
        Infrastructure.Shared.Entities.Pvpc[] prices)
    {
        if (prices is null || prices.Length == 0)
            return "No hay datos";

        DateTime ObtainedDate = prices[0].AtDateTimeOffset.Date;

        int HowMany = Math.Min(6, prices.Length - 1);
        decimal Min = prices.OrderBy(static x => x.KWhPriceInEuros).Take(HowMany).Max(static x => x.KWhPriceInEuros);
        decimal Max = prices.OrderByDescending(static x => x.KWhPriceInEuros).Take(HowMany).Min(static x => x.KWhPriceInEuros);
        decimal Avg = prices.Average(static x => x.KWhPriceInEuros);

        System.Text.StringBuilder sb = new(500);
        sb = sb.AppendLine($"Media del *{ObtainedDate.ToString(Core.Constants.Formats.LongDate, Core.Constants.Globalization.CultureInfoES)}*");
        sb = sb.AppendLine($"*{Avg.ToString("N5", Core.Constants.Globalization.CultureInfoES)} € / kWh*");

        for (int i = 0; i < prices.Length; i++)
        {
            string emoji =
                prices[i].KWhPriceInEuros >= Max ? Constants.Emojis.RedCircle :
                prices[i].KWhPriceInEuros <= Min ? Constants.Emojis.GreenCircle :
                prices[i].KWhPriceInEuros <= Avg ? Constants.Emojis.YellowCircle : Constants.Emojis.OrangeCircle;

            sb = sb.AppendLine($"{prices[i].AtDateTimeOffset.Hour:00}  {emoji}  {prices[i].KWhPriceInEuros.ToString("N5", Core.Constants.Globalization.CultureInfoES)}");
        }

        return sb.ToString();
    }

    private async Task<Message> ShowVersionAsync(
        Message message
        , CancellationToken cancellationToken)
    {
        Version CurrentVersion = System.Reflection.Assembly.GetEntryAssembly()!.GetName().Version ?? new Version();

        string TextToSend = $"Current version is: {CurrentVersion}";

        long TelegramUserId = message.From!.Id;

        return await MessageSendTextAsync(TelegramUserId, TextToSend, null, cancellationToken);
    }
}
