using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using WorkoutStorageBot.Application.Configuration;
using WorkoutStorageBot.BusinessLogic.Context.Global.ContextKeeper;
using WorkoutStorageBot.BusinessLogic.Context.Global.LimitsKeeper;
using WorkoutStorageBot.BusinessLogic.Context.Session;
using WorkoutStorageBot.BusinessLogic.Enums;
using WorkoutStorageBot.BusinessLogic.Extensions;
using WorkoutStorageBot.BusinessLogic.Handlers.CommandHandlers.CallBackCommandHandler.Context;
using WorkoutStorageBot.BusinessLogic.Helpers.CallbackQueryParser;
using WorkoutStorageBot.BusinessLogic.Repositories;
using WorkoutStorageBot.Core.Extensions;
using WorkoutStorageBot.Core.Sender;
using WorkoutStorageBot.Model.DTO.BusinessLogic;
using WorkoutStorageBot.Model.DTO.HandlerData.Command;
using WorkoutStorageBot.Model.DTO.HandlerData.Results;
using WorkoutStorageBot.Model.DTO.HandlerData.Results.UpdateInfo;
using WorkoutStorageBot.Model.DTO.InformationSetForSend;
using WorkoutStorageBot.TestCommon.Builders;
using WorkoutStorageModels.AppContext;

namespace WorkoutStorageBot.IntegrationTests.Core.Handlers.CallBackCommandHandler
{
    public class AdminCHTests : IDisposable
    {
        private readonly EntityContextBuilder builder;

        private readonly EntityContext entityContext;

        private readonly Mock<IContextKeeper> contextKeeperMock;
        private readonly Mock<ILimitsKeeper> limitsKeeperMock;

        private readonly Mock<IBotResponseSender> botResponseSenderMock;
        private readonly ConfigurationManager configurationManager;
        private readonly CommandHandlerTools commandHandlerTools;

        private readonly int direction;

        private readonly AdminCH adminCH;

        private UserContext CurrentUserContext => commandHandlerTools.HandlerResult.CurrentUserContext;
        private IInformationSet InformationSet => commandHandlerTools.HandlerResult.InformationSet.ThrowIfNull();

        public AdminCHTests()
        {
            builder = new EntityContextBuilder();
            entityContext = builder.Create()
                                   .WithUserInformation()
                                   .Build();

            contextKeeperMock = new();
            limitsKeeperMock = new();
            botResponseSenderMock = new();

            Mock<ILogger<ConfigurationManager>> configurationManagerLoggerMock = new();
            Mock<ILogger<AdminCH>> adminCHLoggerMock = new();

            ConfigurationData configurationData = new ConfigurationData()
            {
                DB = new DbSettings() { ConnectionString = "data source=Database" },
                Bot = new BotSettings() { Token = "1" }
            };

            configurationManager = new ConfigurationManager(configurationManagerLoggerMock.Object, configurationData);

            DTOUserInformation DTOCurrentUser = entityContext.UsersInformation.First().ToDTOUserInformation();

            UserContext userContext = new UserContext(DTOCurrentUser, Roles.User | Roles.Admin);
            userContext.DataManager.CreateAndSetCurrentCycle("testCycle", true, DTOCurrentUser);

            Update update = new Update();

            commandHandlerTools = new CommandHandlerTools()
            {
                HandlerResult = new MainRouterHandlerResult()
                {
                    CurrentUserContext = userContext,
                    Update = update,
                    ShortUpdateInfo = new ShortUpdateInfo(update, new User(), 1, "...", UpdateType.CallbackQuery, true)
                },
            };

            LogsRepository logsRepository = new LogsRepository(entityContext);

            direction = 3;

            TimeProvider timeProvider = TimeProvider.System;

            adminCH = new AdminCH(adminCHLoggerMock.Object, logsRepository, contextKeeperMock.Object, limitsKeeperMock.Object, configurationManager, timeProvider);
        }

