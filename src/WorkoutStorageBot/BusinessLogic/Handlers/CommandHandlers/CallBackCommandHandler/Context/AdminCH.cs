using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using Telegram.Bot.Types.Enums;
using WorkoutStorageBot.Application.Configuration;
using WorkoutStorageBot.BusinessLogic.Context.Global.ContextKeeper;
using WorkoutStorageBot.BusinessLogic.Context.Global.LimitsKeeper;
using WorkoutStorageBot.BusinessLogic.Context.Session;
using WorkoutStorageBot.BusinessLogic.Enums;
using WorkoutStorageBot.BusinessLogic.Extensions;
using WorkoutStorageBot.BusinessLogic.Helpers.CallbackQueryParser;
using WorkoutStorageBot.BusinessLogic.Helpers.Converters;
using WorkoutStorageBot.BusinessLogic.Helpers.SharedBusinessLogic;
using WorkoutStorageBot.BusinessLogic.Repositories;
using WorkoutStorageBot.Consts;
using WorkoutStorageBot.Core.Helpers;
using WorkoutStorageBot.Model.DTO.HandlerData.Command;
using WorkoutStorageBot.Model.DTO.InformationSetForSend;
using WorkoutStorageModels.Entities.Core.Logging;

namespace WorkoutStorageBot.BusinessLogic.Handlers.CommandHandlers.CallBackCommandHandler.Context
{
    internal class AdminCH : CallBackCH
    {
        private static IReadOnlyDictionary<string, Func<AdminCH, CallBackCHTools, CancellationToken, Task<IInformationSet>>> commandMap
            = new Dictionary<string, Func<AdminCH, CallBackCHTools, CancellationToken, Task<IInformationSet>>>
            {
                { "Admin", (x, y, z) => Task.FromResult(x.AdminCommand()) },
                { "Logs", (x, y, z) => Task.FromResult(x.LogsCommand()) },
                { "ShowLastLog", (x, y, z) => x.ShowLastLogCommand(y, z) },
                { "ShowLastExceptionLogs", (x, y, z) => x.ShowLastExceptionLogsCommand(y, z) },
                { "FindLogByID", (x, y, z) => Task.FromResult(x.FindLogByIDCommand(y, isEventID: false)) },
                { "FindLogByEventID", (x, y, z) => Task.FromResult(x.FindLogByIDCommand(y, isEventID: true)) },
                { "AdminUsers", (x, y, z) => Task.FromResult(x.AdminUsersCommand()) },
                { "ShowCountActiveSessions", (x, y, z) => x.ShowCountActiveSessionsCommand(y, z) },
                { "SendMessageToUser", (x, y, z) => Task.FromResult(x.SendMessageToUsersCommand(y, mode: 1)) },
                { "SendMessagesToActiveUsers", (x, y, z) => Task.FromResult(x.SendMessageToUsersCommand(y, mode: 2)) },
                { "SendMessagesToAllUsers", (x, y, z) => Task.FromResult(x.SendMessageToUsersCommand(y, mode: 3)) },
                { "СhangeUserLimitsMods", (x, y, z) => Task.FromResult(x.ChangeUserLimitsModsCommand(y)) },
                { "ChangeUserState", (x, y, z) => Task.FromResult(x.ChangeUserStateCommand(y)) },
                { "DeleteUser", (x, y, z) => Task.FromResult(x.DeleteUserCommand(y)) },
                { "ShowStartedConfiguration", (x, y, z) => Task.FromResult(x.ShowStartedConfigurationCommand()) },
                { "ShowCurrentConfiguration", (x, y, z) => x.ShowCurrentConfigurationCommand(z) },
                { "ChangeLimitsMods", (x, y, z) => x.ChangeLimitsModsCommand(y, z) },
                { "ChangeWhiteListMode", (x, y, z) => x.ChangeWhiteListModeCommand(z) },
                { "DisableBot", (x, y, z) => Task.FromResult(x.DisableBotCommand(y)) },
            };

        private ILogger Logger { get; }
        private LogsRepository LogsRepository { get; }
        private IContextKeeper ContextKeeper { get; }
        private ILimitsKeeper LimitsKeeper { get; }
        private ConfigurationManager ConfigurationManager { get; }
        private TimeProvider TimeProvider { get; }

