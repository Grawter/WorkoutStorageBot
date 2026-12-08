using FluentAssertions;
using Telegram.Bot.Types.Enums;
using WorkoutStorageBot.BusinessLogic.Context.Global.ContextKeeper;
using WorkoutStorageBot.BusinessLogic.Context.Session;
using WorkoutStorageBot.BusinessLogic.Enums;
using WorkoutStorageBot.BusinessLogic.Extensions;
using WorkoutStorageBot.Model.AppContext;
using WorkoutStorageBot.Model.DTO.HandlerData.Results;
using WorkoutStorageModels.Entities.BusinessLogic;

namespace WorkoutStorageBot.E2ETests.Scenarios.Scenario1
{
    internal class Scenario1BusinessAct5AssertsTestsHelper : BaseAssertsBusinessActsAssertsHelper
    {
        private readonly string secondCycleName;

        private readonly string firstDayNameInSecondCycle;
        private readonly string secondDayNameInSecondCycle;

        private readonly string firstExerciseNameOnSecondDayInSecondCycle;
        private readonly string secondExerciseNameOnSecondDayInSecondCycle;

        internal Scenario1BusinessAct5AssertsTestsHelper(IContextKeeper contextKeeper,
                                                         EntityContext entityContext,
                                                         string userName,
                                                         long userID,
                                                         string firstName,
                                                         int userInformationID,

                                                         string secondCycleName,

                                                         string firstDayNameInSecondCycle,
                                                         string secondDayNameInSecondCycle,

                                                         string firstExerciseNameOnSecondDayInSecondCycle,
                                                         string secondExerciseNameOnSecondDayInSecondCycle) 
            : base (contextKeeper, 
                    entityContext,
                    userName,
                    userID,
                    firstName,
                    userInformationID)
        {
            this.secondCycleName = secondCycleName;

            this.firstDayNameInSecondCycle = firstDayNameInSecondCycle;
            this.secondDayNameInSecondCycle = secondDayNameInSecondCycle;

            this.firstExerciseNameOnSecondDayInSecondCycle = firstExerciseNameOnSecondDayInSecondCycle;
            this.secondExerciseNameOnSecondDayInSecondCycle = secondExerciseNameOnSecondDayInSecondCycle;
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

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be($"Выберите интересующие настройки для циклов");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.SettingCycles, ButtonsSet.Settings));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().BeNull();

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);
        }

        internal async Task AssertAct3(List<HandlerResult> handlerResults)
        {
            await AssertBaseUserInformation();

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be($"Выберите интересующий цикл");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.CyclesList, ButtonsSet.SettingCycles));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().BeNull();

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);
        }

        internal async Task AssertAct4(List<HandlerResult> handlerResults)
        {
            await AssertBaseUserInformation();

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be($"Выберите интересующую настройку для цикла {secondCycleName.AddBoldAndQuotes()}");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.SettingCycle, ButtonsSet.CyclesList));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().BeNull();

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);
        }

        internal async Task AssertAct5(List<HandlerResult> handlerResults)
        {
            await AssertBaseUserInformation();

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be($"Выберите интересующие настройки для дней из цикла {secondCycleName.AddBoldAndQuotes()}");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.SettingDays, ButtonsSet.SettingCycle));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().BeNull();

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);
        }

        internal async Task AssertAct6(List<HandlerResult> handlerResults)
        {
            await AssertBaseUserInformation();

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be($"Выберите интересующий день из цикла {secondCycleName.AddBoldAndQuotes()}");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.DaysList, ButtonsSet.SettingDays));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().BeNull();

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);
        }

        internal async Task AssertAct7(List<HandlerResult> handlerResults)
        {
            await AssertBaseUserInformation();

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be($"Выберите интересующую настройку для дня {secondDayNameInSecondCycle.AddBoldAndQuotes()} ({secondCycleName.AddBold()})");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.SettingDay, ButtonsSet.DaysList));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().BeNull();

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);
        }

        internal async Task AssertAct8(List<HandlerResult> handlerResults)
        {
            await AssertBaseUserInformation();

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be($"Выберите интересующие настройки для упражнений из дня {secondDayNameInSecondCycle.AddBoldAndQuotes()} ({secondCycleName.AddBold()})");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.SettingExercises, ButtonsSet.SettingDay));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().BeNull();

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);
        }

        internal async Task AssertAct9(List<HandlerResult> handlerResults)
        {
            await AssertBaseUserInformation();

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be($"Выберите интересующее упражнение из дня {secondDayNameInSecondCycle.AddBoldAndQuotes()} ({secondCycleName.AddBold()})");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.ExercisesList, ButtonsSet.SettingExercises));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().BeNull();

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);
        }

        internal async Task AssertAct10(List<HandlerResult> handlerResults)
        {
            await AssertBaseUserInformation();

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be($"Выберите интересующую настройку для упражнения {secondExerciseNameOnSecondDayInSecondCycle.AddBoldAndQuotes()} ({secondDayNameInSecondCycle.AddBold()}-{secondCycleName.AddBold()})");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.SettingExercise, ButtonsSet.ExercisesList));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().BeNull();

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);
        }

        internal async Task AssertAct11(List<HandlerResult> handlerResults)
        {
            await AssertBaseUserInformation();

            entityContext.Exercises.Should().HaveCount(8);
            entityContext.Exercises.Any(x => x.Day != null && x.Day.Name == secondDayNameInSecondCycle && x.Name == secondExerciseNameOnSecondDayInSecondCycle && x.Mode == ExercisesMods.FreeResult)
               .Should().BeTrue();
            entityContext.Exercises.Any(x => x.Day != null && x.Day.Name == secondDayNameInSecondCycle && x.Name == "222ToDelete" && x.Mode == ExercisesMods.FreeResult)
               .Should().BeFalse();

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.ChangeNameExercise);

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be($"Введите новое название для упражнения {secondExerciseNameOnSecondDayInSecondCycle.AddBoldAndQuotes()}");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.SettingExercise));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().BeNull();

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);
        }

        internal async Task AssertAct12(List<HandlerResult> handlerResults)
        {
            await AssertBaseUserInformation();

            entityContext.Exercises.Should().HaveCount(8);
            entityContext.Exercises.Any(x => x.Day != null && x.Day.Name == secondDayNameInSecondCycle && x.Name == secondExerciseNameOnSecondDayInSecondCycle && x.Mode == ExercisesMods.FreeResult)
               .Should().BeFalse();
            entityContext.Exercises.Any(x => x.Day != null && x.Day.Name == secondDayNameInSecondCycle && x.Name == "222ToDelete" && x.Mode == ExercisesMods.FreeResult)
               .Should().BeTrue();

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be(@$"Название упражнения сохранено!
======================

Выберите интересующую настройку для указанного упражнения
");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.SettingExercise, ButtonsSet.ExercisesList));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().BeNull();

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);
        }

        internal async Task AssertAct13(List<HandlerResult> handlerResults)
        {
            await AssertBaseUserInformation();

            entityContext.Exercises.Any(x => x.Day != null &&
                                             x.Day.Name == secondDayNameInSecondCycle &&
                                             x.Name == "222ToDelete" &&
                                             x.Mode == ExercisesMods.FreeResult &&
                                             x.IsArchive == false)
                                    .Should().BeTrue();
            entityContext.Exercises.Any(x =>
                                            x.Day != null &&
                                            x.Day.Name == secondDayNameInSecondCycle &&
                                            x.Name == "222ToDelete" &&
                                            x.Mode == ExercisesMods.Timer &&
                                            x.IsArchive == false)
                                    .Should().BeFalse();

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be($"Выберите новый тип для упражнения {"222ToDelete".AddBoldAndQuotes()}");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.ChangeType, ButtonsSet.SettingExercise));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().BeNull();

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);
        }

        internal async Task AssertAct14(List<HandlerResult> handlerResults)
        {
            await AssertBaseUserInformation();

            entityContext.Exercises.Any(x => x.Day != null &&
                                             x.Day.Name == secondDayNameInSecondCycle && 
                                             x.Name == "222ToDelete" && 
                                             x.Mode == ExercisesMods.FreeResult &&
                                             x.IsArchive == false)
                                    .Should().BeFalse();
            entityContext.Exercises.Any(x => 
                                            x.Day != null && 
                                            x.Day.Name == secondDayNameInSecondCycle && 
                                            x.Name == "222ToDelete" && 
                                            x.Mode == ExercisesMods.Timer &&
                                            x.IsArchive == false)
                                    .Should().BeTrue();

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be(@$"Режим для упражнения {"222ToDelete".AddBoldAndQuotes()} изменён на {"Timer".AddBoldAndQuotes()}
======================

Выберите интересующую настройку для упражнения {"222ToDelete".AddBoldAndQuotes()}
");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.SettingExercise, ButtonsSet.ExercisesList));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().BeNull();

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);
        }

        internal async Task AssertAct15(List<HandlerResult> handlerResults)
        {
            await AssertBaseUserInformation();

            entityContext.Exercises.Any(x =>
                                        x.Day != null
                                        && x.Day.Name == secondDayNameInSecondCycle
                                        && x.Name == "222ToDelete"
                                        && x.Mode == ExercisesMods.Timer
                                        && x.IsArchive == true).Should().BeTrue();

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be(@$"Упражнение {"222ToDelete".AddBoldAndQuotes()} было добавлено в архив
======================

Выберите интересующее упражнение из дня {secondDayNameInSecondCycle.AddBoldAndQuotes()} ({secondCycleName.AddBold()})
");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.ExercisesList, ButtonsSet.SettingExercises));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().BeNull();

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);
        }

        internal async Task AssertAct16(List<HandlerResult> handlerResults)
        {
            await AssertBaseUserInformation();

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be($"Выберите интересующие настройки для упражнений из дня {secondDayNameInSecondCycle.AddBoldAndQuotes()} ({secondCycleName.AddBold()})");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.SettingExercises, ButtonsSet.SettingDay));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().BeNull();

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);
        }

        internal async Task AssertAct17(List<HandlerResult> handlerResults)
        {
            await AssertBaseUserInformation();

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be(@$"Выберите интересующий раздел");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.Main, ButtonsSet.None));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().BeNull();

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);
        }

        internal async Task AssertAct18(List<HandlerResult> handlerResults)
        {
            await AssertBaseUserInformation();

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be($"Выберите интересующий архив для разархивирования");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.ArchiveList, ButtonsSet.Settings));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().BeNull();

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);
        }

        internal async Task AssertAct19(List<HandlerResult> handlerResults)
        {
            await AssertBaseUserInformation();

            entityContext.Exercises.Any(x =>
                                        x.Day != null
                                        && x.Day.Name == secondDayNameInSecondCycle
                                        && x.Name == "222ToDelete"
                                        && x.Mode == ExercisesMods.Timer
                                        && x.IsArchive == false).Should().BeFalse();

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be($"Выберите архивное упражнение для разархивирования");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.ArchiveExercisesList, ButtonsSet.ArchiveList));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().BeNull();

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);
        }

        internal async Task AssertAct20(List<HandlerResult> handlerResults)
        {
            await AssertBaseUserInformation();

            entityContext.Exercises.Any(x =>
                                        x.Day != null
                                        && x.Day.Name == secondDayNameInSecondCycle
                                        && x.Name == "222ToDelete"
                                        && x.Mode == ExercisesMods.Timer
                                        && x.IsArchive == false).Should().BeTrue();

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be($"{"222ToDelete".AddBoldAndQuotes()} разархивирован!");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.ArchiveList, ButtonsSet.Settings));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().BeNull();

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);
        }

        internal async Task AssertAct21(List<HandlerResult> handlerResults)
        {
            await AssertBaseUserInformation();

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be($"Выберите интересующую настройку для упражнения {"222ToDelete".AddBoldAndQuotes()} ({secondDayNameInSecondCycle.AddBold()}-{secondCycleName.AddBold()})");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.SettingExercise, ButtonsSet.ExercisesList));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().BeNull();

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);
        }

        internal async Task AssertAct22(List<HandlerResult> handlerResults)
        {
            await AssertBaseUserInformation();

            entityContext.ResultsExercises.Any(x => x.Exercise != null && x.Exercise.Name == "222ToDelete").Should().BeTrue();

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.DeleteResultsExercise);

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be(@$"Вы уверены?
======================
<b>Удаление подходов приведёт к полной и безвозвратной потере информации</b>
======================

Для удаления введите кол-во последних записей, которые требуется удалить
");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.SettingExercise));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().HaveCount(1);

            KeyValuePair<string, string> firstParam = mainRouterHandlerResult.InformationSet.AdditionalParameters.First();
            firstParam.Key.Should().Be("DomainType");
            firstParam.Value.Should().Be("ResultsExercise");

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);
        }

        internal async Task AssertAct23(List<HandlerResult> handlerResults)
        {
            await AssertBaseUserInformation();

            entityContext.ResultsExercises.Any(x => x.Exercise != null && x.Exercise.Name == "222ToDelete").Should().BeFalse();

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be(@$"Записей удалено: 1
======================

Выберите интересуюущую настройку для упражения {"222ToDelete".AddBoldAndQuotes()}
");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.SettingExercise, ButtonsSet.ExercisesList));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().BeNull();

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);
        }

        internal async Task AssertAct24(List<HandlerResult> handlerResults)
        {
            await AssertBaseUserInformation();

            entityContext.Exercises.Should().HaveCount(8);
            entityContext.Exercises.Any(x => x.Day != null && x.Day.Name == secondDayNameInSecondCycle && x.Name == "222ToDelete" && x.Mode == ExercisesMods.Timer)
               .Should().BeTrue();

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be(@$"Вы уверены?
======================

<b>Удаление упражнения приведёт к полной и безвозвратной потере информации о ваших тренировках с этим упражнением</b>
");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.ConfirmDelete, ButtonsSet.SettingExercise));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().HaveCount(1);

            KeyValuePair<string, string> firstParam = mainRouterHandlerResult.InformationSet.AdditionalParameters.First();
            firstParam.Key.Should().Be("DomainType");
            firstParam.Value.Should().Be("Exercise");

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);
        }

        internal async Task AssertAct25(List<HandlerResult> handlerResults)
        {
            await AssertBaseUserInformation();

            entityContext.Exercises.Should().HaveCount(7);
            entityContext.Exercises.Any(x => x.Day != null && x.Day.Name == secondDayNameInSecondCycle && x.Name == "222ToDelete" && x.Mode == ExercisesMods.Timer)
               .Should().BeFalse();

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be(@$"Упражнение {"222ToDelete".AddBoldAndQuotes()} удалёно!
======================

Выберите интересующее упражнение из дня {secondDayNameInSecondCycle.AddBoldAndQuotes()} ({secondCycleName.AddBold()})
");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.ExercisesList, ButtonsSet.SettingExercises));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().BeNull();

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);
        }

        internal async Task AssertAct26(List<HandlerResult> handlerResults)
        {
            await AssertBaseUserInformation();

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be($"Выберите интересующую настройку для упражнения {firstExerciseNameOnSecondDayInSecondCycle.AddBoldAndQuotes()} ({secondDayNameInSecondCycle.AddBold()}-{secondCycleName.AddBold()})");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.SettingExercise, ButtonsSet.ExercisesList));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().BeNull();

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);
        }

        internal async Task AssertAct27(List<HandlerResult> handlerResults)
        {
            await AssertBaseUserInformation();

            entityContext.Exercises.Any(x => x.Day != null && x.Day.Name == secondDayNameInSecondCycle).Should().BeTrue();
            entityContext.Exercises.Where(x => x.Day != null && x.Day.Name == firstDayNameInSecondCycle).Should().HaveCount(2);

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be(@$"Выберите день, в который хотите перенести упражнение {firstExerciseNameOnSecondDayInSecondCycle.AddBoldAndQuotes()}");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.ReplaceToDay, ButtonsSet.SettingExercise));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().BeNull();

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);
        }

        internal async Task AssertAct28(List<HandlerResult> handlerResults)
        {
            await AssertBaseUserInformation();

            entityContext.Exercises.Any(x => x.Day != null && x.Day.Name == secondDayNameInSecondCycle).Should().BeFalse();
            entityContext.Exercises.Where(x => x.Day != null && x.Day.Name == firstDayNameInSecondCycle).Should().HaveCount(3);

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be(@$"Упражнение {firstExerciseNameOnSecondDayInSecondCycle.AddBoldAndQuotes()} перенесено в день {firstDayNameInSecondCycle.AddBoldAndQuotes()}
======================

Выберите интересующую настройку для дня {secondDayNameInSecondCycle.AddBoldAndQuotes()} ({secondCycleName.AddBold()})
");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.SettingDay, ButtonsSet.DaysList));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().BeNull();

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);
        }

        internal async Task AssertAct29(List<HandlerResult> handlerResults)
        {
            await AssertBaseUserInformation();

            UserContext userContext = await AssertBaseUserContext();
            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            AssertBasePrimatyHandlerResult(handlerResults);

            MainRouterHandlerResult mainRouterHandlerResult = (MainRouterHandlerResult)handlerResults[1];

            mainRouterHandlerResult.InformationSet.Should().NotBeNull();
            mainRouterHandlerResult.InformationSet.Message.Should().Be($"Выберите интересующий раздел");
            mainRouterHandlerResult.InformationSet.ButtonsSets.Should().Be((ButtonsSet.Main, ButtonsSet.None));
            mainRouterHandlerResult.InformationSet.ParseMode.Should().Be(ParseMode.Html);
            mainRouterHandlerResult.InformationSet.AdditionalParameters.Should().BeNull();

            AssertBaseMainRouterHandlerResult(mainRouterHandlerResult);
        }
    }
}