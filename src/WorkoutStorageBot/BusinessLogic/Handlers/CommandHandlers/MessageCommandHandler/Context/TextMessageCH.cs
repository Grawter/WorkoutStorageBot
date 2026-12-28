using Microsoft.EntityFrameworkCore;
using System.Diagnostics.CodeAnalysis;
using Telegram.Bot.Types.Enums;
using WorkoutStorageBot.BusinessLogic.Context.Global.ContextKeeper;
using WorkoutStorageBot.BusinessLogic.Context.Global.LimitsKeeper;
using WorkoutStorageBot.BusinessLogic.Context.Session;
using WorkoutStorageBot.BusinessLogic.Enums;
using WorkoutStorageBot.BusinessLogic.Extensions;
using WorkoutStorageBot.BusinessLogic.Helpers.Converters;
using WorkoutStorageBot.BusinessLogic.Helpers.SharedBusinessLogic;
using WorkoutStorageBot.BusinessLogic.Repositories;
using WorkoutStorageBot.Consts;
using WorkoutStorageBot.Core.Extensions;
using WorkoutStorageBot.Core.Helpers;
using WorkoutStorageBot.Core.Sender;
using WorkoutStorageBot.Model.DTO.BusinessLogic;
using WorkoutStorageBot.Model.DTO.HandlerData.Command;
using WorkoutStorageBot.Model.DTO.InformationSetForSend;
using WorkoutStorageBot.Model.Interfaces;
using WorkoutStorageModels.AppContext;
using WorkoutStorageModels.Entities.BusinessLogic;
using WorkoutStorageModels.Entities.Core.Logging;

namespace WorkoutStorageBot.BusinessLogic.Handlers.CommandHandlers.MessageCommandHandler.Context
{
    internal class TextMessageCH : MessageCH
    {
        private static IReadOnlyDictionary<MessageNavigationTarget, Func<TextMessageCH, TextMessageCHTools, CancellationToken, Task<IInformationSet>>> commandMap
           = new Dictionary<MessageNavigationTarget, Func<TextMessageCH, TextMessageCHTools, CancellationToken, Task<IInformationSet>>>
           {
               { MessageNavigationTarget.Default, (x, y, z) => Task.FromResult(x.DefaultCommand(y)) },
               { MessageNavigationTarget.AddCycle, (x, y, z)  => x.AddCycleCommand(y, z) },
               { MessageNavigationTarget.AddDays, (x, y, z)  => x.AddDaysCommand(y, z) },
               { MessageNavigationTarget.AddExercises, (x, y, z)  => Task.FromResult(x.AddExercisesCommand(y)) },
               { MessageNavigationTarget.AddResultForExercise, (x, y, z)  => Task.FromResult(x.AddResultForExerciseCommand(y)) },
               { MessageNavigationTarget.AddCommentForExerciseTimer, (x, y, z)  => x.AddCommentForExerciseTimerCommand(y, z) },
               { MessageNavigationTarget.ChangeNameCycle, (x, y, z)  => x.ChangeNameCommand(y, domainType: DomainType.Cycle, z) },
               { MessageNavigationTarget.ChangeNameDay, (x, y, z)  => x.ChangeNameCommand(y, domainType: DomainType.Day, z) },
               { MessageNavigationTarget.ChangeNameExercise, (x, y, z)  => x.ChangeNameCommand(y, domainType: DomainType.Exercise, z) },
               { MessageNavigationTarget.FindResultsByDate, (x, y, z)  => x.FindResultsByDateCommand(y, isNeedFindByCurrentDay: false, z) },
               { MessageNavigationTarget.FindResultsByDateInDay, (x, y, z)  => x.FindResultsByDateCommand(y, isNeedFindByCurrentDay: true, z) },
               { MessageNavigationTarget.FindLogByID, (x, y, z)  => x.FindLogByIDCommand(y, isEventID: false, z) },
               { MessageNavigationTarget.FindLogByEventID, (x, y, z)  => x.FindLogByIDCommand(y, isEventID: true, z) },
               { MessageNavigationTarget.SendMessageToUser, (x, y, z)  => x.SendMessageToUserCommand(y, z) },
               { MessageNavigationTarget.SendMessagesToActiveUsers, (x, y, z)  => x.MassiveSendMessagesToUsersCommand(y, isNeedFromDB: false, z) },
               { MessageNavigationTarget.SendMessagesToAllUsers, (x, y, z)  => x.MassiveSendMessagesToUsersCommand(y, isNeedFromDB: true, z) },
               { MessageNavigationTarget.ChangeUserState, (x, y, z)  => x.ChangeUserStateCommand(y, z) },
               { MessageNavigationTarget.ChangeUserLimitsMods, (x, y, z)  => x.ChangeUserLimitsModsCommand(y, z) },
               { MessageNavigationTarget.DeleteUser, (x, y, z)  => x.DeleteUserCommand(y, z) },
               { MessageNavigationTarget.DeleteResultsExercise, (x, y, z)  => x.DeleteResultsExerciseCommand(y, z) },
           };

        private EntityContext Db { get; }
        private LogsRepository LogsRepository { get; }
        private UserInformationRepository UserInformationRepository { get; }
        private IBotResponseSender BotResponseSender { get; }
        private IContextKeeper ContextKeeper { get; }
        private ILimitsKeeper LimitsKeeper { get; }
        private TimeProvider TimeProvider { get; }

