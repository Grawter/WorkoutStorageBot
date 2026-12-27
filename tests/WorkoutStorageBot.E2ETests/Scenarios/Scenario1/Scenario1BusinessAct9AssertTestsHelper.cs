using FluentAssertions;
using Telegram.Bot.Types.Enums;
using WorkoutStorageBot.BusinessLogic.Context.Global.ContextKeeper;
using WorkoutStorageBot.BusinessLogic.Context.Global.LimitsKeeper;
using WorkoutStorageBot.BusinessLogic.Context.Session;
using WorkoutStorageBot.BusinessLogic.Enums;
using WorkoutStorageBot.BusinessLogic.Extensions;
using WorkoutStorageBot.Model.DTO.HandlerData.Results;
using WorkoutStorageModels.AppContext;
using WorkoutStorageModels.Entities.BusinessLogic;

namespace WorkoutStorageBot.E2ETests.Scenarios.Scenario1
{
    internal class Scenario1BusinessAct9AssertsTestsHelper : BaseAssertsBusinessActsAssertsHelper
    {
        private readonly ILimitsKeeper limitsKeeper;

        internal Scenario1BusinessAct9AssertsTestsHelper(IContextKeeper contextKeeper,
                                                         ILimitsKeeper limitsKeeper,
                                                         EntityContext entityContext,
                                                         string userName,
                                                         long userID,
                                                         string firstName,
                                                         int userInformationID)
            : base(contextKeeper,
                    entityContext,
                    userName,
                    userID,
                    firstName,
                    userInformationID)
        {
            this.limitsKeeper = limitsKeeper;
        }

        internal async Task AssertAct1(List<HandlerResult> handlerResults)
        {
            await AssertBaseUserInformation();

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be($"Выберите интересующие настройки");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.Settings, ButtonsSet.Main));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().BeNull();

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);
        }

        internal async Task AssertAct2(List<HandlerResult> handlerResults)
        {
            await AssertBaseUserInformation();

            entityContext.UsersInformation.Should().HaveCount(1);
            entityContext.UsersInformation.Any(x => x.UserId == userID).Should().BeTrue();
            entityContext.Cycles.Any(x => x.UserInformationId == userInformationID).Should().BeTrue();
            entityContext.Days.Any(x => x.Cycle != null && x.Cycle.UserInformationId == userInformationID).Should().BeTrue();
            entityContext.Exercises.Any(x => x.Day != null && x.Day.Cycle != null && x.Day.Cycle.UserInformationId == userInformationID).Should().BeTrue();
            entityContext.ResultsExercises.Any(x => x.Exercise != null && x.Exercise.Day != null && x.Exercise.Day.Cycle != null && x.Exercise.Day.Cycle.UserInformationId == userInformationID).Should().BeTrue();

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be(@$"Вы уверены?
======================

{"Удаление аккаунта приведёт к полной и безвозвратной потере информации о ваших тренировках".AddBold()}
");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.ConfirmDelete, ButtonsSet.Settings));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);

            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().HaveCount(1);

            KeyValuePair<string, string> firstParam = mainRouterHandlerResult.InformationSet.AdditionalParameters.First();
            firstParam.Key.Should().Be("DomainType");
            firstParam.Value.Should().Be("Account");

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);

            // Прокидываем руками лимит, чтобы далее протестить, что при удалении юзера его лимиты удаляться
            await limitsKeeper.SetUserTimeLimit(userID, "testLimit", TimeSpan.FromHours(1), TestContext.Current.CancellationToken);
            (await limitsKeeper.HasSomeTimeLimitsByUser(userID, TestContext.Current.CancellationToken)).Should().BeTrue();
        }

        internal async Task AssertAct3(List<HandlerResult> handlerResults)
        {
            UserInformation? userInformation = await entityContext.UsersInformation.FindAsync(userInformationID);
            userInformation.Should().BeNull();

            entityContext.UsersInformation.Should().HaveCount(0);
            entityContext.UsersInformation.Any(x => x.UserId == userID).Should().BeFalse();
            entityContext.Cycles.Any(x => x.UserInformationId == userInformationID).Should().BeFalse();
            entityContext.Days.Any(x => x.Cycle != null && x.Cycle.UserInformationId == userInformationID).Should().BeFalse();
            entityContext.Exercises.Any(x => x.Day != null && x.Day.Cycle != null && x.Day.Cycle.UserInformationId == userInformationID).Should().BeFalse();
            entityContext.ResultsExercises.Any(x => x.Exercise != null && x.Exercise.Day != null && x.Exercise.Day.Cycle != null && x.Exercise.Day.Cycle.UserInformationId == userInformationID).Should().BeFalse();

            UserContext? userContext = await contextKeeper.GetUserContext(userID, TestContext.Current.CancellationToken);
            userContext.Should().BeNull();

            (await limitsKeeper.HasSomeTimeLimitsByUser(userID, TestContext.Current.CancellationToken)).Should().BeFalse();

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be($"Аккаунт успешно удалён");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.None));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().BeNull();

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);
        }

        internal async Task AssertAct4(List<HandlerResult> handlerResults)
        {
            AuthHandlerResult handlerResult = (AuthHandlerResult)handlerResults.First();

            UserInformation? userInformation = await entityContext.UsersInformation.FindAsync(2);
            userInformation.Should().NotBeNull();

            userInformation.Username.Should().Be(userName);
            userInformation.UserId.Should().Be(userID);
            userInformation.FirstName.Should().Be(firstName);

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.Start);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            handlerResult.InformationSet.Should().NotBeNull();
            handlerResult.InformationSet.Message.Should().Be("Начнём");
            handlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.AddCycle, ButtonsSet.None));
            handlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            handlerResult.InformationSet.AdditionalParameters.Should().BeNull();

            handlerResult.IsNewContext.Should().BeTrue();
            handlerResult.IsNeedStopFurtherProcessing.Should().BeTrue();
        }
    }
}