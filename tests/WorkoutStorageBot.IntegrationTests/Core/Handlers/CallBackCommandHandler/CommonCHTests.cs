using FluentAssertions;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using WorkoutStorageBot.BusinessLogic.Context.Session;
using WorkoutStorageBot.BusinessLogic.Enums;
using WorkoutStorageBot.BusinessLogic.Extensions;
using WorkoutStorageBot.BusinessLogic.Handlers.CommandHandlers.CallBackCommandHandler.Context;
using WorkoutStorageBot.BusinessLogic.Helpers.CallbackQueryParser;
using WorkoutStorageBot.Core.Extensions;
using WorkoutStorageBot.Model.AppContext;
using WorkoutStorageBot.Model.DTO.BusinessLogic;
using WorkoutStorageBot.Model.DTO.HandlerData.Command;
using WorkoutStorageBot.Model.DTO.HandlerData.Results;
using WorkoutStorageBot.Model.DTO.HandlerData.Results.UpdateInfo;
using WorkoutStorageBot.Model.DTO.InformationSetForSend;
using WorkoutStorageBot.UnitTests.Helpers;

namespace WorkoutStorageBot.IntegrationTests.Core.Handlers.CallBackCommandHandler
{
    public class CommonCHTests : IDisposable
    {
        private readonly EntityContextBuilder builder;

        private readonly EntityContext entityContext;

        private readonly CommandHandlerTools commandHandlerTools;

        private readonly int direction;

        private readonly CommonCH commonCH;

        private UserContext CurrentUserContext => commandHandlerTools.HandlerResult.CurrentUserContext;
        private IInformationSet InformationSet => commandHandlerTools.HandlerResult.InformationSet.ThrowIfNull();

        public CommonCHTests() 
        {
            builder = new EntityContextBuilder();
            entityContext = builder.Create()
                                   .WithUserInformation()
                                   .Build();


            DTOUserInformation DTOCurrentUser = entityContext.UsersInformation.First().ToDTOUserInformation();

            UserContext userContext = new UserContext(DTOCurrentUser);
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

            direction = 0;

            commonCH = new CommonCH();
        }

        [Fact]
        public async Task GetInformationSet_WithToMainSubDirection_ShouldReturnExpectedIInformationSet()
        {
            // Arrange
            string subDirection = "ToMain";

            CallbackQueryParser callbackQueryParser = new CallbackQueryParser($"{direction}|{subDirection}|DomainType|CallBackId");

            CallBackCHTools callBackCHTools = new CallBackCHTools()
            {
                HandlerResult = commandHandlerTools.HandlerResult,
                CallbackQueryParser = callbackQueryParser,
            };

            // Act
            await commonCH.Process(callBackCHTools, TestContext.Current.CancellationToken);

            // Assert
            CurrentUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
            CurrentUserContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            InformationSet.Message.Should().Be("Выберите интересующий раздел");
            InformationSet.ButtonsSets.Should().Be((ButtonsSet.Main, ButtonsSet.None));
            InformationSet.ParseMode.Should().Be(ParseMode.Html);
            InformationSet.AdditionalParameters.Should().BeNull();
        }

        [Fact]
        public async Task GetInformationSet_WithBackSubDirection_ShouldReturnExpectedIInformationSet()
        {
            // Arrange
            string subDirection = "Back";

            CallbackQueryParser callbackQueryParser = new CallbackQueryParser($"{direction}|{subDirection}||DaysListWithLastWorkout|CallBackId");

            CallBackCHTools callBackCHTools = new CallBackCHTools()
            {
                HandlerResult = commandHandlerTools.HandlerResult,
                CallbackQueryParser = callbackQueryParser,
            };

            // Act
            await commonCH.Process(callBackCHTools, TestContext.Current.CancellationToken);

            // Assert
            CurrentUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
            CurrentUserContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            InformationSet.Message.Should().Be("Выберите тренировочный день или посмотрите предыдущие результаты из цикла \"<b>testCycle</b>\"");
            InformationSet.ButtonsSets.Should().Be((ButtonsSet.DaysListWithLastWorkout, ButtonsSet.Main));
            InformationSet.ParseMode.Should().Be(ParseMode.Html);
            InformationSet.AdditionalParameters.Should().BeNull();
        }

        [Fact]
        public async Task GetInformationSet_WithUnknownSubDirection_ShouldThrowNotImplementedException()
        {
            // Arrange
            string subDirection = "SomeUnknownSubDirection";

            CallbackQueryParser callbackQueryParser = new CallbackQueryParser($"{direction}|{subDirection}|DomainType|CallBackId");

            CallBackCHTools callBackCHTools = new CallBackCHTools()
            {
                HandlerResult = commandHandlerTools.HandlerResult,
                CallbackQueryParser = callbackQueryParser,
            };

            // Act
            Func<Task> task = async () => await commonCH.Process(callBackCHTools,TestContext.Current.CancellationToken);

            // Assert
            await task.Should().ThrowAsync<NotImplementedException>()
                .WithMessage("Неожиданный callbackQueryParser.SubDirection: SomeUnknownSubDirection");
        }

        public void Dispose()
        {
            builder.Dispose();
        }
    }
}