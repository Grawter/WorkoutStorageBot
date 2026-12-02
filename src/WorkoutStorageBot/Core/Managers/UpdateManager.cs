using Microsoft.Extensions.Logging;
using Telegram.Bot.Types;
using WorkoutStorageBot.Application.Configuration;
using WorkoutStorageBot.BusinessLogic.Consts;
using WorkoutStorageBot.BusinessLogic.Handlers.MainHandlers;
using WorkoutStorageBot.BusinessLogic.Helpers.Access;
using WorkoutStorageBot.BusinessLogic.Helpers.Updates;
using WorkoutStorageBot.BusinessLogic.Repositories;
using WorkoutStorageBot.Core.Consts;
using WorkoutStorageBot.Core.Handlers.Abstraction;
using WorkoutStorageBot.Core.Helpers;
using WorkoutStorageBot.Core.Managers;
using WorkoutStorageBot.Core.Sender;
using WorkoutStorageBot.Model.DTO.HandlerData.Results;
using WorkoutStorageBot.Model.DTO.HandlerData.Results.UpdateInfo;
using WorkoutStorageModels.Entities.BusinessLogic;

namespace WorkoutStorageBot.Core.Manager
{
    internal class UpdateManager
    {
        private readonly ILogger logger;
        private readonly CancellationManager cancellationManager;
        private readonly UserInformationRepository userInformationRepository;
        private readonly List<CoreHandler> handlers;
        private readonly IBotResponseSender botResponseSender;
        private readonly ConfigurationManager configurationManager;
        private readonly AccessChecker accessChecker;

        public UpdateManager(ILogger<UpdateManager> logger,
                             CancellationManager cancellationManager,
                             UserInformationRepository userInformationRepository,
                             PrimaryUpdateHandler primaryUpdateHandler,
                             UpdateHandler updateHandler,
                             IBotResponseSender botResponseSender,
                             ConfigurationManager configurationManager,
                             AccessChecker accessChecker
                             )
        {
            this.logger = logger;

            this.cancellationManager = cancellationManager;

            this.userInformationRepository = userInformationRepository;

            this.handlers = new List<CoreHandler>()
            {
                primaryUpdateHandler,
                updateHandler,
            };

            this.botResponseSender = botResponseSender;

            this.configurationManager = configurationManager;

            this.accessChecker = accessChecker;
        }

        internal async Task ProcessUpdate(Update update, CancellationToken cancellationToken)
        {
            try
            {
                await StartProcess(update, cancellationToken);
            }
            catch (OperationCanceledException ex)
            {
                logger.LogWarning(ex, "Получен OperationCanceledException");
            }
            catch (Exception ex)
            {
                await ProcessError(ex, update, cancellationToken);
            }
        }

        private async Task StartProcess(Update update, CancellationToken cancellationToken)
        {
            HandlerResult handlerResult = new HandlerResult()
            {
                Update = update,
            };

            foreach (CoreHandler handler in handlers)
            {
                handlerResult = await handler.Process(handlerResult, cancellationToken);

                if (handlerResult is AuthorizedHandlerResult authorizedHandlerResult && authorizedHandlerResult.IsNeedSendResponse)
                {
                    if (authorizedHandlerResult.InformationSet == null)
                        throw new InvalidOperationException($"{nameof(authorizedHandlerResult.IsNeedSendResponse)} is {authorizedHandlerResult.IsNeedSendResponse}, but {nameof(authorizedHandlerResult.InformationSet)} is null");

                    await botResponseSender.SendResponse(authorizedHandlerResult.ShortUpdateInfo.ChatId, authorizedHandlerResult.InformationSet, authorizedHandlerResult.CurrentUserContext, cancellationToken);
                }

                if (handlerResult.IsNeedStopBot)
                    await StopApp(TimeSpan.FromSeconds(2), cancellationToken);

                if (handlerResult.IsNeedStopFurtherProcessing)
                    return;
            }
        }

        private async Task ProcessError(Exception ex, Update update, CancellationToken cancellationToken)
        {
            IUpdateInfo updateInfo = UpdatesHelper.GetUpdateInfo(update);

            EventId eventId = EventIDHelper.GetNextEventIdThreadSafe(CommonConsts.EventNames.RuntimeError);

            await LogRuntimeError(updateInfo, eventId, ex, cancellationToken);

            if (this.configurationManager.NotifyOwnersAboutRuntimeErrors)
                await NotifyOwnersAboutError(ex, eventId, cancellationToken);
        }

        private async Task LogRuntimeError(IUpdateInfo updateInfo, EventId eventId, Exception ex, CancellationToken cancellationToken)
        {
            if (updateInfo is ShortUpdateInfo shortUpdateInfo)
            {
                long userId = shortUpdateInfo.User.Id;

                using (this.logger.BeginScope("{TelegramUserId}", userId))
                {
                    this.logger.LogError(eventId, ex, "12");
                }

                // не отправлять EventID, если нет доступа у пользователя
                if (shortUpdateInfo.ChatId > 0 && await IsNeedSendEventIdToUser(userId, cancellationToken))
                    await botResponseSender.SendSimpleNotification(shortUpdateInfo.ChatId, $"Ошибка обработки. EventId: {eventId.Id}", cancellationToken);
            }
            else
                logger.LogError(eventId, ex, string.Empty);
        }

        private async Task<bool> IsNeedSendEventIdToUser(long userId, CancellationToken cancellationToken)
        {
            UserInformation? userInformation = await userInformationRepository.GetUserInformationWithoutTracking(userId, cancellationToken);

            return userInformation != null && accessChecker.UserHasAccess(userInformation);
        }

        private async Task NotifyOwnersAboutError(Exception ex, EventId eventId, CancellationToken cancellationToken)
        {
            string exMessage = ex.ToString();

            if (exMessage.Length > CoreConsts.Log.ShowLimit)
                exMessage = $"{exMessage.Substring(0, CoreConsts.Log.ShowLimit)}...";

            await this.botResponseSender.SendSimpleMassiveNotification(this.configurationManager.OwnersChatIDs,
                                                                       @$"Ошибка во время исполнения. EventID: {eventId.Id}
======================
{exMessage}",
                                                                       cancellationToken);
        }

        private async Task StopApp(TimeSpan timeSpan, CancellationToken cancellationToken)
        {
            if (timeSpan.TotalSeconds < 2)
                timeSpan = TimeSpan.FromSeconds(2);

            logger.LogWarning("Инициировано отключение бота");

            await Task.Delay(timeSpan, cancellationToken);

            this.cancellationManager.Cancel();
        }
    }
}