        [Fact]
        public async Task GetInformationSet_WithAdminSubDirectionWithoutAdminRoles_ShouldReturnExpectedIInformationSet()
        {
            // Поднимаем зависимости локально для единичного теста без админ прав

            // Arrange
            DTOUserInformation localDTOCurrentUser = entityContext.UsersInformation.First().ToDTOUserInformation();

            UserContext localUserContext = new UserContext(localDTOCurrentUser);
            localUserContext.DataManager.CreateAndSetCurrentCycle("testCycle", true, localDTOCurrentUser);

            Update update = new Update();

            // Arrange
            string subDirection = "Admin";

            CallbackQueryParser callbackQueryParser = new CallbackQueryParser($"{direction}|{subDirection}|DomainType|CallBackId");

            CallBackCHTools callBackCHTools = new CallBackCHTools()
            {
                CallbackQueryParser = callbackQueryParser,
                HandlerResult = new MainRouterHandlerResult()
                {
                    CurrentUserContext = localUserContext,
                    Update = update,
                    ShortUpdateInfo = new ShortUpdateInfo(update, new User(), 1, "...", UpdateType.CallbackQuery, true)
                },
            };


            // Act
            await adminCH.Process(callBackCHTools, TestContext.Current.CancellationToken);

            IInformationSet? informationSet = callBackCHTools.HandlerResult.InformationSet;
            informationSet.Should().NotBeNull();

            // Assert
            callBackCHTools.HandlerResult.CurrentUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
            callBackCHTools.HandlerResult.CurrentUserContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            callBackCHTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            informationSet.Message.Should().Be("Отказано в действии");
            informationSet.ButtonsSets.Should().Be((ButtonsSet.Main, ButtonsSet.None));
            informationSet.ParseMode.Should().Be(ParseMode.Html);
            informationSet.AdditionalParameters.Should().BeNull();
        }

        [Fact]
        public async Task GetInformationSet_WithAdminSubDirection_ShouldReturnExpectedIInformationSet()
        {
            // Arrange
            string subDirection = "Admin";

            CallbackQueryParser callbackQueryParser = new CallbackQueryParser($"{direction}|{subDirection}|DomainType|CallBackId");

            CallBackCHTools callBackCHTools = new CallBackCHTools()
            {
                CallbackQueryParser = callbackQueryParser,
                HandlerResult = commandHandlerTools.HandlerResult,
            };

            // Act
            await adminCH.Process(callBackCHTools, TestContext.Current.CancellationToken);

            // Assert
            CurrentUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
            CurrentUserContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            InformationSet.Message.Should().Be("Выберите интересующее действие с админкой");
            InformationSet.ButtonsSets.Should().Be((ButtonsSet.Admin, ButtonsSet.Main));
            InformationSet.ParseMode.Should().Be(ParseMode.Html);
            InformationSet.AdditionalParameters.Should().BeNull();
        }