        public AdminCH(ILogger<AdminCH> logger, 
                       LogsRepository logsRepository,
                       IContextKeeper contextKeeper,
                       ILimitsKeeper LimitsKeeper,
                       ConfigurationManager configurationManager,
                       TimeProvider timeProvider
                       ) 
            : base()
        {
            this.Logger = logger;
            this.LogsRepository = logsRepository;
            this.ContextKeeper = contextKeeper;
            this.LimitsKeeper = LimitsKeeper;
            this.ConfigurationManager = configurationManager;
            this.TimeProvider = timeProvider;
        }

        protected override async Task<IInformationSet> GetInformationSet(CommandHandlerTools commandHandlerTools, CancellationToken cancellationToken)
        {
            CallBackCHTools callBackCHTools = (CallBackCHTools)commandHandlerTools;
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            if (AccessDenied(currentUserContext, out IInformationSet ? informationSet))
                return informationSet;

            CallbackQueryParser callbackQueryParser = callBackCHTools.CallbackQueryParser;

            Func<AdminCH, CallBackCHTools, CancellationToken, Task<IInformationSet>> selectedCommand = GetSelectedCommand(callbackQueryParser.SubDirection);

            informationSet = await selectedCommand(this, callBackCHTools, cancellationToken);

            CheckInformationSet(informationSet, callbackQueryParser.Direction, callbackQueryParser.SubDirection);

            return informationSet;
        }

        protected Func<AdminCH, CallBackCHTools, CancellationToken, Task<IInformationSet>> GetSelectedCommand(string subDirection)
            => commandMap.GetValueOrDefault(subDirection)
                ?? throw new NotImplementedException($"Неожиданный callbackQueryParser.SubDirection: {subDirection}");

        private IInformationSet AdminCommand()
        {
            ResponseTextBuilder responseTextBuilder = new ResponseTextBuilder("Выберите интересующее действие с админкой");
            (ButtonsSet, ButtonsSet) buttonsSets = (ButtonsSet.Admin, ButtonsSet.Main);

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private IInformationSet LogsCommand()
        {
            ResponseTextBuilder responseTextBuilder = new ResponseTextBuilder("Выберите интересующее действие с логами");
            (ButtonsSet, ButtonsSet) buttonsSets = (ButtonsSet.AdminLogs, ButtonsSet.Admin);

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private async Task<IInformationSet> ShowLastLogCommand(CallBackCHTools callBackCHTools, CancellationToken cancellationToken)
        {
            TimeZoneInfo timeZone = TimeHelper.GetTimeZoneInfo(callBackCHTools.HandlerResult.CurrentUserContext.UserInformation.TimeZoneId);

            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets = (ButtonsSet.AdminLogs, ButtonsSet.Admin);

            Log? lastLog = await this.LogsRepository.GetLastLogs(1).FirstOrDefaultAsync(cancellationToken);

            if (lastLog == null)
                responseTextBuilder = new ResponseTextBuilder("Логов не найдено", "Выберите интересующее действие с логами");
            else
            {
                string logStr = LogFormatter.ConvertLogToStr(lastLog, timeZone);

                responseTextBuilder = new ResponseTextBuilder("Последний лог:", logStr, "Выберите интересующее действие с логами");
            }

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets, ParseMode.None);

            return informationSet;
        }

        private async Task<IInformationSet> ShowLastExceptionLogsCommand(CallBackCHTools callBackCHTools, CancellationToken cancellationToken)
        {
            TimeZoneInfo timeZone = TimeHelper.GetTimeZoneInfo(callBackCHTools.HandlerResult.CurrentUserContext.UserInformation.TimeZoneId);

            Log? lastErrorLog = await this.LogsRepository.GetLastLogs(LogLevel.Error.ToString(), 1).FirstOrDefaultAsync(cancellationToken);
            Log? lastCriticalLog = await this.LogsRepository.GetLastLogs(LogLevel.Critical.ToString(), 1).FirstOrDefaultAsync(cancellationToken);

            List<Log?> exceptionLogs = new List<Log?>() { lastErrorLog, lastCriticalLog };

            bool isNotFirstStr = false;
            StringBuilder sb = new StringBuilder();
            foreach (Log? exceptionLog in exceptionLogs)
            {
                if (exceptionLog != null)
                {
                    if (isNotFirstStr)
                        sb.AppendLine("======================");

                    string logStr = LogFormatter.ConvertLogToStr(exceptionLog, timeZone, 1000);

                    sb.AppendLine(logStr);

                    isNotFirstStr = true;
                }
            }

            if (sb.Length < 1)
                sb.AppendLine("Логов не найдено");

            ResponseTextBuilder responseTextBuilder = new ResponseTextBuilder("Последние ошибочные логи:", sb.ToString(), "Выберите интересующее действие с логами");
            (ButtonsSet, ButtonsSet) buttonsSets = (ButtonsSet.AdminLogs, ButtonsSet.Admin);

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets, ParseMode.None);

            return informationSet;
        }

