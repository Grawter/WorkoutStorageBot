using WorkoutStorageBot.BusinessLogic.Context.Session;
using WorkoutStorageBot.BusinessLogic.Context.StepStore;
using WorkoutStorageBot.BusinessLogic.Enums;
using WorkoutStorageBot.BusinessLogic.Extensions;
using WorkoutStorageBot.BusinessLogic.Helpers.CallbackQueryParser;
using WorkoutStorageBot.BusinessLogic.Helpers.Converters;
using WorkoutStorageBot.Core.Extensions;
using WorkoutStorageBot.Model.DTO.HandlerData.Command;
using WorkoutStorageBot.Model.DTO.InformationSetForSend;

namespace WorkoutStorageBot.BusinessLogic.Handlers.CommandHandlers.CallBackCommandHandler.Context
{
    internal class CommonCH : CallBackCH
    {
        private static IReadOnlyDictionary<string, Func<CommonCH, CallBackCHTools, CancellationToken, Task<IInformationSet>>> commandMap
            = new Dictionary<string, Func<CommonCH, CallBackCHTools, CancellationToken, Task<IInformationSet>>>
            {
                { "ToMain", (x, y, z) => Task.FromResult(x.ToMainCommand(y)) },
                { "Back", (x, y, z) => Task.FromResult(x.BackCommand(y)) },
            };

        public CommonCH() 
            : base()
        { }

        protected override async Task<IInformationSet> GetInformationSet(CommandHandlerTools commandHandlerTools, CancellationToken cancellationToken)
        {
            CallBackCHTools callBackCHTools = (CallBackCHTools)commandHandlerTools;
            CallbackQueryParser callbackQueryParser = callBackCHTools.CallbackQueryParser;

            Func<CommonCH, CallBackCHTools, CancellationToken, Task<IInformationSet>> selectedCommand = GetSelectedCommand(callbackQueryParser.SubDirection);

            IInformationSet informationSet = await selectedCommand(this, callBackCHTools, cancellationToken);

            CheckInformationSet(informationSet, callbackQueryParser.Direction, callbackQueryParser.SubDirection);

            return informationSet;
        }

        protected Func<CommonCH, CallBackCHTools, CancellationToken, Task<IInformationSet>> GetSelectedCommand(string subDirection)
            => commandMap.GetValueOrDefault(subDirection)
                ?? throw new NotImplementedException($"Неожиданный callbackQueryParser.SubDirection: {subDirection}");

        private IInformationSet ToMainCommand(CallBackCHTools callBackCHTools)
        {
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            currentUserContext.DataManager.ResetAll();

            StepInformation mainStep = StepStorage.GetMainStep();

            currentUserContext.Navigation.SetQueryFrom(mainStep.QueryFrom);
            currentUserContext.Navigation.ResetMessageNavigationTarget();

            ResponseTextBuilder responseTextBuilder = new ResponseTextBuilder(mainStep.Message);
            (ButtonsSet, ButtonsSet) buttonsSets = (mainStep.ButtonsSet, mainStep.BackButtonsSet);

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private IInformationSet BackCommand(CallBackCHTools callBackCHTools)
        {
            CallbackQueryParser callbackQueryParser = callBackCHTools.CallbackQueryParser;
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            string buttonsSetStr = callbackQueryParser.GetRequiredAdditionalParameter(0);

            if (!buttonsSetStr.TryParseToEnum(out ButtonsSet previousButtonsSet))
                throw new InvalidOperationException($"Не удалось получить информацию о шаге по buttonsSetStr = '{buttonsSetStr}'");

            StepInformation previousStep = StepStorage.GetStep(previousButtonsSet);

            currentUserContext.Navigation.SetQueryFrom(previousStep.QueryFrom);
            currentUserContext.Navigation.ResetMessageNavigationTarget();

            string target;

            switch(previousStep.ButtonsSet)
            {
                case ButtonsSet.DaysListWithLastWorkout:
                case ButtonsSet.SettingCycle:
                case ButtonsSet.SettingDays:
                case ButtonsSet.DaysList:
                    target = $"{previousStep.Message} {currentUserContext.DataManager.CurrentCycle.ThrowIfNull().Name.AddBoldAndQuotes()}";
                    break;

                case ButtonsSet.ExercisesListWithLastWorkoutForDay:
                case ButtonsSet.SettingDay:
                case ButtonsSet.SettingExercises:
                case ButtonsSet.ExercisesList:
                    target = $"{previousStep.Message} {currentUserContext.DataManager.CurrentDay.ThrowIfNull().Name.AddBoldAndQuotes()} ({currentUserContext.DataManager.CurrentCycle.ThrowIfNull().Name.AddBold()})";
                    break;

                case ButtonsSet.SettingExercise:
                    target = $"{previousStep.Message} {currentUserContext.DataManager.CurrentExercise.ThrowIfNull().Name.AddBoldAndQuotes()} ({currentUserContext.DataManager.CurrentDay.ThrowIfNull().Name.AddBold()}-{currentUserContext.DataManager.CurrentCycle.ThrowIfNull().Name.AddBold()})";
                    break;

                default:
                    target = previousStep.Message;
                break;
            }

            ResponseTextBuilder responseTextBuilder = new ResponseTextBuilder(target);

            (ButtonsSet, ButtonsSet) buttonsSets = (previousStep.ButtonsSet, previousStep.BackButtonsSet);

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }
    }
}