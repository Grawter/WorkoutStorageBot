using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using WorkoutStorageBot.Application.Configuration;
using WorkoutStorageBot.BusinessLogic.Consts;
using WorkoutStorageBot.Core.Consts;
using WorkoutStorageBot.Core.Helpers;
using WorkoutStorageBot.Core.Manager;
using WorkoutStorageBot.Core.Managers;
using WorkoutStorageBot.Core.Sender;
using WorkoutStorageBot.Model.AppContext;

namespace WorkoutStorageBot.Core.BotTools.Listener
{
    internal class BotRequestRecipient
    {
        private readonly ILogger logger;
        private readonly IServiceScopeFactory scopeFactory;
        private readonly CancellationManager cancellationManager;
        private readonly ITelegramBotClient botClient;
        private readonly IBotResponseSender botSender;
        private readonly ConfigurationManager configurationManager;

        internal CancellationToken CancellationToken => this.cancellationManager.CancellationToken;

        public BotRequestRecipient(ILogger<BotRequestRecipient> logger,
                           IServiceScopeFactory scopeFactory,
                           CancellationManager cancellationManager,
                           ITelegramBotClient botClient,
                           IBotResponseSender botSender,
                           ConfigurationManager configurationManager
                           )
        {
            this.cancellationManager = cancellationManager;
            this.logger = logger;
            this.scopeFactory = scopeFactory;
            this.botClient = botClient;
            this.botSender = botSender;
            this.configurationManager = configurationManager;
        }

        internal async Task StartReceiving()
        {
            using IServiceScope scope = this.scopeFactory.CreateScope();

            User bot = await this.botClient.GetMe(this.CancellationToken);

            if (this.configurationManager.IsNeedEnsureCreated)
                await EnsureCreatedDBAsync(scope);

            this.logger.LogInformation(EventIDHelper.GetNextEventId(CommonConsts.EventNames.StartingBot), $"Телеграм бот @{bot.Username} запущен");

            ReceiverOptions receiverOptions = new ReceiverOptions()
            {
                AllowedUpdates = this.configurationManager.IsSupportOnlyKnownTypes 
                    ? [UpdateType.Message, UpdateType.CallbackQuery]
                    : Array.Empty<UpdateType>(), // receive all update types except ChatMember related updates
                DropPendingUpdates = true,
            };

            this.botClient.StartReceiving(updateHandler: HandleUpdateAsync,
                                          errorHandler: HandleErrorAsync,
                                          receiverOptions: receiverOptions,
                                          cancellationToken: this.CancellationToken);
        }

        private async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken cancellationToken)
        {
            using IServiceScope scope = this.scopeFactory.CreateScope();

            UpdateManager updateManager = scope.ServiceProvider.GetRequiredService<UpdateManager>();

            await updateManager.ProcessUpdate(update, cancellationToken);
        }

        private async Task HandleErrorAsync(ITelegramBotClient botClient, Exception exception, CancellationToken cancellationToken)
        {
            try
            {
                using IServiceScope scope = this.scopeFactory.CreateScope();

                EventId eventId = EventIDHelper.GetNextEventIdThreadSafe(CommonConsts.EventNames.Critical);

                this.logger.LogCritical(eventId, exception, "Отключение бота после необработанной ошибки");

                string exMessage = exception.ToString();

                if (exMessage.Length > CoreConsts.Log.ShowLimit)
                    exMessage = $"{exMessage.Substring(0, CoreConsts.Log.ShowLimit - 3)}...";

                if (this.configurationManager.NotifyOwnersAboutCriticalErrors)
                    await this.botSender.SendSimpleMassiveNotification(this.configurationManager.OwnersChatIDs, 
                                                                  @$"!!!Необработанная ошибка!!!:
======================
{exMessage}",
                                                                  cancellationToken);
            }
            finally
            {
                cancellationManager.Cancel();
            }
        }

        private async Task EnsureCreatedDBAsync(IServiceScope scope)
        {
            EntityContext db = scope.ServiceProvider.GetRequiredService<EntityContext>();
            await db.Database.EnsureCreatedAsync(this.CancellationToken);
        }
    }
}