        public TextMessageCH(EntityContext entityContext,
                             LogsRepository logsRepository,
                             UserInformationRepository userInformationRepository,
                             IBotResponseSender botResponseSender,
                             IContextKeeper contextKeeper,
                             ILimitsKeeper limitsKeeper,
                             TimeProvider timeProvider
                             ) 
            : base()
        {
            this.Db = entityContext;
            this.LogsRepository = logsRepository;
            this.UserInformationRepository = userInformationRepository;
            this.BotResponseSender = botResponseSender;
            this.ContextKeeper = contextKeeper;
            this.LimitsKeeper = limitsKeeper;
            this.TimeProvider = timeProvider;
        }

        protected override async Task<IInformationSet> GetInformationSet(CommandHandlerTools commandHandlerTools, CancellationToken cancellationToken)
        {
            TextMessageCHTools textMessageCHTools = (TextMessageCHTools)commandHandlerTools;
            MessageNavigationTarget messageNavigationTarget = textMessageCHTools.HandlerResult.CurrentUserContext.Navigation.MessageNavigationTarget;

            Func<TextMessageCH, TextMessageCHTools, CancellationToken, Task<IInformationSet>> selectedCommand = GetSelectedCommand(messageNavigationTarget);

            IInformationSet informationSet = await selectedCommand(this, textMessageCHTools, cancellationToken);

            CheckInformationSet(informationSet, messageNavigationTarget);

            return informationSet;
        }

        protected Func<TextMessageCH, TextMessageCHTools, CancellationToken, Task<IInformationSet>> GetSelectedCommand(MessageNavigationTarget messageNavigationTarget)
            => commandMap.GetValueOrDefault(messageNavigationTarget) 
            ?? throw new NotImplementedException($"Неожиданный CurrentUserContext.Navigation.MessageNavigationTarget: {messageNavigationTarget}");

