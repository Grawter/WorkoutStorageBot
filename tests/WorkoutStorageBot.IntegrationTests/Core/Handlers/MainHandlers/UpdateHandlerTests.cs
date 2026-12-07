using FluentAssertions;
using FluentAssertions.Specialized;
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
using WorkoutStorageBot.BusinessLogic.Handlers.CommandHandlers.MessageCommandHandler.Context;
using WorkoutStorageBot.BusinessLogic.Handlers.MainHandlers;
using WorkoutStorageBot.BusinessLogic.Helpers.Access;
using WorkoutStorageBot.BusinessLogic.Helpers.Updates;
using WorkoutStorageBot.BusinessLogic.Repositories;
using WorkoutStorageBot.Core.Sender;
using WorkoutStorageBot.Model.AppContext;
using WorkoutStorageBot.Model.DTO.BusinessLogic;
using WorkoutStorageBot.Model.DTO.HandlerData.Results;
using WorkoutStorageBot.Model.DTO.HandlerData.Results.UpdateInfo;
using WorkoutStorageBot.UnitTests.Helpers;

namespace WorkoutStorageBot.IntegrationTests.Core.Handlers.MainHandlers
{
    public class UpdateHandlerTests : IDisposable
    {
        private EntityContextBuilder? builder;

        private EntityContext? entityContext;

        private readonly Mock<IContextKeeper> contextKeeperMock;

        private readonly Mock<ILimitsKeeper> limitsKeeperMock;

        private readonly Mock<IBotResponseSender> botResponseSenderMock;

        public UpdateHandlerTests()
        {
            contextKeeperMock = new();
            limitsKeeperMock = new();
            botResponseSenderMock = new();
        }
    
        [Theory]
        [InlineData("EditedMessageQuery")]
        [InlineData("MessageQuery")]
        [InlineData("CallbackQuery", "None", true)]
        [InlineData("CallbackQuery", "None", false)]
        [InlineData("CallbackQuery", "Workout", true)]
        [InlineData("CallbackQuery", "Workout", false)]
        [InlineData("CallbackQuery", "Settings", true)]
        [InlineData("CallbackQuery", "Settings", false)]
        [InlineData("CallbackQuery", "Admin", true)]
        [InlineData("CallbackQuery", "Admin", false)]
        public async Task Process_ByUpdateHandler_ShouldReturnExpectedHandlerResult(string updateType, string? subUpdateType = null, bool? checkingComplianceCallBackId = null)
        {
            // Arrange
            InitEntityContext();

            UpdateHandler updateHandler = GetUpdateHandler();

            int userID = 1;
            string firstName = "TestFirstName";
            string userName = "TestUsername";

            UserContext userContext = GetUserContext();

            Update update = GetUpdate(userID, firstName, userName, updateType, subUpdateType, checkingComplianceCallBackId, userContext.CallBackId);

            ShortUpdateInfo updateInfo = (ShortUpdateInfo)UpdatesHelper.GetUpdateInfo(update);

            UpdateHandlerResult startHandlerResult = new UpdateHandlerResult()
            {
                Update = update,
                CurrentUserContext = userContext,
                ShortUpdateInfo = updateInfo,
            };

            if (updateType == "EditedMessageQuery")
            {
                // Act
                Func<Task> func = async () => await updateHandler.Process(startHandlerResult, TestContext.Current.CancellationToken);

                ExceptionAssertions<NotImplementedException> exceptionAssertions = await func.Should().ThrowAsync<NotImplementedException>();
                exceptionAssertions.WithMessage($"Неожиданный UpdateType: {updateInfo.UpdateType}");
            }
            else
            {
                // Act
                HandlerResult handlerResult = await updateHandler.Process(startHandlerResult, TestContext.Current.CancellationToken);

                // Assert
                builder.Should().NotBeNull();

                handlerResult.IsNeedStopFurtherProcessing.Should().BeFalse();

                handlerResult.Should().BeOfType<UpdateHandlerResult>();

                UpdateHandlerResult updateHandlerResult = (UpdateHandlerResult)handlerResult;

                updateHandlerResult.IsNeedSendResponse.Should().BeTrue();

                updateHandlerResult.CurrentUserContext.Should().NotBeNull();
                updateHandlerResult.CurrentUserContext.UserInformation.Id = builder.TestUserInformation.Id;
                updateHandlerResult.CurrentUserContext.UserInformation.UserId = builder.TestUserInformation.UserId;
                updateHandlerResult.CurrentUserContext.UserInformation.Username = builder.TestUserInformation.Username;

                updateHandlerResult.InformationSet.Should().NotBeNull();

                updateHandlerResult.CurrentUserContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

                updateHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
                updateHandlerResult.InformationSet.AdditionalParameters.Should().BeNull();

                if (checkingComplianceCallBackId.HasValue && !checkingComplianceCallBackId.Value)
                {
                    updateHandlerResult.InformationSet.Message.Should().Be(@$"Действие не может быть выполнено, т.к. информация устарела
======================

Для продолжения работы используйте действия, предложенные ниже
");
                    updateHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.Main, ButtonsSet.None));

                    updateHandlerResult.CurrentUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
                }
                else if (updateType == "MessageQuery")
                {
                    updateHandlerResult.InformationSet.Message.Should().Be($"Выберите интересующий раздел");
                    updateHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.Main, ButtonsSet.None));
                }
                else
                {
                    if (subUpdateType == "None")
                    {
                        updateHandlerResult.InformationSet.Message.Should().Be($"Выберите интересующий раздел");
                        updateHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.Main, ButtonsSet.None));