        [Fact]
        public async Task GetInformationSet_WithLogsSubDirection_ShouldReturnExpectedIInformationSet()
        {
            // Arrange
            string subDirection = "Logs";

            CallbackQueryParser callbackQueryParser = new CallbackQueryParser($"{direction}|{subDirection}|DomainType|CallBackId");

            CallBackCHTools callBackCHTools = new CallBackCHTools()
            {
                CallbackQueryParser = callbackQueryParser,
                HandlerResult = commandHandlerTools.HandlerResult,
            };

            // Act
            await adminCH.Process(callBackCHTools, TestContext.Current.CancellationToken);

            // Assert
            CurrentUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
            CurrentUserContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            InformationSet.Message.Should().Be("Выберите интересующее действие с логами");
            InformationSet.ButtonsSets.Should().Be((ButtonsSet.AdminLogs, ButtonsSet.Admin));
            InformationSet.ParseMode.Should().Be(ParseMode.Html);
            InformationSet.AdditionalParameters.Should().BeNull();
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task GetInformationSet_WithShowLastLogSubDirection_ShouldReturnExpectedIInformationSet(bool withLogs)
        {
            // Arrange
            string subDirection = "ShowLastLog";

            CallbackQueryParser callbackQueryParser = new CallbackQueryParser($"{direction}|{subDirection}|DomainType|CallBackId");

            CallBackCHTools callBackCHTools = new CallBackCHTools() 
            { 
                CallbackQueryParser = callbackQueryParser, 
                HandlerResult = commandHandlerTools.HandlerResult 
            };

            if (withLogs)
            {
                await entityContext.Logs.AddAsync(new WorkoutStorageModels.Entities.Core.Logging.Log() 
                    { 
                        LogLevel = LogLevel.Warning.ToString(), 
                        Message = "TestLog", 
                        SourceContext = "Abc", 
                    }, TestContext.Current.CancellationToken);
                await entityContext.SaveChangesAsync(TestContext.Current.CancellationToken);
            }

            // Act
            await adminCH.Process(callBackCHTools, TestContext.Current.CancellationToken);

            // Assert
            CurrentUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
            CurrentUserContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            if (withLogs)
                InformationSet.Message.Should().Be(@"Последний лог:
======================
[1] [Warning] [] [01.01.0001 03:00:00] [Null] [Abc]:
TestLog
======================

Выберите интересующее действие с логами
");
            else
                InformationSet.Message.Should().Be(@"Логов не найдено
======================

Выберите интересующее действие с логами
");

            InformationSet.ButtonsSets.Should().Be((ButtonsSet.AdminLogs, ButtonsSet.Admin));
            InformationSet.ParseMode.Should().Be(ParseMode.None);
            InformationSet.AdditionalParameters.Should().BeNull();
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task GetInformationSet_WithShowLastExceptionLogsSubDirection_ShouldReturnExpectedIInformationSet(bool withLogs)
        {
            // Arrange
            string subDirection = "ShowLastExceptionLogs";

            CallbackQueryParser callbackQueryParser = new CallbackQueryParser($"{direction}|{subDirection}|DomainType|CallBackId");

            CallBackCHTools callBackCHTools = new CallBackCHTools() 
            { 
                CallbackQueryParser = callbackQueryParser, 
                HandlerResult = commandHandlerTools.HandlerResult 
            };

            if (withLogs)
            {
                await entityContext.Logs.AddAsync(new WorkoutStorageModels.Entities.Core.Logging.Log() 
                    { 
                        LogLevel = LogLevel.Error.ToString(), 
                        Message = "TestLog1", 
                        SourceContext = "Abc", 
                    }, TestContext.Current.CancellationToken);

                await entityContext.Logs.AddAsync(new WorkoutStorageModels.Entities.Core.Logging.Log() 
                    { 
                        LogLevel = LogLevel.Critical.ToString(), 
                        Message = "TestLog2", 
                        SourceContext = "Abc", 
                    }, TestContext.Current.CancellationToken);

                await entityContext.SaveChangesAsync(TestContext.Current.CancellationToken);
            }

            // Act
            await adminCH.Process(callBackCHTools, TestContext.Current.CancellationToken);

            // Assert
            CurrentUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
            CurrentUserContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            if (withLogs)
                InformationSet.Message.Should().Be(@"Последние ошибочные логи:
======================
[1] [Error] [] [01.01.0001 03:00:00] [Null] [Abc]:
TestLog1
======================
[2] [Critical] [] [01.01.0001 03:00:00] [Null] [Abc]:
TestLog2

======================

Выберите интересующее действие с логами
");
            else
                InformationSet.Message.Should().Be(@"Последние ошибочные логи:
======================
Логов не найдено

======================

Выберите интересующее действие с логами
");

            InformationSet.ButtonsSets.Should().Be((ButtonsSet.AdminLogs, ButtonsSet.Admin));
            InformationSet.ParseMode.Should().Be(ParseMode.None);
            InformationSet.AdditionalParameters.Should().BeNull();
        }

        [Fact]
        public async Task GetInformationSet_WithFindLogByIDSubDirection_ShouldReturnExpectedIInformationSet()
        {
            // Arrange
            string subDirection = "FindLogByID";

            CallbackQueryParser callbackQueryParser = new CallbackQueryParser($"{direction}|{subDirection}|DomainType|CallBackId");

            CallBackCHTools callBackCHTools = new CallBackCHTools() 
            { 
                CallbackQueryParser = callbackQueryParser, 
                HandlerResult = commandHandlerTools.HandlerResult 
            };
            
            // Act
            await adminCH.Process(callBackCHTools, TestContext.Current.CancellationToken);

            // Assert
            CurrentUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
            CurrentUserContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.FindLogByID);

            commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            InformationSet.Message.Should().Be(@"Введите Id интересующего лога:");
            InformationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.AdminLogs));
            InformationSet.ParseMode.Should().Be(ParseMode.Html);
            InformationSet.AdditionalParameters.Should().BeNull();
        }

        [Fact]
        public async Task GetInformationSet_WithFindLogByEventIDSubDirection_ShouldReturnExpectedIInformationSet()
        {
            // Arrange
            string subDirection = "FindLogByEventID";

            CallbackQueryParser callbackQueryParser = new CallbackQueryParser($"{direction}|{subDirection}|DomainType|CallBackId");

            CallBackCHTools callBackCHTools = new CallBackCHTools() 
            { 
                CallbackQueryParser = callbackQueryParser, 
                HandlerResult = commandHandlerTools.HandlerResult 
            };
            
            // Act
            await adminCH.Process(callBackCHTools, TestContext.Current.CancellationToken);

            // Assert
            CurrentUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
            CurrentUserContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.FindLogByEventID);

            commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            InformationSet.Message.Should().Be(@"Введите eventId интересующего лога:");
            InformationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.AdminLogs));
            InformationSet.ParseMode.Should().Be(ParseMode.Html);
            InformationSet.AdditionalParameters.Should().BeNull();
        }