        private IInformationSet DefaultCommand(TextMessageCHTools textMessageCHTools)
        {
            MessageTextBuilder messageTextBuilder = textMessageCHTools.MessageTextBuilder;
            UserContext currentUserContext = textMessageCHTools.HandlerResult.CurrentUserContext;

            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets;

            switch (messageTextBuilder.RemoveCompletely().Build().ToLower())
            {
                case "/start":
                    if (currentUserContext.ActiveCycle != null)
                    {
                        responseTextBuilder = new ResponseTextBuilder("Выберите интересующий раздел");
                        buttonsSets = (ButtonsSet.Main, ButtonsSet.None);
                    }
                    else
                    {
                        currentUserContext.Navigation.SetQueryFrom(QueryFrom.Start);

                        responseTextBuilder = new ResponseTextBuilder("Начнём");
                        buttonsSets = (ButtonsSet.AddCycle, ButtonsSet.None);
                    }
                    break;

                default:
                    responseTextBuilder = new ResponseTextBuilder($"Неизвестная команда: {messageTextBuilder.Build().AddBoldAndQuotes()}", 
                        $"Для получения разделов воспользуйтесь командой {"/Start".AddBoldAndQuotes()}");
                    buttonsSets = (ButtonsSet.None, ButtonsSet.None);
                    break;
            }

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private async Task<IInformationSet> AddCycleCommand(TextMessageCHTools textMessageCHTools, CancellationToken cancellationToken)
        {
            MessageTextBuilder messageTextBuilder = textMessageCHTools.MessageTextBuilder;
            UserContext currentUserContext = textMessageCHTools.HandlerResult.CurrentUserContext;

            messageTextBuilder.RemoveCompletely().WithoutServiceSymbol();

            string domainName = messageTextBuilder.Build();

            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets;
            IInformationSet informationSet;

            if (AlreadyExistDomainWithName(currentUserContext, domainName, DomainType.Cycle))
            {
                responseTextBuilder = new ResponseTextBuilder("Ошибка при добавлении названия!", $"Цикл с названием {domainName.AddBoldAndQuotes()} уже существует",
                    "Ввведите другое название тренировочного цикла");
                buttonsSets = GetButtonsSetIfFailedSaveNewDomainValue(currentUserContext, ButtonsSet.SettingCycles);

                informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

                return informationSet;
            }

            bool isNeedSetActiveCycle = currentUserContext.ActiveCycle == null ? true : false;
            DTOCycle currentCycle = currentUserContext.DataManager.CreateAndSetCurrentCycle(messageTextBuilder.Build(), isNeedSetActiveCycle, currentUserContext.UserInformation);

            if (isNeedSetActiveCycle)
                currentUserContext.SetNewActiveCycleForce(currentCycle);

            currentUserContext.UserInformation.Cycles.Add(currentCycle);
            await this.Db.AddEntity(currentCycle, cancellationToken);

            currentUserContext.DataManager.CurrentCycle.ThrowIfNull();

            switch (currentUserContext.Navigation.QueryFrom)
            {
                case QueryFrom.Start:
                    currentUserContext.Navigation.SetMessageNavigationTarget(MessageNavigationTarget.AddDays);

                    responseTextBuilder = new ResponseTextBuilder($"Цикл {currentUserContext.DataManager.CurrentCycle.Name.AddBoldAndQuotes()} сохранён",
                        $"Введите название тренирочного дня для цикла {currentUserContext.DataManager.CurrentCycle.Name.AddBoldAndQuotes()}");
                    buttonsSets = (ButtonsSet.None, ButtonsSet.None);
                    break;

                case QueryFrom.Settings:
                    currentUserContext.Navigation.ResetMessageNavigationTarget();

                    responseTextBuilder = new ResponseTextBuilder($"Цикл {currentUserContext.DataManager.CurrentCycle.Name.AddBoldAndQuotes()} сохранён",
                        "Выберите дальнейшие действия");
                    buttonsSets = (ButtonsSet.AddDays, ButtonsSet.SettingCycles);

                    break;
                default:
                    throw new NotImplementedException($"Неожиданный CurrentUserContext.Navigation.QueryFrom: {currentUserContext.Navigation.QueryFrom}");
            }

            informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private async Task<IInformationSet> AddDaysCommand(TextMessageCHTools textMessageCHTools, CancellationToken cancellationToken)
        {
            MessageTextBuilder messageTextBuilder = textMessageCHTools.MessageTextBuilder;
            UserContext currentUserContext = textMessageCHTools.HandlerResult.CurrentUserContext;

            messageTextBuilder.RemoveCompletely().WithoutServiceSymbol();

            string domainName = messageTextBuilder.Build();

            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets;
            IInformationSet informationSet;

            currentUserContext.DataManager.CurrentCycle.ThrowIfNull();

            if (AlreadyExistDomainWithName(currentUserContext, domainName, DomainType.Day))
            {
                responseTextBuilder = new ResponseTextBuilder("Ошибка при сохранении!", $"В этом цикле уже существует день с названием {domainName.AddBoldAndQuotes()}",
            $"Ввведите другое название дня для цикла {currentUserContext.DataManager.CurrentCycle.Name.AddBoldAndQuotes()}");

                buttonsSets = GetButtonsSetIfFailedSaveNewDomainValue(currentUserContext, ButtonsSet.SettingDays);

                informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

                return informationSet;
            }

            DTODay currentDay = currentUserContext.DataManager.CreateAndSetCurrentDay(domainName);

            currentUserContext.DataManager.CurrentCycle.Days.Add(currentDay);

            await this.Db.AddEntity(currentDay, cancellationToken);

            switch (currentUserContext.Navigation.QueryFrom)
            {
                case QueryFrom.Start:
                    currentUserContext.Navigation.SetMessageNavigationTarget(MessageNavigationTarget.AddExercises);

                    responseTextBuilder = new ResponseTextBuilder($"День {currentDay.Name.AddBoldAndQuotes()} сохранён в цикле {currentUserContext.DataManager.CurrentCycle.Name.AddBold()}",
                        $"Введите название упражения для этого дня.{Environment.NewLine}{CommonConsts.Exercise.ExamplesTypesExercise}", 
                        CommonConsts.Exercise.InputFormatExercise);
                    buttonsSets = (ButtonsSet.None, ButtonsSet.None);
                    break;

                case QueryFrom.Settings:
                    currentUserContext.Navigation.ResetMessageNavigationTarget();

                    responseTextBuilder = new ResponseTextBuilder($"День {currentDay.Name.AddBoldAndQuotes()} сохранён в цикле {currentUserContext.DataManager.CurrentCycle.Name.AddBold()}");
                    buttonsSets = (ButtonsSet.AddExercises, ButtonsSet.SettingDays);

                    break;
                default:
                    throw new NotImplementedException($"Неожиданный CurrentUserContext.Navigation.QueryFrom: {currentUserContext.Navigation.QueryFrom}");
            }

            informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private IInformationSet AddExercisesCommand(TextMessageCHTools textMessageCHTools)
        {
            MessageTextBuilder messageTextBuilder = textMessageCHTools.MessageTextBuilder;
            UserContext currentUserContext = textMessageCHTools.HandlerResult.CurrentUserContext;

            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets;
            IInformationSet informationSet;

            currentUserContext.DataManager.CurrentDay.ThrowIfNull();

            messageTextBuilder.RemoveCompletely(80).WithoutServiceSymbol();

            string? error = null;

            (List<DTOExercise> Exercises, string? Error) resultGettingExerciseFromText = SharedExercisesAndResultsLogicHelper.GetExercisesFromText(messageTextBuilder.Build());
            error = resultGettingExerciseFromText.Error;

            if (string.IsNullOrWhiteSpace(error))
            {
                // Сначала нужна общая проверка, есть ли в текущем дне добавляемое упражнение
                foreach (DTOExercise exercise in resultGettingExerciseFromText.Exercises)
                {
                    if (AlreadyExistDomainWithName(currentUserContext, exercise.Name, DomainType.Exercise))
                    {
                        error = $"В этом дне уже существует упражнение с названием {exercise.Name.AddBoldAndQuotes()}";
                        break;
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(error) && currentUserContext.DataManager.TryAddTempExercises(resultGettingExerciseFromText.Exercises, out error))
            {
                responseTextBuilder = new ResponseTextBuilder("Упражнение(я) зафиксировано(ы)",
                    $"Введите след. упражнение(я) для дня {currentUserContext.DataManager.CurrentDay.Name.AddBoldAndQuotes()} либо нажмите {"Сохранить".AddQuotes()} для сохранения зафиксированных упражнений");
                buttonsSets = (ButtonsSet.SaveExercises, ButtonsSet.None);
            }
            else
            {
                responseTextBuilder = new ResponseTextBuilder("Упражнение(я) не зафиксировано(ы)!", error, "textForReplace");

                switch (currentUserContext.Navigation.QueryFrom)
                {
                    case QueryFrom.Start:

                        responseTextBuilder.ResetTarget(@$"Введите другое(ие) упражнение(й) для дня {currentUserContext.DataManager.CurrentDay.Name.AddBoldAndQuotes()}

{CommonConsts.Exercise.InputFormatExercise}");
                        buttonsSets = (ButtonsSet.None, ButtonsSet.None);

                        break;

                    case QueryFrom.Settings:

                        responseTextBuilder.ResetTarget(@$"Сбросьте текущие упражнения, чтобы вернуться обратно или введите другое(ие) упражнение(й) для дня {currentUserContext.DataManager.CurrentDay.Name.AddBoldAndQuotes()}

{CommonConsts.Exercise.InputFormatExercise}");
                        buttonsSets = (ButtonsSet.ResetTempDomains, ButtonsSet.None);

                        Dictionary<string, string> additionalParameters = new Dictionary<string, string>() { { "type", CommonConsts.DomainsAndEntities.Exercise } };

                        informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets, additionalParameters);

                        return informationSet;

                    default:
                        throw new NotImplementedException($"Неожиданный CurrentUserContext.Navigation.QueryFrom: {currentUserContext.Navigation.QueryFrom}");
                }
            }

            informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private IInformationSet AddResultForExerciseCommand(TextMessageCHTools textMessageCHTools)
        {
            MessageTextBuilder messageTextBuilder = textMessageCHTools.MessageTextBuilder;
            UserContext currentUserContext = textMessageCHTools.HandlerResult.CurrentUserContext;

            messageTextBuilder.RemoveCompletely(80).WithoutServiceSymbol();

            DTOExercise currentExercise = currentUserContext.DataManager.CurrentExercise.ThrowIfNull();

            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets;

            (List<DTOResultExercise> ResultsExercise, string? Error) result = SharedExercisesAndResultsLogicHelper.GetResultsExerciseFromText(messageTextBuilder.Build(), currentExercise.Mode, this.TimeProvider);

            if (string.IsNullOrWhiteSpace(result.Error))
            {
                currentUserContext.DataManager.AddTempResultsExercise(result.ResultsExercise);

                responseTextBuilder = new ResponseTextBuilder("Подход(ы) зафиксирован(ы)",
                @$"Введите результат след. подхода для упражения {currentUserContext.DataManager.CurrentExercise.Name.AddBoldAndQuotes()}
либо нажмите {"Сохранить".AddQuotes()} для сохранения указанных подходов");

                buttonsSets = (ButtonsSet.SaveResultsExercise, ButtonsSet.None);
            }
            else
            {
                string inputFormatExerciseResult = currentExercise.Mode switch
                {
                    ExercisesMods.Count => CommonConsts.ResultExercise.InputFormatExerciseResultCount,
                    ExercisesMods.WeightCount => CommonConsts.ResultExercise.InputFormatExerciseResultWeightCount,
                    ExercisesMods.Timer => CommonConsts.ResultExercise.InputFormatExerciseResultTimer,
                    ExercisesMods.FreeResult => CommonConsts.ResultExercise.InputFormatExerciseResultFreeResult,
                    _ => throw new NotImplementedException($"Неожиданный тип упражнения: {currentExercise.Mode.ToString()}")
                };

                responseTextBuilder = new ResponseTextBuilder(result.Error,
                    inputFormatExerciseResult,
                    $"Сбросьте текущие результаты, чтобы вернуться обратно или введите результат заново для упражения {currentUserContext.DataManager.CurrentExercise.Name.AddBoldAndQuotes()}");
                buttonsSets = (ButtonsSet.ResetResultsExercise, ButtonsSet.None);
            }

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private async Task<IInformationSet> AddCommentForExerciseTimerCommand(TextMessageCHTools textMessageCHTools, CancellationToken cancellationToken)
        {
            MessageTextBuilder messageTextBuilder = textMessageCHTools.MessageTextBuilder;
            UserContext currentUserContext = textMessageCHTools.HandlerResult.CurrentUserContext;

            string comment = messageTextBuilder.RemoveCompletely(50).WithoutServiceSymbol().Build();

            DTOResultExercise resultExercise = currentUserContext.DataManager.TempResultsExercise.ThrowIfNull().Single();
            resultExercise.FreeResult += $" / {comment}";

            resultExercise.Exercise = currentUserContext.DataManager.CurrentExercise;
            currentUserContext.DataManager.CurrentExercise.ThrowIfNull().ResultsExercise.Add(resultExercise);
            await this.Db.AddEntity(resultExercise, cancellationToken);

            currentUserContext.DataManager.ResetTempResultsExercise();

            currentUserContext.Navigation.ResetMessageNavigationTarget();

            ResponseTextBuilder responseTextBuilder = new ResponseTextBuilder(resultExercise.FreeResult.AddBold(), "Введённые данные сохранены", 
                $"Выберите упражнение или посмотрите предыдущие результаты дня {currentUserContext.DataManager.CurrentDay.ThrowIfNull().Name.AddBoldAndQuotes()}");
            (ButtonsSet, ButtonsSet) buttonsSets = (ButtonsSet.ExercisesListWithLastWorkoutForDay, ButtonsSet.DaysListWithLastWorkout);

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private async Task<IInformationSet> ChangeNameCommand(TextMessageCHTools textMessageCHTools, DomainType domainType, CancellationToken cancellationToken)
        {
            MessageTextBuilder messageTextBuilder = textMessageCHTools.MessageTextBuilder;
            UserContext currentUserContext = textMessageCHTools.HandlerResult.CurrentUserContext;

            messageTextBuilder.RemoveCompletely(25).WithoutServiceSymbol();

            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets;
            IInformationSet informationSet;

            string domainName = messageTextBuilder.Build();

            switch (domainType)
            {
                case DomainType.Cycle:
                    if (AlreadyExistDomainWithName(currentUserContext, domainName, DomainType.Cycle))
                    {
                        responseTextBuilder = new ResponseTextBuilder("Ошибка при добавлении названия!", $"Цикл с названием {domainName.AddBoldAndQuotes()} уже существует",
                            "Ввведите другое название тренировочного цикла");
                        buttonsSets = GetButtonsSetIfFailedSaveNewDomainValue(currentUserContext, ButtonsSet.SettingCycles);

                        informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

                        return informationSet;
                    }

                    responseTextBuilder = new ResponseTextBuilder("Название цикла сохранено!");
                    buttonsSets = (ButtonsSet.SettingCycle, ButtonsSet.CyclesList);
                    break;

                case DomainType.Day:
                    if (AlreadyExistDomainWithName(currentUserContext, domainName, DomainType.Day))
                    {
                        responseTextBuilder = new ResponseTextBuilder("Ошибка при сохранении!", $"В этом цикле уже существует день с названием {domainName.AddBoldAndQuotes()}",
                    $"Ввведите другое название дня для цикла {currentUserContext.DataManager.CurrentCycle.ThrowIfNull().Name.AddBoldAndQuotes()}");

                        buttonsSets = GetButtonsSetIfFailedSaveNewDomainValue(currentUserContext, ButtonsSet.SettingDays);

                        informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

                        return informationSet;
                    }

                    responseTextBuilder = new ResponseTextBuilder("Название дня сохранено!", "Выберите интересующую настройку для указанного дня");
                    buttonsSets = (ButtonsSet.SettingDay, ButtonsSet.DaysList);
                    break;

                case DomainType.Exercise:

                    if (AlreadyExistDomainWithName(currentUserContext, domainName, DomainType.Exercise))
                    {
                        responseTextBuilder = new ResponseTextBuilder("Ошибка при сохранении!", $"В этом дне уже существует упражнение с названием {domainName.AddBoldAndQuotes()}",
                        $"Введите другое(ие) название(я) упражнение(ий) для дня {currentUserContext.DataManager.CurrentDay.ThrowIfNull().Name.AddBoldAndQuotes()}");

                        buttonsSets = GetButtonsSetIfFailedSaveNewDomainValue(currentUserContext, ButtonsSet.SettingExercises);

                        informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

                        return informationSet;
                    }

                    responseTextBuilder = new ResponseTextBuilder("Название упражнения сохранено!", "Выберите интересующую настройку для указанного упражнения");
                    buttonsSets = (ButtonsSet.SettingExercise, ButtonsSet.ExercisesList);
                    break;
                default:
                    throw new InvalidOperationException($"Неожиданный {nameof(domainType)} : {domainType}");
            }

            IDTODomain DTODomain = currentUserContext.DataManager.GetRequiredCurrentDomain(domainType);
            DTODomain.Name = domainName;

            await this.Db.UpdateEntity(DTODomain, cancellationToken);

            informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            currentUserContext.Navigation.ResetMessageNavigationTarget();

            return informationSet;
        }

        private bool AlreadyExistDomainWithName(UserContext currentUserContext, string name, DomainType domainType)
        {
            switch (domainType)
            {
                case DomainType.Cycle:
                    return currentUserContext.UserInformation.Cycles.Any(c => c.Name == name);
                
                case DomainType.Day:
                    return currentUserContext.DataManager.CurrentCycle.ThrowIfNull().Days.Any(d => d.Name == name);

                case DomainType.Exercise:
                    return currentUserContext.DataManager.CurrentDay.ThrowIfNull().Exercises.Any(e => e.Name == name);

                default:
                    throw new NotSupportedException($"Неподдерживаемый тип домена: {domainType.ToString()}");
            }
        }

        private (ButtonsSet, ButtonsSet) GetButtonsSetIfFailedSaveNewDomainValue(UserContext currentUserContext, ButtonsSet backButtonForSetting)
        {
            switch (currentUserContext.Navigation.QueryFrom)
            {
                case QueryFrom.Start:
                    return (ButtonsSet.None, ButtonsSet.None);
        
                case QueryFrom.Settings:
                    return (ButtonsSet.None, backButtonForSetting);

                default:
                    throw new NotImplementedException($"Неожиданный CurrentUserContext.Navigation.QueryFrom: {currentUserContext.Navigation.QueryFrom}");
            }
        }

        private async Task<IInformationSet> FindResultsByDateCommand(TextMessageCHTools textMessageCHTools, bool isNeedFindByCurrentDay, CancellationToken cancellationToken)
        {
            MessageTextBuilder messageTextBuilder = textMessageCHTools.MessageTextBuilder;
            UserContext currentUserContext = textMessageCHTools.HandlerResult.CurrentUserContext;

            IInformationSet informationSet;

            string finderDate = messageTextBuilder.RemoveCompletely(10).Build();

            DateTime currentUserDateTime = TimeHelper.GetCurrentUserLocalDateTime(this.TimeProvider, TimeHelper.GetTimeZoneInfo(currentUserContext.UserInformation.TimeZoneId));

            if (!TimeHelper.TryParseUserDate(finderDate, currentUserDateTime, out DateTime dateTime))
            {
                ResponseTextBuilder responseConverter = new ResponseTextBuilder(
                    $"Не удалось получить дату из сообщения '{finderDate}', для корректного поиска придерживайтесь допустимого формата",
                    CommonConsts.Exercise.FindResultsByDateFormat,
                    "Введите дату искомой тренировки");

                (ButtonsSet, ButtonsSet) buttonsSets = isNeedFindByCurrentDay
                    ? (ButtonsSet.None, ButtonsSet.ExercisesListWithLastWorkoutForDay)
                    : (ButtonsSet.None, ButtonsSet.DaysListWithLastWorkout);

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

        private async Task<IInformationSet> FindLogByIDCommand(TextMessageCHTools textMessageCHTools, bool isEventID, CancellationToken cancellationToken)
        {
            MessageTextBuilder messageTextBuilder = textMessageCHTools.MessageTextBuilder;
            UserContext currentUserContext = textMessageCHTools.HandlerResult.CurrentUserContext;

            currentUserContext.Navigation.ResetMessageNavigationTarget();

            if (AccessDenied(currentUserContext, out IInformationSet ? informationSet))
                return informationSet;

            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets = (ButtonsSet.AdminLogs, ButtonsSet.Admin);

            string identifierType = isEventID
                             ? "eventId"
                             : "Id";

            string IdStr = messageTextBuilder.RemoveCompletely(10).WithoutServiceSymbol().Build();

            if (!int.TryParse(IdStr, out int Id))
            {
                responseTextBuilder = new ResponseTextBuilder($"Передан некорректный {identifierType}: {IdStr.AddBoldAndQuotes()}", "Выберите интересующее действие");

                informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

                return informationSet;
            }

            Log? log;

            if (isEventID)
                log = await this.LogsRepository.GetLogByEventId(Id, cancellationToken);
            else
                log = await this.LogsRepository.GetLogById(Id, cancellationToken);

            if (log == null)
            {
                responseTextBuilder = new ResponseTextBuilder($"Не удалось найти лог с {identifierType}: {Id.ToString().AddBoldAndQuotes()}", "Выберите интересующее действие");

                informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

                return informationSet;
            }

            string logStr = LogFormatter.ConvertLogToStr(log, TimeHelper.GetTimeZoneInfo(currentUserContext.UserInformation.TimeZoneId));

            responseTextBuilder = new ResponseTextBuilder("Найденный лог:", logStr, "Выберите интересующее действие");

            informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets, ParseMode.None);

            return informationSet;
        }

        private async Task<IInformationSet> SendMessageToUserCommand(TextMessageCHTools textMessageCHTools, CancellationToken cancellationToken)
        {
            MessageTextBuilder messageTextBuilder = textMessageCHTools.MessageTextBuilder;
            UserContext currentUserContext = textMessageCHTools.HandlerResult.CurrentUserContext;

            if (AccessDenied(currentUserContext, out IInformationSet ? informationSet))
                return informationSet;

            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets;

            messageTextBuilder.RemoveCompletely(300).WithoutServiceSymbol();

            string[] parameters = messageTextBuilder.Build().Split("-", StringSplitOptions.RemoveEmptyEntries);

            bool isInvalidParameters = parameters.Length != 2 || string.IsNullOrWhiteSpace(parameters[0]) || string.IsNullOrWhiteSpace(parameters[1]);

            if (isInvalidParameters)
            {
                responseTextBuilder = new ResponseTextBuilder("Некорректные параметры для отправки сообщения пользователю", "Пример: @TestUser-Тест",
                    "Введите параметры повторно");
                buttonsSets = (ButtonsSet.None, ButtonsSet.AdminUsers);
                
                informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);
                return informationSet;
            }

            string userIdentity = parameters[0];
            string text = parameters[1];

            UserInformation? user = await TryGetUser(userIdentity, false, cancellationToken);

            if (user == null)
            {
                return GetInformationSetIfUserNotFound(userIdentity);
            }

            await this.BotResponseSender.SendSimpleNotification(user.UserId, text, cancellationToken);

            responseTextBuilder = new ResponseTextBuilder($"Сообщение отправлено пользователю {userIdentity.AddBoldAndQuotes()}",
                    "Выберите интересующее действие");
            buttonsSets = (ButtonsSet.AdminUsers, ButtonsSet.Admin);

            informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private async Task<IInformationSet> MassiveSendMessagesToUsersCommand(TextMessageCHTools textMessageCHTools, bool isNeedFromDB, CancellationToken cancellationToken)
        {
            MessageTextBuilder messageTextBuilder = textMessageCHTools.MessageTextBuilder;
            UserContext currentUserContext = textMessageCHTools.HandlerResult.CurrentUserContext;

            if (AccessDenied(currentUserContext, out IInformationSet ? informationSet))
                return informationSet;

            string text = messageTextBuilder.RemoveCompletely(300).WithoutServiceSymbol().Build();

            int counter = 0;

            IEnumerable<long> userIDs = isNeedFromDB
                ? await this.Db.UsersInformation.AsNoTracking().Select(x => x.UserId).ToListAsync(cancellationToken)
                : await this.ContextKeeper.GetUserIdsFromUserContexts(cancellationToken);

            foreach (long userID in userIDs)
            {
                await this.BotResponseSender.SendSimpleNotification(userID, text, cancellationToken);
                ++counter;
            }

            ResponseTextBuilder responseTextBuilder = new ResponseTextBuilder(@$"Сообщение отправлено {counter} пользователям",
                "Выберите интересующее действие");
            (ButtonsSet, ButtonsSet) buttonsSets = (ButtonsSet.AdminUsers, ButtonsSet.Admin);

            informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private async Task<IInformationSet> ChangeUserStateCommand(TextMessageCHTools textMessageCHTools, CancellationToken cancellationToken)
        {
            MessageTextBuilder messageTextBuilder = textMessageCHTools.MessageTextBuilder;
            UserContext currentUserContext = textMessageCHTools.HandlerResult.CurrentUserContext;

            if (AccessDenied(currentUserContext,out IInformationSet ? informationSet))
                return informationSet;

            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets;

            messageTextBuilder.RemoveCompletely(35).WithoutServiceSymbol();

            string[] parameters = messageTextBuilder.Build().Split("-", StringSplitOptions.RemoveEmptyEntries);

            bool isInvalidParameters = parameters.Length != 2 || string.IsNullOrWhiteSpace(parameters[0]) || string.IsNullOrWhiteSpace(parameters[1]);

            if (isInvalidParameters)
            {
                responseTextBuilder = new ResponseTextBuilder("Некорректные параметры для изменения состояния пользователя", "Пример: @TestUser-bl", 
                    "Введите параметры повторно");
                buttonsSets = (ButtonsSet.None, ButtonsSet.AdminUsers);
                
                informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);
                return informationSet;
            }

            string userIdentity = parameters[0];
            string list = parameters[1];

            UserInformation? user = await TryGetUser(userIdentity, true, cancellationToken);

            if (user == null)
            {
                return GetInformationSetIfUserNotFound(userIdentity);
            }

            bool isForeignContext = user.UserId != currentUserContext.UserInformation.UserId;

            // Свой контекст берём как есть: в Redis GetUserContext вернёт отдельную копию,
            // и её сохранение затёрло бы навигацию текущего апдейта
            UserContext? userContext = isForeignContext
                ? await this.ContextKeeper.GetUserContext(user.UserId, cancellationToken)
                : currentUserContext;

            switch (list)
            {
                case "wl":

                    if (userContext != null)
                        userContext.UserInformation.WhiteList = !userContext.UserInformation.WhiteList;

                    await this.UserInformationRepository.ChangeWhiteListByUser(user, cancellationToken);

                    responseTextBuilder = new ResponseTextBuilder($"WhiteList для {user.Username.AddBoldAndQuotes()} ({user.UserId}) установлен в: {user.WhiteList.ToString().AddBold()}",
                        "Выберите интересующее действие");

                    break;
                case "bl":

                    if (userContext != null)
                        userContext.UserInformation.BlackList = !userContext.UserInformation.BlackList;

                    await this.UserInformationRepository.ChangeBlackListByUser(user, cancellationToken);

                    responseTextBuilder = new ResponseTextBuilder($"BlackList для {user.Username.AddBoldAndQuotes()} ({user.UserId}) установлен в: {user.BlackList.ToString().AddBold()}",
                        "Выберите интересующее действие");
                    break;
                default:
                    throw new InvalidOperationException($"Неизвестный для изменения список: {list}");
            }

            // В распределённом режиме GetUserContext возвращает копию снимка — правку чужого контекста нужно зафиксировать явно
            if (userContext != null && isForeignContext)
                await this.ContextKeeper.SetUserContext(user.UserId, userContext, cancellationToken);

            buttonsSets = (ButtonsSet.AdminUsers, ButtonsSet.Admin);
            informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private async Task<IInformationSet> ChangeUserLimitsModsCommand(TextMessageCHTools textMessageCHTools, CancellationToken cancellationToken)
        {
            MessageTextBuilder messageTextBuilder = textMessageCHTools.MessageTextBuilder;
            UserContext currentUserContext = textMessageCHTools.HandlerResult.CurrentUserContext;

            if (AccessDenied(currentUserContext, out IInformationSet? informationSet))
                return informationSet;

            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets;

            messageTextBuilder.RemoveCompletely(300).WithoutServiceSymbol();

            string[] parameters = messageTextBuilder.Build().Split("-", StringSplitOptions.RemoveEmptyEntries);

            bool isInvalidParameters = parameters.Length != 2 || string.IsNullOrWhiteSpace(parameters[0]) || string.IsNullOrWhiteSpace(parameters[1]);

            if (isInvalidParameters)
            {
                responseTextBuilder = new ResponseTextBuilder("Некорректные параметры для изменения режима лимитов пользователя", "Пример: @TestUser-true",
                    "Введите параметры повторно");
                buttonsSets = (ButtonsSet.None, ButtonsSet.AdminUsers);

                informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);
                return informationSet;
            }

            string userIdentity = parameters[0];
            bool disabled = bool.Parse(parameters[1]);

            UserInformation? user = await TryGetUser(userIdentity, false, cancellationToken);

            if (user == null)
            {
                return GetInformationSetIfUserNotFound(userIdentity);
            }

            await LimitsKeeper.SetUserTimeLimitsDisabled(user.UserId, disabled, cancellationToken);

            responseTextBuilder = new ResponseTextBuilder($"Лимиты для пользователя {user.Username.AddBoldAndQuotes()} ({user.UserId}) отключены: {disabled.ToString().AddBold()}",
                        "Выберите интересующее действие");
            buttonsSets = (ButtonsSet.AdminUsers, ButtonsSet.Admin);

            informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);
            return informationSet;
        }

        private async Task<IInformationSet> DeleteUserCommand(TextMessageCHTools textMessageCHTools, CancellationToken cancellationToken)
        {
            MessageTextBuilder messageTextBuilder = textMessageCHTools.MessageTextBuilder;
            UserContext currentUserContext = textMessageCHTools.HandlerResult.CurrentUserContext;

            if (AccessDenied(currentUserContext,out IInformationSet ? informationSet))
                return informationSet;

            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets;

            string userIdentity = messageTextBuilder.RemoveCompletely(35).WithoutServiceSymbol().Build();

            if (string.IsNullOrWhiteSpace(userIdentity))
            {
                responseTextBuilder = new ResponseTextBuilder("Некорректные параметры для удаления пользователя", "Пример: @TestUser",
                    "Введите параметры повторно");
                buttonsSets = (ButtonsSet.None, ButtonsSet.AdminUsers);

                informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);
                return informationSet;
            }

            UserInformation? user = await TryGetUser(userIdentity, true, cancellationToken);

            if (user == null)
                return GetInformationSetIfUserNotFound(userIdentity);

            await this.ContextKeeper.RemoveUserContext(user.UserId, cancellationToken);
            await this.UserInformationRepository.DeleteAccount(user, cancellationToken);

            // Если админ удаляет самого себя
            if (user.UserId == currentUserContext.UserInformation.UserId)
                textMessageCHTools.HandlerResult.IsContextRemoved = true;

            responseTextBuilder = new ResponseTextBuilder($"Пользователь {user.Username.AddBoldAndQuotes()} ({user.UserId}) был успешно удалён", "Выберите интересующее действие");
            buttonsSets = (ButtonsSet.AdminUsers, ButtonsSet.Admin);

            informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private async Task<IInformationSet> DeleteResultsExerciseCommand(TextMessageCHTools textMessageCHTools, CancellationToken cancellationToken)
        {
            MessageTextBuilder messageTextBuilder = textMessageCHTools.MessageTextBuilder;
            UserContext currentUserContext = textMessageCHTools.HandlerResult.CurrentUserContext;

            string countToDeleteStr = messageTextBuilder.RemoveCompletely(35).WithoutServiceSymbol().Build();

            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets;

            IInformationSet informationSet;

            if (!int.TryParse(countToDeleteStr, out int countToDelete))
            {
                responseTextBuilder = new ResponseTextBuilder($"Не удалось получить кол-во записей для удаления из текста '{countToDeleteStr}'",
                    "Для удаления введите кол-во последних записей, которые требуется удалить");
                buttonsSets = (ButtonsSet.None, ButtonsSet.SettingExercise);

                informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);
                return informationSet;
            }

            if (countToDelete < 1)
            {
                responseTextBuilder = new ResponseTextBuilder($"Нельзя удалить меньше одной записи",
                    "Для удаления введите кол-во последних записей, которые требуется удалить");
                buttonsSets = (ButtonsSet.None, ButtonsSet.SettingExercise);

                informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);
                return informationSet;
            }

            DTOExercise currentExercise = currentUserContext.DataManager.CurrentExercise.ThrowIfNull();

            List<int> idsToDelete = await this.Db.ResultsExercises.Where(x => x.ExerciseId == currentExercise.Id)
                                                                  .OrderByDescending(x => x.DateTime)
                                                                  .ThenByDescending(x => x.Id)
                                                                  .Take(countToDelete)
                                                                  .Select(x => x.Id)
                                                                  .ToListAsync(cancellationToken);

            int numberOfRowsAffected = 0;

            if (idsToDelete.Count > 0)
            {
                numberOfRowsAffected = await this.Db.ResultsExercises.Where(x => idsToDelete.Contains(x.Id))
                                                                     .ExecuteDeleteAsync(cancellationToken);

                var tracked = this.Db.ChangeTracker.Entries<ResultExercise>()
                                                   .Where(e => idsToDelete.Contains(e.Entity.Id))
                                                   .ToList();

                foreach (var entry in tracked)
                    entry.State = EntityState.Detached;

                currentUserContext.DataManager.CurrentExercise.ResultsExercise.RemoveAll(x => idsToDelete.Contains(x.Id));
            }

            responseTextBuilder = new ResponseTextBuilder($"Записей удалено: {numberOfRowsAffected}",
                $"Выберите интересуюущую настройку для упражения {currentExercise.Name.AddBoldAndQuotes()}");

            buttonsSets = (ButtonsSet.SettingExercise, ButtonsSet.ExercisesList);

            currentUserContext.Navigation.ResetMessageNavigationTarget();

            informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private async Task<UserInformation?> TryGetUser(string userIdentity, bool withTracking, CancellationToken cancellationToken)
        {
            if (long.TryParse(userIdentity, out long userID))
            {
                if (withTracking)
                    return await this.UserInformationRepository.GetUserInformation(userID, cancellationToken);
                else
                    return await this.UserInformationRepository.GetUserInformationWithoutTracking(userID, cancellationToken);
            }
            else
            {
                if (withTracking)
                    return await this.UserInformationRepository.GetUserInformation(userIdentity, cancellationToken);
                else
                    return await this.UserInformationRepository.GetUserInformationWithoutTracking(userIdentity, cancellationToken);
            }
        }

        private IInformationSet GetInformationSetIfUserNotFound(string userIdentity)
        {
            ResponseTextBuilder responseTextBuilder = new ResponseTextBuilder($"Пользователь {userIdentity.AddBoldAndQuotes()} не найден!", "Введите параметры для поиска другого пользователя");
            (ButtonsSet, ButtonsSet)  buttonsSets = (ButtonsSet.None, ButtonsSet.AdminUsers);

            return new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);
        }

        private bool AccessDenied(UserContext currentUserContext, [NotNullWhen(true)] out IInformationSet? informationSet)
        {
            informationSet = null;

            if (!currentUserContext.IsAdmin())
            {
                informationSet = SharedCommonLogicHelper.GetAccessDeniedMessageInformationSet();

                currentUserContext.Navigation.ResetMessageNavigationTarget();

                return true;
            }

            return false;
        }
    }
}