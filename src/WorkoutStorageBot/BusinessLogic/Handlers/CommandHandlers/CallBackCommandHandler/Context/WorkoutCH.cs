using Microsoft.EntityFrameworkCore;
using WorkoutStorageBot.BusinessLogic.Context.Session;
using WorkoutStorageBot.BusinessLogic.Enums;
using WorkoutStorageBot.BusinessLogic.Extensions;
using WorkoutStorageBot.BusinessLogic.Helpers.CallbackQueryParser;
using WorkoutStorageBot.BusinessLogic.Helpers.Converters;
using WorkoutStorageBot.BusinessLogic.Helpers.SharedBusinessLogic;
using WorkoutStorageBot.Consts;
using WorkoutStorageBot.Core.Extensions;
using WorkoutStorageBot.Core.Helpers;
using WorkoutStorageBot.Model.AppContext;
using WorkoutStorageBot.Model.DTO.BusinessLogic;
using WorkoutStorageBot.Model.DTO.HandlerData.Command;
using WorkoutStorageBot.Model.DTO.InformationSetForSend;
using WorkoutStorageModels.Entities.BusinessLogic;

namespace WorkoutStorageBot.BusinessLogic.Handlers.CommandHandlers.CallBackCommandHandler.Context
{
    internal class WorkoutCH : CallBackCH
    {
        private static IReadOnlyDictionary<string, Func<WorkoutCH, CallBackCHTools, CancellationToken, Task<IInformationSet>>> commandMap
           = new Dictionary<string, Func<WorkoutCH, CallBackCHTools, CancellationToken, Task<IInformationSet>>>
           {
               { "Workout", (x, y, z) => Task.FromResult(x.WorkoutCommand(y)) },
               { "LastResults", (x, y, z) => x.LastResultsCommand(y, z) },
               { "StartFindResultsByDate", (x, y, z) => Task.FromResult(x.StartFindResultsByDateCommand(y)) },
               { "FindResultsByDate", (x, y, z) => x.FindResultsByDateCommand(y, z) },
               { "StartExerciseTimer", (x, y, z) => Task.FromResult(x.StartExerciseTimerCommand(y)) },
               { "StopExerciseTimer", (x, y, z) => Task.FromResult(x.StopExerciseTimerCommand(y)) },
               { "ShowExerciseTimer", (x, y, z) => Task.FromResult(x.ShowExerciseTimerCommand(y)) },
               { "ResetResultsExercise", (x, y, z) => Task.FromResult(x.ResetResultsExerciseCommand(y)) },
               { "SaveResultsExercise", (x, y, z) => x.SaveResultsExerciseCommand(y, z) },
           };

        private EntityContext Db { get; }
        private TimeProvider TimeProvider { get; }

        public WorkoutCH(EntityContext entityContext, TimeProvider timeProvider)
        : base()
        {
            this.Db = entityContext;
            this.TimeProvider = timeProvider;
        }

        protected override async Task<IInformationSet> GetInformationSet(CommandHandlerTools commandHandlerTools, CancellationToken cancellationToken)
        {
            CallBackCHTools callBackCHTools = (CallBackCHTools)commandHandlerTools;
            CallbackQueryParser callbackQueryParser = callBackCHTools.CallbackQueryParser;

            Func<WorkoutCH, CallBackCHTools, CancellationToken, Task<IInformationSet>> selectedCommand = GetSelectedCommand(callbackQueryParser.SubDirection);

            IInformationSet informationSet = await selectedCommand(this, callBackCHTools, cancellationToken);

            CheckInformationSet(informationSet, callbackQueryParser.Direction, callbackQueryParser.SubDirection);

            return informationSet;
        }

        protected Func<WorkoutCH, CallBackCHTools, CancellationToken, Task<IInformationSet>> GetSelectedCommand(string subDirection)
            => commandMap.GetValueOrDefault(subDirection)
                ?? throw new NotImplementedException($"Неожиданный callbackQueryParser.SubDirection: {subDirection}");