        private IInformationSet FindLogByIDCommand(CallBackCHTools callBackCHTools, bool isEventID)
        {
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            string identifierType = isEventID
                             ? "eventId"
                             : "Id";

            currentUserContext.Navigation.SetMessageNavigationTarget(isEventID
                                                                            ? MessageNavigationTarget.FindLogByEventID
                                                                            : MessageNavigationTarget.FindLogByID);

            ResponseTextBuilder responseTextBuilder = new ResponseTextBuilder($"Введите {identifierType} интересующего лога:");
            (ButtonsSet, ButtonsSet) buttonsSets = (ButtonsSet.None, ButtonsSet.AdminLogs);

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private IInformationSet AdminUsersCommand()
        {
            ResponseTextBuilder responseTextBuilder = new ResponseTextBuilder("Выберите интересующее действие с пользователями");
            (ButtonsSet, ButtonsSet) buttonsSets = (ButtonsSet.AdminUsers, ButtonsSet.Admin);

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private async Task<IInformationSet> ShowCountActiveSessionsCommand(CallBackCHTools callBackCHTools, CancellationToken cancellationToken)
        {
            TimeZoneInfo timeZone = TimeHelper.GetTimeZoneInfo(callBackCHTools.HandlerResult.CurrentUserContext.UserInformation.TimeZoneId);

            int countActiveUserContexts = await this.ContextKeeper.GetUserContextsCount(cancellationToken);

            string userLocalDateTimeStr = TimeHelper.FormatUtcAsUserLocalDateTime(this.TimeProvider.GetUtcNow().UtcDateTime, timeZone, CommonConsts.Common.DateTimeFormatHoursFirst);

            ResponseTextBuilder responseTextBuilder = new ResponseTextBuilder(@$"[{userLocalDateTimeStr}]: {countActiveUserContexts.ToString().AddBold()}",
                "Выберите интересующее действие с пользователями");
            (ButtonsSet, ButtonsSet) buttonsSets = (ButtonsSet.AdminUsers, ButtonsSet.Admin);

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private IInformationSet SendMessageToUsersCommand(CallBackCHTools callBackCHTools, int mode)
        {
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            ResponseTextBuilder responseTextBuilder;

            MessageNavigationTarget messageNavigationTarget;

            switch (mode)
            {
                case 1:
                    messageNavigationTarget = MessageNavigationTarget.SendMessageToUser;
                    responseTextBuilder = new ResponseTextBuilder($"Введите сообщение для отправки пользователю", "Пример: [UserID/@TestUser]-[Сообщение]");
                    break;

                case 2:
                    messageNavigationTarget = MessageNavigationTarget.SendMessagesToActiveUsers;
                    responseTextBuilder = new ResponseTextBuilder($"Введите сообщение для отправки его всем пользователям с активной сессией");
                    break;

                case 3:
                    messageNavigationTarget = MessageNavigationTarget.SendMessagesToAllUsers;
                    responseTextBuilder = new ResponseTextBuilder($"Введите сообщение для отправки его всем пользователям из БД");
                    break;

                default:
                    throw new NotImplementedException($"Неожиданный тип отправки сообщения из админки: {mode}");
            }

            currentUserContext.Navigation.SetMessageNavigationTarget(messageNavigationTarget);

            (ButtonsSet, ButtonsSet) buttonsSets = (ButtonsSet.None, ButtonsSet.AdminUsers);

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private IInformationSet ChangeUserStateCommand(CallBackCHTools callBackCHTools)
        {
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            currentUserContext.Navigation.SetMessageNavigationTarget(MessageNavigationTarget.ChangeUserState);

            ResponseTextBuilder responseTextBuilder = new ResponseTextBuilder("Изменение black/white list у пользователя:", $"Введите [UserID/@TestUser]-[bl/wl]");
            (ButtonsSet, ButtonsSet) buttonsSets = (ButtonsSet.None, ButtonsSet.AdminUsers);

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private IInformationSet DeleteUserCommand(CallBackCHTools callBackCHTools)
        {
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            currentUserContext.Navigation.SetMessageNavigationTarget(MessageNavigationTarget.DeleteUser);

            ResponseTextBuilder responseTextBuilder = new ResponseTextBuilder("Удаление пользователя:", "Внимание, пользователь будет удалён без возможности восстановления!".AddBold(), $"Введите [UserID/@TestUser]");
            (ButtonsSet, ButtonsSet) buttonsSets = (ButtonsSet.None, ButtonsSet.AdminUsers);

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private IInformationSet ShowStartedConfigurationCommand()
        {
            string serializedConfigurationData = this.ConfigurationManager.GetSerializedStartedConfigurationData().RemoveTags();

            ResponseTextBuilder responseTextBuilder = new ResponseTextBuilder(@$"Стартовая настройка:
{serializedConfigurationData}", "Выберите интересующее действие");

            (ButtonsSet, ButtonsSet) buttonsSets = (ButtonsSet.Admin, ButtonsSet.Main);

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private async Task<IInformationSet> ShowCurrentConfigurationCommand(CancellationToken cancellationToken)
        {
            string serializedConfigurationData = (await this.ConfigurationManager.GetSerializedCurrentConfigurationData(cancellationToken)).RemoveTags();

            ResponseTextBuilder responseTextBuilder = new ResponseTextBuilder(@$"Текущая настройка:
{serializedConfigurationData}", "Выберите интересующее действие");

            (ButtonsSet, ButtonsSet) buttonsSets = (ButtonsSet.Admin, ButtonsSet.Main);

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private async Task<IInformationSet> ChangeLimitsModsCommand(CallBackCHTools callBackCHTools, CancellationToken cancellationToken)
        {
            bool currentIsNeedLimits = await LimitsKeeper.GetIsNeedLimits(cancellationToken);

            await LimitsKeeper.SetIsNeedLimits(!currentIsNeedLimits, cancellationToken);

            bool newIsNeedLimits = await LimitsKeeper.GetIsNeedLimits(cancellationToken);

            ResponseTextBuilder responseTextBuilder =
                new ResponseTextBuilder($"Глобальный режим использования лимитов переключён в: {newIsNeedLimits.ToString().AddBold()}",
                "Выберите интересующее действие");
            (ButtonsSet, ButtonsSet) buttonsSets = (ButtonsSet.Admin, ButtonsSet.Main);

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private IInformationSet ChangeUserLimitsModsCommand(CallBackCHTools callBackCHTools)
        {
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            currentUserContext.Navigation.SetMessageNavigationTarget(MessageNavigationTarget.ChangeUserLimitsMods);

            ResponseTextBuilder responseTextBuilder = new ResponseTextBuilder("Отключение лимитов у пользователя", $"Введите [UserID/@TestUser]-[true/false]");
            (ButtonsSet, ButtonsSet) buttonsSets = (ButtonsSet.None, ButtonsSet.AdminUsers);

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private async Task<IInformationSet> ChangeWhiteListModeCommand(CancellationToken cancellationToken)
        {
            bool currentWhiteListIsEnable = await this.ConfigurationManager.GetWhiteListIsEnable(cancellationToken);

            await this.ConfigurationManager.SetWhiteListIsEnable(!currentWhiteListIsEnable, cancellationToken);

            bool newWhiteListIsEnable = await this.ConfigurationManager.GetWhiteListIsEnable(cancellationToken);

            ResponseTextBuilder responseTextBuilder = new ResponseTextBuilder($"Белый список включён: {newWhiteListIsEnable.ToString().AddBold()}",
                "Выберите интересующее действие");
            (ButtonsSet, ButtonsSet) buttonsSets = (ButtonsSet.Admin, ButtonsSet.Main);

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private IInformationSet DisableBotCommand(CallBackCHTools callBackCHTools)
        {
            IInformationSet informationSet = new MessageInformationSet("Бот отключён");

            callBackCHTools.HandlerResult.IsNeedStopBot = true;

            return informationSet;
        }

        private bool AccessDenied(UserContext currentUserContext, [NotNullWhen(true)] out IInformationSet? informationSet)
        {
            informationSet = null;

            if (!currentUserContext.IsAdmin())
            {
                informationSet = SharedCommonLogicHelper.GetAccessDeniedMessageInformationSet();

                return true;
            }
                
            return false;
        }
    }
}