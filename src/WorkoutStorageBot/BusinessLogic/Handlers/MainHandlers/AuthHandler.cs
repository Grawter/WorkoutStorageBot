using Microsoft.Extensions.Logging;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using WorkoutStorageBot.BusinessLogic.Context.Global.ContextKeeper;
using WorkoutStorageBot.BusinessLogic.Context.Global.LimitsKeeper;
using WorkoutStorageBot.BusinessLogic.Context.Session;
using WorkoutStorageBot.BusinessLogic.Context.StepStore;
using WorkoutStorageBot.BusinessLogic.Enums;
using WorkoutStorageBot.BusinessLogic.Extensions;
using WorkoutStorageBot.BusinessLogic.Helpers.Access;
using WorkoutStorageBot.BusinessLogic.Helpers.Converters;
using WorkoutStorageBot.BusinessLogic.Helpers.Updates;
using WorkoutStorageBot.BusinessLogic.Repositories;
using WorkoutStorageBot.Consts;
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
    internal class AuthHandler : UpdateHandler
    {
        private readonly ILogger logger;
        private readonly UserInformationRepository userInformationRepository;
        private readonly AccessChecker accessChecker;
        private readonly IContextKeeper contextKeeper;
        private readonly IBotResponseSender botResponseSender;

        public AuthHandler(ILogger<AuthHandler> logger,
                                    UserInformationRepository userInformationRepository,
                                    AccessChecker accessChecker,
                                    IContextKeeper contextKeeper,
                                    ILimitsKeeper limitsKeeper,
                                    IBotResponseSender botResponseSender
                                    ) 
            : base()
        {
            this.logger = logger;
            this.userInformationRepository = userInformationRepository;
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

                AuthHandlerResult authHandlerResult = CreateAuthHandlerResult(shortUpdateInfo, userContext, isNewContext);
                await EnrichAuthHandlerResult(authHandlerResult, cancellationToken);

                return authHandlerResult;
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
            UserContext? userContext = await this.contextKeeper.GetUserContext(user.Id, cancellationToken);

            if (userContext == null)
                return (await TryCreateNewContext(user, cancellationToken), true);
            else if (await this.accessChecker.UserHasAccess(userContext.UserInformation, cancellationToken))
                return (userContext, false);
            else
                return (null, false);
        }

        private async Task<UserContext?> TryCreateNewContext(User user, CancellationToken cancellationToken)
        {
            UserInformation? userInformation = await GetOrTryCreateNewUserInformation(user, cancellationToken);

            if (userInformation == null || !await this.accessChecker.UserHasAccess(userInformation, cancellationToken))
                return null;

            Roles currentRoles = this.accessChecker.GetUserRoles(userInformation);

            DTOUserInformation DTOCurrentUser = userInformation.ToDTOUserInformation();

            UserContext userContext = new UserContext(DTOCurrentUser, currentRoles);

            await this.contextKeeper.SetUserContext(user.Id, userContext, cancellationToken);

            return userContext;
        }

        private async Task<UserInformation?> GetOrTryCreateNewUserInformation(User user, CancellationToken cancellationToken)
        {
            UserInformation? userInformation = await this.userInformationRepository.GetFullUserInformationWithoutTracking(user.Id, cancellationToken);

            if (userInformation != null)
                return userInformation;

            if (!await accessChecker.GetWhiteListIsEnable(cancellationToken))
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

        private AuthHandlerResult CreateAuthHandlerResult(ShortUpdateInfo shortUpdateInfo, UserContext userContext, bool isNewContext)
        {
            return new AuthHandlerResult()
            {
                Update = shortUpdateInfo.Update,
                ShortUpdateInfo = shortUpdateInfo,
                CurrentUserContext = userContext,
                IsNewContext = isNewContext,
            };
        }

        private async Task EnrichAuthHandlerResult(AuthHandlerResult authHandlerResult, CancellationToken cancellationToken)
        {
            if (authHandlerResult.ShortUpdateInfo.IsExpectedType)
                await ProcessExpectedUpdateType(authHandlerResult, cancellationToken);
            else
                ProcessUnexpectedUpdateType(authHandlerResult);
        }

        private async Task ProcessExpectedUpdateType(AuthHandlerResult authHandlerResult, CancellationToken cancellationToken)
        {
            LoggingExpectedUpdateType(authHandlerResult.ShortUpdateInfo.User, authHandlerResult.ShortUpdateInfo.Data, authHandlerResult.ShortUpdateInfo.UpdateType);

            // Не обязательно. Чтобы не было анимации "зависание кнопки" в ТГ боте
            if (authHandlerResult.ShortUpdateInfo.UpdateType == UpdateType.CallbackQuery)
                await this.botResponseSender.AnswerCallbackQuery(authHandlerResult.Update.CallbackQuery!.Id, cancellationToken);

            if (authHandlerResult.IsNewContext)
                SetInformationSetForNewContext(authHandlerResult);
        }

        private void ProcessUnexpectedUpdateType(AuthHandlerResult authHandlerResult)
        {
            ShortUpdateInfo shortUpdateInfo = authHandlerResult.ShortUpdateInfo;

            string textUpdateType;

            if (shortUpdateInfo.UpdateType == UpdateType.Message)
                textUpdateType = $"Message/{shortUpdateInfo.MessageType}";
            else
                textUpdateType = shortUpdateInfo.UpdateType.ToString();

            string message = $"Неподдерживаемый тип сообщения: {textUpdateType}";

            EventId eventId = EventIDHelper.GetNextEventIdThreadSafe(CommonConsts.EventNames.NotSupportedUpdateType);

            authHandlerResult.InformationSet = new MessageInformationSet($"{message} | EventId: {eventId.Id}");
            authHandlerResult.IsNeedSendResponse = true;
            authHandlerResult.IsNeedStopFurtherProcessing = true;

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

        private void SetInformationSetForNewContext(AuthHandlerResult authHandlerResult)
        {
            bool hasCycle;
            hasCycle = authHandlerResult.CurrentUserContext.ActiveCycle != null ? true : false;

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
                authHandlerResult.CurrentUserContext.Navigation.SetQueryFrom(QueryFrom.Start);
                message = "Начнём";
                buttonsSet = ButtonsSet.AddCycle;
            }

            authHandlerResult.InformationSet = new MessageInformationSet(message, (buttonsSet, ButtonsSet.None));
            authHandlerResult.IsNeedSendResponse = true;
            authHandlerResult.IsNeedStopFurtherProcessing = true;
        }
    }
}