        private IInformationSet WorkoutCommand(CallBackCHTools callBackCHTools)
        {
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            currentUserContext.Navigation.ResetNavigation(); // not necessary, but just in case

            // immediately first set the active cycle as current
            currentUserContext.DataManager.SetCurrentDomain(currentUserContext.ActiveCycle.ThrowIfNull());

            ResponseTextBuilder responseTextBuilder = new ResponseTextBuilder($"Выберите тренировочный день или посмотрите предыдущие результаты из цикла {currentUserContext.DataManager.CurrentCycle.ThrowIfNull().Name.AddBoldAndQuotes()}");
            (ButtonsSet, ButtonsSet) buttonsSets = (ButtonsSet.DaysListWithLastWorkout, ButtonsSet.Main);

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private async Task<IInformationSet> LastResultsCommand(CallBackCHTools callBackCHTools, CancellationToken cancellationToken)
        {
            CallbackQueryParser callbackQueryParser = callBackCHTools.CallbackQueryParser;
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;
            TimeZoneInfo timeZone = TimeHelper.GetTimeZoneInfo(currentUserContext.UserInformation.TimeZoneId);

            ResponseTextBuilder responseTextBuilder;
            string information;
            (ButtonsSet, ButtonsSet) buttonsSets;

            switch (callbackQueryParser.DomainType)
            {
                case CommonConsts.DomainsAndEntities.Exercises:
                    IEnumerable<int> activeDayIDs = currentUserContext.ActiveCycle.ThrowIfNull().Days.Where(d => !d.IsArchive)
                                                                                                          .Select(d => d.Id);

                    List<int> activeExercisesIDsInActiveDays = await this.Db.Exercises.Where(e => !e.IsArchive && activeDayIDs.Contains(e.DayId))
                                                                                      .Select(e => e.Id)
                                                                                      .ToListAsync(cancellationToken);

                    // DateTime? потому что MaxAsync возвращает null, если у пользователя еще нет результатов по активным упражнения.
                    // Это именно прикол LINQ to Entities. В SQL функция MAX(column) над пустым множеством возвращает NULL.
                    DateTime? lastUtc = await this.Db.ResultsExercises.Where(re => activeExercisesIDsInActiveDays.Contains(re.ExerciseId))
                                                                      .MaxAsync(re => (DateTime?)re.DateTime, cancellationToken);

                    if (lastUtc == null)
                        information = "Не удалось получить результаты последней тренировки";
                    else
                    {
                        DateTime lastLocalDate = TimeHelper.ConvertUtcToUserLocalDateTime(lastUtc.Value, timeZone).Date;
                        
                        (DateTime StartUtc, DateTime EndUtcExclusive) lastDayRange = TimeHelper.GetUserDayUtcRange(lastLocalDate, timeZone);
                       
                        List<ResultExercise> lastTrainingResults = await this.Db.ResultsExercises.AsNoTracking()
                                                                                                 .Where(re => activeExercisesIDsInActiveDays.Contains(re.ExerciseId) &&
                                                                                                    re.DateTime >= lastDayRange.StartUtc &&
                                                                                                    re.DateTime < lastDayRange.EndUtcExclusive
                                                                                                  )
                                                                                                 .Include(e => e.Exercise)
                                                                                                 .ToListAsync(cancellationToken);

                        information = SharedExercisesAndResultsLogicHelper.GetInformationAboutLastExercises(lastLocalDate, lastTrainingResults);
                    }

                    responseTextBuilder = new ResponseTextBuilder("Последняя тренировка:", 
                                                                  information, 
                                                                  $"Выберите тренировочный день или посмотрите предыдущие результаты из цикла {currentUserContext.DataManager.CurrentCycle.ThrowIfNull().Name.AddBoldAndQuotes()}");
                    buttonsSets = (ButtonsSet.DaysListWithLastWorkout, ButtonsSet.Main);
                    break;

                case CommonConsts.DomainsAndEntities.Day:
                    List<int> exercisesIDs = currentUserContext.DataManager.CurrentDay.ThrowIfNull().Exercises.Where(e => !e.IsArchive)
                        .Select(d => d.Id)
                        .ToList();

                    IEnumerable<ResultExercise> lastResultsExercisesInCurrentDay;

                    if (exercisesIDs.Count > 0)
                    {
                        // Получаем все упражнения для дня
                        List<ResultExercise> allResultsForSelectedDay = await this.Db.ResultsExercises.AsNoTracking()
                            .Where(re => exercisesIDs.Contains(re.ExerciseId))
                            .Include(r => r.Exercise)
                            .ToListAsync(cancellationToken);

                        // Один раз конвертируем все UTC-даты в локальные даты пользователя
                        var resultsWithLocalDate = allResultsForSelectedDay
                            .Select(re => new
                            {
                                Result = re,
                                LocalDate = TimeHelper.ConvertUtcToUserLocalDateTime(re.DateTime, timeZone).Date
                            })
                            .ToList();

                        // Группируем по упражнению и находим максимальную локальную дату для каждого
                        var groupedByExercise = resultsWithLocalDate
                            .GroupBy(x => x.Result.ExerciseId)
                            .Select(group => new
                            {
                                ExerciseId = group.Key,
                                MaxLocalDate = group.Max(x => x.LocalDate),
                                Results = group.ToList()
                            })
                            .ToList();

                        // Берём только те записи, где локальная дата совпадает с максимальной для этого упражнения
                        lastResultsExercisesInCurrentDay = groupedByExercise
                            .SelectMany(g => g.Results.Where(x => x.LocalDate == g.MaxLocalDate).Select(x => x.Result))
                            .ToList();
                    }
                    else
                        lastResultsExercisesInCurrentDay = new List<ResultExercise>();

                    information = SharedExercisesAndResultsLogicHelper.GetInformationAboutLastDay(lastResultsExercisesInCurrentDay, timeZone);
                    responseTextBuilder = new ResponseTextBuilder("Последние результаты упражнений из этого дня:", 
                                                                  information, 
                                                                  $"Выберите упражнение или посмотрите предыдущие результаты дня {currentUserContext.DataManager.CurrentDay.ThrowIfNull().Name.AddBold()} ({currentUserContext.DataManager.CurrentCycle.ThrowIfNull().Name.AddBold()})");
                    buttonsSets = (ButtonsSet.ExercisesListWithLastWorkoutForDay, ButtonsSet.DaysListWithLastWorkout);
                    break;
                default:
                    throw new NotImplementedException($"Неожиданный CallbackQueryParser.DomainType: {callbackQueryParser.DomainType}");
            }

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private IInformationSet StartFindResultsByDateCommand(CallBackCHTools callBackCHTools)
        {
            CallbackQueryParser callbackQueryParser = callBackCHTools.CallbackQueryParser;
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            ResponseTextBuilder responseTextBuilder = new ResponseTextBuilder($"Введите дату искомой тренировки", CommonConsts.Exercise.FindResultsByDateFormat);
            (ButtonsSet, ButtonsSet) buttonsSets;

            switch (callbackQueryParser.DomainType)
            {
                case CommonConsts.DomainsAndEntities.Exercises:

                    currentUserContext.Navigation.SetMessageNavigationTarget(MessageNavigationTarget.FindResultsByDate);

                    buttonsSets = (ButtonsSet.None, ButtonsSet.DaysListWithLastWorkout);

                    break;

                case CommonConsts.DomainsAndEntities.Day:

                    currentUserContext.Navigation.SetMessageNavigationTarget(MessageNavigationTarget.FindResultsByDateInDay);

                    buttonsSets = (ButtonsSet.None, ButtonsSet.ExercisesListWithLastWorkoutForDay);

                    break;

                default:
                    throw new NotImplementedException($"Неожиданный CallbackQueryParser.DomainType: {callbackQueryParser.DomainType}");
            }

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private async Task<IInformationSet> FindResultsByDateCommand(CallBackCHTools callBackCHTools, CancellationToken cancellationToken)
        {
            CallbackQueryParser callbackQueryParser = callBackCHTools.CallbackQueryParser;
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            string finderDate = callbackQueryParser.GetRequiredAdditionalParameter(0);

            bool isNeedFindByCurrentDay = callbackQueryParser.DomainType == CommonConsts.DomainsAndEntities.Exercise;

            string target = isNeedFindByCurrentDay
                    ? $"Выберите упражнение или посмотрите предыдущие результаты дня {currentUserContext.DataManager.CurrentDay.ThrowIfNull().Name.AddBoldAndQuotes()} ({currentUserContext.DataManager.CurrentCycle.ThrowIfNull().Name.AddBold()})"
                    : $"Выберите тренировочный день или посмотрите предыдущие результаты из цикла {currentUserContext.DataManager.CurrentCycle.ThrowIfNull().Name.AddBoldAndQuotes()}";
         
            IInformationSet informationSet;

            DateTime currentUserDateTime = TimeHelper.GetCurrentUserLocalDateTime(this.TimeProvider, TimeHelper.GetTimeZoneInfo(currentUserContext.UserInformation.TimeZoneId));

            if (!TimeHelper.TryParseUserDate(finderDate, currentUserDateTime, out DateTime dateTime))
            {
                (ButtonsSet, ButtonsSet) buttonsSets = isNeedFindByCurrentDay
                    ? (ButtonsSet.None, ButtonsSet.ExercisesListWithLastWorkoutForDay)
                    : (ButtonsSet.None, ButtonsSet.DaysListWithLastWorkout);

                ResponseTextBuilder responseConverter = new ResponseTextBuilder($"Не удалось найти данные, т.к. не удалось распарсить дату '{finderDate}'", target);

                informationSet = new MessageInformationSet(responseConverter.Build(), buttonsSets);

                return informationSet;
            }

            informationSet = await SharedExercisesAndResultsLogicHelper.GetInformationSetWithTextResultsByDateCommand(this.Db, 
                                                                                                                      currentUserContext, 
                                                                                                                      dateTime, 
                                                                                                                      isNeedFindByCurrentDay,
                                                                                                                      cancellationToken);

            return informationSet;
        }

        private IInformationSet StartExerciseTimerCommand(CallBackCHTools callBackCHTools)
        {
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            currentUserContext.DataManager.SetStartDateTimeToExerciseTimer(this.TimeProvider.GetUtcNow().UtcDateTime);

            ResponseTextBuilder responseTextBuilder = new ResponseTextBuilder("Таймер запущен");
            (ButtonsSet, ButtonsSet) buttonsSets = (ButtonsSet.FixExerciseTimer, ButtonsSet.None);

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private IInformationSet StopExerciseTimerCommand(CallBackCHTools callBackCHTools)
        {
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            string timerValue = GetTimerValue(callBackCHTools);

            DTOResultExercise resultExercise = new DTOResultExercise() { FreeResult = timerValue, DateTime = this.TimeProvider.GetUtcNow().UtcDateTime };
            
            currentUserContext.DataManager.AddTempResultsExercise([resultExercise]);

            currentUserContext.DataManager.ResetExerciseTimer();

            currentUserContext.Navigation.SetMessageNavigationTarget(MessageNavigationTarget.AddCommentForExerciseTimer);

            ResponseTextBuilder responseTextBuilder = new ResponseTextBuilder($"Результат: {timerValue.AddBold()}", 
                "Если требуется, введите комментарий к результату или выберите интересующее действие");
            (ButtonsSet, ButtonsSet) buttonsSets = (ButtonsSet.SaveResultsExercise, ButtonsSet.None);

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private IInformationSet ShowExerciseTimerCommand(CallBackCHTools callBackCHTools)
        {
            string timerValue = GetTimerValue(callBackCHTools);

            ResponseTextBuilder responseTextBuilder = new ResponseTextBuilder($"С момента запуска таймера прошло: {timerValue.AddBold()}",
                "Выберите интересующее действие");
            (ButtonsSet, ButtonsSet) buttonsSets = (ButtonsSet.FixExerciseTimer, ButtonsSet.None);

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private IInformationSet ResetResultsExerciseCommand(CallBackCHTools callBackCHTools)
        {
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            currentUserContext.Navigation.ResetMessageNavigationTarget();

            currentUserContext.DataManager.ResetTempResultsExercise();

            ResponseTextBuilder responseTextBuilder = new ResponseTextBuilder($"Результат упражнения '{currentUserContext.DataManager.CurrentExercise.ThrowIfNull().Name.AddBoldAndQuotes()}' был сброшен",
                $"Выберите упражнение или посмотрите предыдущие результаты дня {currentUserContext.DataManager.CurrentDay.ThrowIfNull().Name.AddBold()} ({currentUserContext.DataManager.CurrentCycle.ThrowIfNull().Name.AddBold()})");
            (ButtonsSet, ButtonsSet) buttonsSets = (ButtonsSet.ExercisesListWithLastWorkoutForDay, ButtonsSet.DaysListWithLastWorkout);

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private async Task<IInformationSet> SaveResultsExerciseCommand(CallBackCHTools callBackCHTools, CancellationToken cancellationToken)
        {
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            foreach (DTOResultExercise tempResultsExercise in currentUserContext.DataManager.TempResultsExercise.ThrowIfNull())
            {
                tempResultsExercise.Exercise = currentUserContext.DataManager.CurrentExercise;
                currentUserContext.DataManager.CurrentExercise.ThrowIfNull().ResultsExercise.Add(tempResultsExercise);
            }
            await this.Db.AddEntities(currentUserContext.DataManager.TempResultsExercise, cancellationToken);

            currentUserContext.DataManager.ResetTempResultsExercise();

            currentUserContext.Navigation.ResetMessageNavigationTarget();

            ResponseTextBuilder responseTextBuilder = new ResponseTextBuilder("Введённые данные сохранены", 
                $"Выберите упражнение или посмотрите предыдущие результаты дня {currentUserContext.DataManager.CurrentDay.ThrowIfNull().Name.AddBoldAndQuotes()}");
            (ButtonsSet, ButtonsSet) buttonsSets = (ButtonsSet.ExercisesListWithLastWorkoutForDay, ButtonsSet.DaysListWithLastWorkout);

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }
        
        private string GetTimerValue(CallBackCHTools callBackCHTools)
        {
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;
            
            DateTime currentTime = this.TimeProvider.GetUtcNow().UtcDateTime;

            TimeSpan timerResult = currentTime.Subtract(currentUserContext.DataManager.ExerciseTimer);

            string timerResultStr = $"{timerResult.ToString(CommonConsts.Common.TimeFormatTimeSpan)}";

            return timerResultStr;
        }
    }
}