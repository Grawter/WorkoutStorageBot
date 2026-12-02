using Microsoft.Extensions.Logging;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using WorkoutStorageBot.Application.Configuration;
using WorkoutStorageBot.BusinessLogic.Consts;
using WorkoutStorageBot.BusinessLogic.Context.Global;
using WorkoutStorageBot.BusinessLogic.Context.Session;
using WorkoutStorageBot.BusinessLogic.Context.StepStore;
using WorkoutStorageBot.BusinessLogic.Enums;
using WorkoutStorageBot.BusinessLogic.Extensions;
using WorkoutStorageBot.BusinessLogic.Helpers.Access;
using WorkoutStorageBot.BusinessLogic.Helpers.Converters;
using WorkoutStorageBot.BusinessLogic.Helpers.Updates;
using WorkoutStorageBot.BusinessLogic.Repositories;
using WorkoutStorageBot.Core.Handlers.Abstraction;
using WorkoutStorageBot.Core.Helpers;
using WorkoutStorageBot.Core.Sender;
using WorkoutStorageBot.Model.DTO.BusinessLogic;
using WorkoutStorageBot.Model.DTO.HandlerData.Results;
using WorkoutStorageBot.Model.DTO.HandlerData.Results.UpdateInfo;
using WorkoutStorageBot.Model.DTO.InformationSetForSend;
using WorkoutStorageModels.Entities.BusinessLogic;

namespace WorkoutStorageBot.BusinessLogic.Handlers.MainHandlers
{
    internal class PrimaryUpdateHandler : CoreHandler
    {
        private readonly ILogger logger;
        private readonly UserInformationRepository userInformationRepository;
        private readonly IContextKeeper contextKeeper;
        private readonly ConfigurationManager configurationManager;
        private readonly AccessChecker accessChecker;
        private readonly IBotResponseSender botResponseSender;

        public PrimaryUpdateHandler(ILogger<PrimaryUpdateHandler> logger,
                                    UserInformationRepository userInformationRepository,
                                    ConfigurationManager configurationManager,
                                    AccessChecker accessChecker,
                                    IContextKeeper contextKeeper,
                                    IBotResponseSender botResponseSender
                                    ) 
            : base()
        {
            this.logger = logger;
            this.userInformationRepository = userInformationRepository;
            this.configurationManager = configurationManager;
            this.accessChecker = accessChecker;
            this.contextKeeper = contextKeeper;
            this.botResponseSender = botResponseSender;
        }

        internal override async Task<HandlerResult> Process(HandlerResult handlerResult, CancellationToken cancellationToken)
        {
            IUpdateInfo updateInfo = UpdatesHelper.GetUpdateInfo(handlerResult.Update);

            if (updateInfo is UnknownUpdateInfo unknownUpdateInfo)
            {
                ProcessUnknownUpdateType(handlerResult, unknownUpdateInfo);

                return handlerResult;
            }
            else if (updateInfo is ShortUpdateInfo shortUpdateInfo)
            {
                (UserContext? userContext, bool isNewContext) = await TryGetOrCreateContext(shortUpdateInfo.User, cancellationToken);

                if (userContext == null)
                {
                    handlerResult.IsNeedStopFurtherProcessing = true;
                    return handlerResult;
                }

                PrimaryHandlerResult primaryHandlerResult = CreatePrimaryHandlerResult(shortUpdateInfo, userContext, isNewContext);
                await EnrichPrimaryHandlerResult(primaryHandlerResult, cancellationToken);

                return primaryHandlerResult;
            }
            else
                throw new InvalidOperationException($"Неожиданный тип IUpdateInfo: {updateInfo.GetType().Name}");
        }

        private void ProcessUnknownUpdateType(HandlerResult handlerResult, UnknownUpdateInfo unknownUpdateInfo)
        {
            handlerResult.IsNeedStopFurtherProcessing = true;

            logger.LogWarning($"Получен неизвестный update c типом {unknownUpdateInfo.UpdateType.ToString()}");
        }

        private async Task<(UserContext? userContext, bool isNewContext)> TryGetOrCreateContext(User user, CancellationToken cancellationToken)
        {
            UserContext? userContext = GetExistingContext(user.Id);

            if (userContext == null)
                return (await TryCreateNewContext(user, cancellationToken), true);
            else if (this.accessChecker.UserHasAccess(userContext.UserInformation))
                return (userContext, false);
            else
                return (null, false);
        }

        private UserContext? GetExistingContext(long userID)
            => this.contextKeeper.HasContext(userID)
                ? this.contextKeeper.GetContext(userID)
                : null;

        private async Task<UserContext?> TryCreateNewContext(User user, CancellationToken cancellationToken)
        {
            UserInformation? userInformation = await GetOrTryCreateNewUserInformation(user, cancellationToken);

            if (userInformation == null || !this.accessChecker.UserHasAccess(userInformation))
                return null;

            Roles currentRoles = this.accessChecker.GetUserRoles(userInformation);

            DTOUserInformation DTOCurrentUser = userInformation.ToDTOUserInformation();

            UserContext userContext = new UserContext(DTOCurrentUser, currentRoles, this.configurationManager.IsNeedLimits);

            this.contextKeeper.SetContext(user.Id, userContext);

            return userContext;
        }