                        updateHandlerResult.CurrentUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
                    }
                    else if (subUpdateType == "Workout")
                    {
                        updateHandlerResult.InformationSet.Message.Should().Be(@$"Выберите тренировочный день или посмотрите предыдущие результаты из цикла {builder.TestCycle.Name.AddBoldAndQuotes()}");
                        updateHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.DaysListWithLastWorkout, ButtonsSet.Main));

                        updateHandlerResult.CurrentUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
                    }
                    else if (subUpdateType == "Settings")
                    {
                        updateHandlerResult.InformationSet.Message.Should().Be($"Выберите интересующие настройки");
                        updateHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.Settings, ButtonsSet.Main));

                        updateHandlerResult.CurrentUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
                    }
                    else if (subUpdateType == "Admin")
                    {
                        updateHandlerResult.InformationSet.Message.Should().Be($"Выберите интересующее действие с админкой");
                        updateHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.Admin, ButtonsSet.Main));

                        updateHandlerResult.CurrentUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
                    }
                }
            }
        }

        private void InitEntityContext()
        {
            builder = new EntityContextBuilder();

            entityContext = builder.Create()
                                       .WithUserInformation()
                                       .WithCycle(isActive: true)
                                       .Build();
        }

        private UpdateHandler GetUpdateHandler()
        {
            entityContext.Should().NotBeNull();

            Mock<ILogger<ConfigurationManager>> configurationManagerLoggerMock = new();
            Mock<ILogger<UserInformationRepository>> userInformationRepositoryLoggerMock = new();
            Mock<ILogger<PrimaryUpdateHandler>> primaryUpdateHandlerLoggerMock = new();
            Mock<ILogger<AdminCH>> adminCHLoggerMock = new();

            ConfigurationData configurationData = new ConfigurationData()
            {
                DB = new DbSettings() { Database = "test" },
                Bot = new BotSettings() { Token = "1" }
            };

            ConfigurationManager configurationManager = new ConfigurationManager(configurationManagerLoggerMock.Object, configurationData);
            AccessChecker accessChecker = new AccessChecker(configurationManager);

            UserInformationRepository userInformationRepository = new UserInformationRepository(userInformationRepositoryLoggerMock.Object, entityContext);
            LogsRepository logsRepository = new LogsRepository(entityContext);

            CommonCH commonCH = new CommonCH();
            WorkoutCH workoutCH = new WorkoutCH(entityContext);
            SettingsCH settingsCH = new SettingsCH(entityContext, configurationManager, contextKeeperMock.Object, limitsKeeperMock.Object, userInformationRepository);
            AdminCH adminCH = new AdminCH(adminCHLoggerMock.Object, logsRepository, contextKeeperMock.Object, limitsKeeperMock.Object, configurationManager);
            TextMessageCH textMessageCH = new TextMessageCH(entityContext, logsRepository, userInformationRepository, botResponseSenderMock.Object, contextKeeperMock.Object);

            UpdateHandler updateHandler = new UpdateHandler(commonCH, workoutCH, settingsCH, adminCH, textMessageCH);

            return updateHandler;
        }

        private Update GetUpdate(int userID, string firstName, string userName, string updateType, string? subUpdateType, bool? checkingComplianceCallBackId, string callBackID)
        {
            Update update = new Update();
            Chat chat = new Chat()
            {
                Id = 1,
            };
            User user = new User()
            {
                Id = userID,
                Username = userName,
                FirstName = firstName,
            };

            if (updateType == "EditedMessageQuery")
            {
                update.EditedMessage = new Message()
                {
                    Chat = chat,
                    Text = "/start",
                    From = user,
                };
            }
            else if (updateType == "MessageQuery")
            {
                update.Message = new Message()
                {
                    Chat = chat,
                    Text = "/start",
                    From = user,
                };
            }
            else
            {
                update.CallbackQuery = new CallbackQuery()
                {
                    Message = new Message()
                    {
                        Chat = chat
                    },
                    From = user,
                };

                if (subUpdateType == "None")
                {
                    update.CallbackQuery.Data = $"0|ToMain";
                }
                else if (subUpdateType == "Workout")
                {
                    update.CallbackQuery.Data = $"1|Workout";
                }
                else if (subUpdateType == "Settings")
                {
                    update.CallbackQuery.Data = $"2|Settings";
                }
                else if (subUpdateType == "Admin")
                {
                    update.CallbackQuery.Data = $"3|Admin";
                }

                if (checkingComplianceCallBackId.HasValue && checkingComplianceCallBackId.Value)
                    update.CallbackQuery.Data += $"|{callBackID}";
            }    

            return update;
        }

        private UserContext GetUserContext()
        {
            entityContext.Should().NotBeNull();

            DTOUserInformation DTOCurrentUser = entityContext.UsersInformation.First().ToDTOUserInformation();
            UserContext userContext = new UserContext(DTOCurrentUser, Roles.User | Roles.Admin);
            userContext.GenerateNewCallBackId();
            
            return userContext;
        }

        public void Dispose()
        {
            builder?.Dispose();
        }
    }
}