        [Fact]
        public async Task GetInformationSet_WithAdminUsersSubDirection_ShouldReturnExpectedIInformationSet()
        {
            // Arrange
            string subDirection = "AdminUsers";

            CallbackQueryParser callbackQueryParser = new CallbackQueryParser($"{direction}|{subDirection}|DomainType|CallBackId");

            CallBackCHTools callBackCHTools = new CallBackCHTools() { CallbackQueryParser = callbackQueryParser, HandlerResult = commandHandlerTools.HandlerResult };
            
            // Act
            await adminCH.Process(callBackCHTools, TestContext.Current.CancellationToken);

            // Assert
            CurrentUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
            CurrentUserContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            InformationSet.Message.Should().Be("Выберите интересующее действие с пользователями");
            InformationSet.ButtonsSets.Should().Be((ButtonsSet.AdminUsers, ButtonsSet.Admin));
            InformationSet.ParseMode.Should().Be(ParseMode.Html);
            InformationSet.AdditionalParameters.Should().BeNull();
        }

        [Fact]
        public async Task GetInformationSet_WithShowCountActiveSessionsSubDirection_ShouldReturnExpectedIInformationSet()
        {
            // Arrange
            string subDirection = "ShowCountActiveSessions";

            CallbackQueryParser callbackQueryParser = new CallbackQueryParser($"{direction}|{subDirection}|DomainType|CallBackId");

            int countActiveSessions = 2;
            contextKeeperMock.Setup(x => x.GetUserContextsCount(It.IsAny<CancellationToken>())).ReturnsAsync(countActiveSessions);

            CallBackCHTools callBackCHTools = new CallBackCHTools() 
            { 
                CallbackQueryParser = callbackQueryParser, 
                HandlerResult = commandHandlerTools.HandlerResult 
            };
            
            // Act
            await adminCH.Process(callBackCHTools,TestContext.Current.CancellationToken);

            // Assert
            CurrentUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
            CurrentUserContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            InformationSet.Message.Should().Contain($"<b>{countActiveSessions}</b>").And.Contain("Выберите интересующее действие с пользователями");
            InformationSet.ButtonsSets.Should().Be((ButtonsSet.AdminUsers, ButtonsSet.Admin));
            InformationSet.ParseMode.Should().Be(ParseMode.Html);
            InformationSet.AdditionalParameters.Should().BeNull();
        }

        [Fact]
        public async Task GetInformationSet_WithSendMessageToUserSubDirection_ShouldReturnExpectedIInformationSet()
        {
            // Arrange
            string subDirection = "SendMessageToUser";

            CallbackQueryParser callbackQueryParser = new CallbackQueryParser($"{direction}|{subDirection}|DomainType|CallBackId");

            CallBackCHTools callBackCHTools = new CallBackCHTools() 
            { 
                CallbackQueryParser = callbackQueryParser, 
                HandlerResult = commandHandlerTools.HandlerResult 
            };
            
            // Act
            await adminCH.Process(callBackCHTools, TestContext.Current.CancellationToken);

            // Assert
            CurrentUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
            CurrentUserContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.SendMessageToUser);

            commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            InformationSet.Message.Should().Be(@"Введите сообщение для отправки пользователю
======================

Пример: [UserID/@TestUser]-[Сообщение]
");
            InformationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.AdminUsers));
            InformationSet.ParseMode.Should().Be(ParseMode.Html);
            InformationSet.AdditionalParameters.Should().BeNull();
        }

        [Fact]
        public async Task GetInformationSet_WithSendMessagesToActiveUsersSubDirection_ShouldReturnExpectedIInformationSet()
        {
            // Arrange
            string subDirection = "SendMessagesToActiveUsers";

            CallbackQueryParser callbackQueryParser = new CallbackQueryParser($"{direction}|{subDirection}|DomainType|CallBackId");

            CallBackCHTools callBackCHTools = new CallBackCHTools() 
            {
                CallbackQueryParser = callbackQueryParser,
                HandlerResult = commandHandlerTools.HandlerResult 
            };
            
            // Act
            await adminCH.Process(callBackCHTools, TestContext.Current.CancellationToken);

            // Assert
            CurrentUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
            CurrentUserContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.SendMessagesToActiveUsers);

            commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            InformationSet.Message.Should().Be($"Введите сообщение для отправки его всем пользователям с активной сессией");
            InformationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.AdminUsers));
            InformationSet.ParseMode.Should().Be(ParseMode.Html);
            InformationSet.AdditionalParameters.Should().BeNull();
        }

        [Fact]
        public async Task GetInformationSet_WithSendMessagesToAllUsersSubDirection_ShouldReturnExpectedIInformationSet()
        {
            // Arrange
            string subDirection = "SendMessagesToAllUsers";

            CallbackQueryParser callbackQueryParser = new CallbackQueryParser($"{direction}|{subDirection}|DomainType|CallBackId");

            CallBackCHTools callBackCHTools = new CallBackCHTools() 
            { 
                CallbackQueryParser = callbackQueryParser, 
                HandlerResult = commandHandlerTools.HandlerResult 
            };
            
            // Act
            await adminCH.Process(callBackCHTools, TestContext.Current.CancellationToken);

            // Assert
            CurrentUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
            CurrentUserContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.SendMessagesToAllUsers);

            commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            InformationSet.Message.Should().Be($"Введите сообщение для отправки его всем пользователям из БД");
            InformationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.AdminUsers));
            InformationSet.ParseMode.Should().Be(ParseMode.Html);
            InformationSet.AdditionalParameters.Should().BeNull();
        }

        [Fact]
        public async Task GetInformationSet_WithChangeUserStateSubDirection_ShouldReturnExpectedIInformationSet()
        {
            // Arrange
            string subDirection = "ChangeUserState";

            CallbackQueryParser callbackQueryParser = new CallbackQueryParser($"{direction}|{subDirection}|DomainType|CallBackId");

            CallBackCHTools callBackCHTools = new CallBackCHTools() 
            { 
                CallbackQueryParser = callbackQueryParser, 
                HandlerResult = commandHandlerTools.HandlerResult 
            };
            
            // Act
            await adminCH.Process(callBackCHTools, TestContext.Current.CancellationToken);

            // Assert
            CurrentUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
            CurrentUserContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.ChangeUserState);

            commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            InformationSet.Message.Should().Be(@$"Изменение black/white list у пользователя:
======================

Введите [UserID/@TestUser]-[bl/wl]
");
            InformationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.AdminUsers));
            InformationSet.ParseMode.Should().Be(ParseMode.Html);
            InformationSet.AdditionalParameters.Should().BeNull();
        }

        [Fact]
        public async Task GetInformationSet_WithDeleteUserSubDirection_ShouldReturnExpectedIInformationSet()
        {
            // Arrange
            string subDirection = "DeleteUser";

            CallbackQueryParser callbackQueryParser = new CallbackQueryParser($"{direction}|{subDirection}|DomainType|CallBackId");

            CallBackCHTools callBackCHTools = new CallBackCHTools() 
            { 
                CallbackQueryParser = callbackQueryParser, 
                HandlerResult = commandHandlerTools.HandlerResult 
            };
            
            // Act
            await adminCH.Process(callBackCHTools,TestContext.Current.CancellationToken);

            // Assert
            CurrentUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
            CurrentUserContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.DeleteUser);

            commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            InformationSet.Message.Should().Be(@$"Удаление пользователя:
======================
<b>Внимание, пользователь будет удалён без возможности восстановления!</b>
======================

Введите [UserID/@TestUser]
");
            InformationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.AdminUsers));
            InformationSet.ParseMode.Should().Be(ParseMode.Html);
            InformationSet.AdditionalParameters.Should().BeNull();
        }

        [Fact]
        public async Task GetInformationSet_WithShowStartedConfiguration_ShouldReturnExpectedIInformationSet()
        {
            // Arrange
            string subDirection = "ShowStartedConfiguration";

            CallbackQueryParser callbackQueryParser = new CallbackQueryParser($"{direction}|{subDirection}|DomainType|CallBackId");

            CallBackCHTools callBackCHTools = new CallBackCHTools() 
            { 
                CallbackQueryParser = callbackQueryParser, 
                HandlerResult = commandHandlerTools.HandlerResult 
            };

            // Act
            await adminCH.Process(callBackCHTools, TestContext.Current.CancellationToken);

            // Assert
            CurrentUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
            CurrentUserContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            InformationSet.Message.Should().Be(@"Стартовая настройка:
{
  ""App"": {
    ""Mode"": 0
  },
  ""DB"": {
    ""EnsureCreated"": false,
    ""Provider"": 0,
    ""ConnectionString"": ""data source=Database""
  },
  ""Redis"": null,
  ""Bot"": {
    ""Token"": ""******"",
    ""WhiteListIsEnable"": false,
    ""OwnersChatIDs"": [],
    ""SlidingExpirationLocalCache"": 0,
    ""IsNeedLimits"": false,
    ""IsSupportOnlyKnownTypes"": false
  },
  ""Notifications"": {
    ""NotifyOwnersAboutCriticalErrors"": false,
    ""NotifyOwnersAboutRuntimeErrors"": false
  },
  ""AboutBotText"": null
}
======================

Выберите интересующее действие
");
            InformationSet.ButtonsSets.Should().Be((ButtonsSet.Admin, ButtonsSet.Main));
            InformationSet.ParseMode.Should().Be(ParseMode.Html);
            InformationSet.AdditionalParameters.Should().BeNull();
        }

        [Fact]
        public async Task GetInformationSet_WithShowCurrentConfiguration_ShouldReturnExpectedIInformationSet()
        {
            // Arrange
            string subDirection = "ShowCurrentConfiguration";

            CallbackQueryParser callbackQueryParser = new CallbackQueryParser($"{direction}|{subDirection}|DomainType|CallBackId");

            CallBackCHTools callBackCHTools = new CallBackCHTools()
            {
                CallbackQueryParser = callbackQueryParser,
                HandlerResult = commandHandlerTools.HandlerResult
            };

            await configurationManager.SetIsNeedLimits(true, TestContext.Current.CancellationToken);
            await configurationManager.SetWhiteListIsEnable(true, TestContext.Current.CancellationToken);

            // Act
            await adminCH.Process(callBackCHTools, TestContext.Current.CancellationToken);

            // Assert
            CurrentUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
            CurrentUserContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            InformationSet.Message.Should().Be(@"Текущая настройка:
{
  ""App"": {
    ""Mode"": 0
  },
  ""DB"": {
    ""EnsureCreated"": false,
    ""Provider"": 0,
    ""ConnectionString"": ""data source=Database""
  },
  ""Redis"": null,
  ""Bot"": {
    ""Token"": ""******"",
    ""WhiteListIsEnable"": true,
    ""OwnersChatIDs"": [],
    ""SlidingExpirationLocalCache"": 0,
    ""IsNeedLimits"": true,
    ""IsSupportOnlyKnownTypes"": false
  },
  ""Notifications"": {
    ""NotifyOwnersAboutCriticalErrors"": false,
    ""NotifyOwnersAboutRuntimeErrors"": false
  },
  ""AboutBotText"": null
}
======================

Выберите интересующее действие
");
            InformationSet.ButtonsSets.Should().Be((ButtonsSet.Admin, ButtonsSet.Main));
            InformationSet.ParseMode.Should().Be(ParseMode.Html);
            InformationSet.AdditionalParameters.Should().BeNull();
        }

        [Fact]
        public async Task GetInformationSet_WithChangeLimitsModsSubDirection_ShouldReturnExpectedIInformationSet()
        {
            // Arrange
            string subDirection = "ChangeLimitsMods";

            CallbackQueryParser callbackQueryParser = new CallbackQueryParser($"{direction}|{subDirection}|DomainType|CallBackId");

            CallBackCHTools callBackCHTools = new CallBackCHTools()
            {
                CallbackQueryParser = callbackQueryParser,
                HandlerResult = commandHandlerTools.HandlerResult,
            };

            // Act
            await adminCH.Process(callBackCHTools, TestContext.Current.CancellationToken);

            // Assert
            CurrentUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
            CurrentUserContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            InformationSet.Message.Should().Be(@$"Глобальный режим использования лимитов переключён в: <b>False</b>
======================

Выберите интересующее действие
");
            bool isNeedLimits = await limitsKeeperMock.Object.GetIsNeedLimits(TestContext.Current.CancellationToken);
            isNeedLimits.Should().BeFalse();

            InformationSet.ButtonsSets.Should().Be((ButtonsSet.Admin, ButtonsSet.Main));
            InformationSet.ParseMode.Should().Be(ParseMode.Html);
            InformationSet.AdditionalParameters.Should().BeNull();
        }

        [Fact]
        public async Task GetInformationSet_WithChangeUserLimitsModsSubDirection_ShouldReturnExpectedIInformationSet()
        {
            // Arrange
            string subDirection = "СhangeUserLimitsMods";

            CallbackQueryParser callbackQueryParser = new CallbackQueryParser($"{direction}|{subDirection}|DomainType|CallBackId");

            CallBackCHTools callBackCHTools = new CallBackCHTools()
            {
                CallbackQueryParser = callbackQueryParser,
                HandlerResult = commandHandlerTools.HandlerResult
            };

            // Act
            await adminCH.Process(callBackCHTools, TestContext.Current.CancellationToken);

            // Assert
            CurrentUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
            CurrentUserContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.ChangeUserLimitsMods);

            commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            InformationSet.Message.Should().Be(@$"Отключение лимитов у пользователя
======================

Введите [UserID/@TestUser]-[true/false]
");
            InformationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.AdminUsers));
            InformationSet.ParseMode.Should().Be(ParseMode.Html);
            InformationSet.AdditionalParameters.Should().BeNull();
        }

        [Fact]
        public async Task GetInformationSet_WithDisableBotSubDirection_ShouldReturnExpectedIInformationSet()
        {
            // Arrange
            string subDirection = "DisableBot";

            CallbackQueryParser callbackQueryParser = new CallbackQueryParser($"{direction}|{subDirection}|DomainType|CallBackId");

            CallBackCHTools callBackCHTools = new CallBackCHTools()
            {
                CallbackQueryParser = callbackQueryParser,
                HandlerResult = commandHandlerTools.HandlerResult,
            };

            commandHandlerTools.HandlerResult.IsNeedStopBot.Should().BeFalse();

            // Act
            await adminCH.Process(callBackCHTools, TestContext.Current.CancellationToken);

            // Assert
            CurrentUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
            CurrentUserContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            commandHandlerTools.HandlerResult.IsNeedStopBot.Should().BeTrue();

            InformationSet.Message.Should().Be(@$"Бот отключён");

            InformationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.None));
            InformationSet.ParseMode.Should().Be(ParseMode.Html);
            InformationSet.AdditionalParameters.Should().BeNull();
        }

        public void Dispose()
        {
            builder.Dispose();
        }
    }
}