        private async Task<UserInformation?> GetOrTryCreateNewUserInformation(User user, CancellationToken cancellationToken)
        {
            UserInformation? userInformation = await this.userInformationRepository.GetFullUserInformationWithoutTracking(user.Id, cancellationToken);

            if (userInformation != null)
                return userInformation;

            if (!configurationManager.WhiteListIsEnable)
            {
                userInformation = await this.userInformationRepository.CreateNewUserInformation(user, cancellationToken);

                return userInformation;
            }
            else
            {
                logger.LogWarning($"Не удалось создать нового пользователя {user.Id} ({user.Username}), т.к. включен режим белого списка");

                return default;
            }
        }

        private PrimaryHandlerResult CreatePrimaryHandlerResult(ShortUpdateInfo shortUpdateInfo, UserContext userContext, bool isNewContext)
        {
            return new PrimaryHandlerResult()
            {
                Update = shortUpdateInfo.Update,
                ShortUpdateInfo = shortUpdateInfo,
                CurrentUserContext = userContext,
                IsNewContext = isNewContext,
            };
        }

        private async Task EnrichPrimaryHandlerResult(PrimaryHandlerResult primaryHandlerResult, CancellationToken cancellationToken)
        {
            if (primaryHandlerResult.ShortUpdateInfo.IsExpectedType)
                await ProcessExpectedUpdateType(primaryHandlerResult, cancellationToken);
            else
                ProcessUnexpectedUpdateType(primaryHandlerResult);
        }

        private async Task ProcessExpectedUpdateType(PrimaryHandlerResult primaryHandledData, CancellationToken cancellationToken)
        {
            LoggingExpectedUpdateType(primaryHandledData.ShortUpdateInfo.User, primaryHandledData.ShortUpdateInfo.Data, primaryHandledData.ShortUpdateInfo.UpdateType);

            // Не обязательно. Чтобы не было анимации "зависание кнопки" в ТГ боте
            if (primaryHandledData.ShortUpdateInfo.UpdateType == UpdateType.CallbackQuery)
                await this.botResponseSender.AnswerCallbackQuery(primaryHandledData.Update.CallbackQuery!.Id, cancellationToken);

            if (primaryHandledData.IsNewContext)
                SetInformationSetForNewContext(primaryHandledData);
        }

        private void ProcessUnexpectedUpdateType(PrimaryHandlerResult primaryHandledData)
        {
            ShortUpdateInfo shortUpdateInfo = primaryHandledData.ShortUpdateInfo;

            string textUpdateType;

            if (shortUpdateInfo.UpdateType == UpdateType.Message)
                textUpdateType = $"Message/{shortUpdateInfo.MessageType}";
            else
                textUpdateType = shortUpdateInfo.UpdateType.ToString();

            string message = $"Неподдерживаемый тип сообщения: {textUpdateType}";

            EventId eventId = EventIDHelper.GetNextEventIdThreadSafe(CommonConsts.EventNames.NotSupportedUpdateType);

            primaryHandledData.InformationSet = new MessageInformationSet($"{message} | EventId: {eventId.Id}");
            primaryHandledData.IsNeedSendResponse = true;
            primaryHandledData.IsNeedStopFurtherProcessing = true;

            using (this.logger.BeginScope("{TelegramUserId}", shortUpdateInfo.User.Id))
            {
                this.logger.LogInformation(eventId, message);
            }
        }

        private void LoggingExpectedUpdateType(User user, string data, UpdateType updateType)
        {
            LogLevel logLevel = LogLevel.Information;
            string message = string.Empty;

            switch (updateType)
            {
                case UpdateType.Message:
                    message = $"Text: {data}";

                    break;

                case UpdateType.CallbackQuery:
                    message = $"CallbackQuery: {data}";

                    break;
                default:
                    message = $"Неожиданный updateType: {updateType}";
                    logLevel = LogLevel.Warning;

                    break;
            }

            EventId eventId = EventIDHelper.GetNextEventIdThreadSafe(CommonConsts.EventNames.ExpectedUpdateType);

            using (this.logger.BeginScope("{TelegramUserId}", user.Id))
            {
                this.logger.Log(logLevel, eventId, message);
            }
        }

        private void SetInformationSetForNewContext(PrimaryHandlerResult primaryHandledData)
        {
            bool hasCycle;
            hasCycle = primaryHandledData.CurrentUserContext.ActiveCycle != null ? true : false;

            string message;
            ButtonsSet buttonsSet;

            if (hasCycle)
            {
                StepInformation mainStep = StepStorage.GetMainStep();
                message = new ResponseTextBuilder("Информация о предыдущей сессии не была найдена", mainStep.Message).Build();
                buttonsSet = mainStep.ButtonsSet;
            }
            else
            {
                primaryHandledData.CurrentUserContext.Navigation.SetQueryFrom(QueryFrom.Start);
                message = "Начнём";
                buttonsSet = ButtonsSet.AddCycle;
            }

            primaryHandledData.InformationSet = new MessageInformationSet(message, (buttonsSet, ButtonsSet.None));
            primaryHandledData.IsNeedSendResponse = true;
            primaryHandledData.IsNeedStopFurtherProcessing = true;
        }
    }
}