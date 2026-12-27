using Microsoft.EntityFrameworkCore;
using Microsoft.IO;
using WorkoutStorageBot.Application.Configuration;
using WorkoutStorageBot.BusinessLogic.Context.Global.ContextKeeper;
using WorkoutStorageBot.BusinessLogic.Context.Global.LimitsKeeper;
using WorkoutStorageBot.BusinessLogic.Context.Session;
using WorkoutStorageBot.BusinessLogic.Enums;
using WorkoutStorageBot.BusinessLogic.Extensions;
using WorkoutStorageBot.BusinessLogic.Helpers.CallbackQueryParser;
using WorkoutStorageBot.BusinessLogic.Helpers.Converters;
using WorkoutStorageBot.BusinessLogic.Helpers.Export;
using WorkoutStorageBot.BusinessLogic.Helpers.SharedBusinessLogic;
using WorkoutStorageBot.BusinessLogic.Repositories;
using WorkoutStorageBot.Consts;
using WorkoutStorageBot.Core.Extensions;
using WorkoutStorageBot.Core.Helpers;
using WorkoutStorageBot.Model.DTO.BusinessLogic;
using WorkoutStorageBot.Model.DTO.HandlerData.Command;
using WorkoutStorageBot.Model.DTO.InformationSetForSend;
using WorkoutStorageBot.Model.Interfaces;
using WorkoutStorageModels.AppContext;
using WorkoutStorageModels.Entities.BusinessLogic;

namespace WorkoutStorageBot.BusinessLogic.Handlers.CommandHandlers.CallBackCommandHandler.Context
{
    internal class SettingsCH : CallBackCH
    {
        private static IReadOnlyDictionary<string, Func<SettingsCH, CallBackCHTools, CancellationToken, Task<IInformationSet>>> commandMap
           = new Dictionary<string, Func<SettingsCH, CallBackCHTools, CancellationToken, Task<IInformationSet>>>
           {
               { "Settings", (x, y, z) => Task.FromResult(x.SettingsCommand(y)) },
               { "ArchiveStore", (x, y, z) => Task.FromResult(x.ArchiveStoreCommand()) },
               { "Archive", (x, y, z) => Task.FromResult(x.ArchiveCommand(y)) },
               { "UnArchive", (x, y, z) => x.UnArchiveCommand(y, z) },
               { "Export", (x, y, z) => Task.FromResult(x.ExportCommand()) },
               { "ExportTo", (x, y, z) => Task.FromResult(x.ExportToCommand(y)) },
               { "AboutBot", (x, y, z) => Task.FromResult(x.AboutBotCommand()) },
               { "Setting", (x, y, z) => Task.FromResult(x.SettingCommand(y)) },
               { "Add", (x, y, z) => Task.FromResult(x.AddCommand(y)) },
               { "ResetTempDomains", (x, y, z) => Task.FromResult(x.ResetTempDomainsCommand(y)) },
               { "SaveExercises", (x, y, z) => x.SaveExercisesCommand(y, z) },
               { "SettingExisting", (x, y, z) => Task.FromResult(x.SettingExistingCommand(y)) },
               { "Selected", (x, y, z) => Task.FromResult(x.SelectedCommand(y)) },
               { "ChangeActive", (x, y, z) => x.ChangeActiveCommand(y, z) },
               { "Archiving", (x, y, z) => x.ArchivingCommand(y, z) },
               { "Replace", (x, y, z) => Task.FromResult(x.ReplaceCommand(y)) },
               { "ReplaceTo", (x, y, z) => x.ReplaceToCommand(y, z) },
               { "ChangeName", (x, y, z) => Task.FromResult(x.ChangeNameCommand(y)) },
               { "ChangeMode", (x, y, z) => Task.FromResult(x.ChangeModeCommand(y)) },
               { "ChangedMode", (x, y, z) => x.ChangedModeCommand(y, z) },
               { "Period", (x, y, z) => x.PeriodCommand(y, z) },
               { "Delete", (x, y, z) => Task.FromResult(x.DeleteCommand(y)) },
               { "ConfirmDelete", (x, y, z) => x.ConfirmDeleteCommand(y, z) },
           };

        private EntityContext Db { get; }
        private ConfigurationManager ConfigurationManager { get; }
        private IContextKeeper ContextKeeper { get; }
        private ILimitsKeeper LimitsKeeper { get; }
        private UserInformationRepository UserInformationRepository { get; }

        public SettingsCH(EntityContext entityContext,
                          ConfigurationManager configurationManager,
                          IContextKeeper contextKeeper,
                          ILimitsKeeper limitsKeeper,
                          UserInformationRepository userInformationRepository
                          ) 
            : base()
        {
            this.Db = entityContext;
            this.ConfigurationManager = configurationManager;
            this.ContextKeeper = contextKeeper;
            this.LimitsKeeper = limitsKeeper;
            this.UserInformationRepository = userInformationRepository;
        }

        protected override async Task<IInformationSet> GetInformationSet(CommandHandlerTools commandHandlerTools, CancellationToken cancellationToken)
        {
            CallBackCHTools callBackCHTools = (CallBackCHTools)commandHandlerTools;
            CallbackQueryParser callbackQueryParser = callBackCHTools.CallbackQueryParser;

            Func<SettingsCH, CallBackCHTools, CancellationToken, Task<IInformationSet>> selectedCommand = GetSelectedCommand(callbackQueryParser.SubDirection);

            IInformationSet informationSet = await selectedCommand(this, callBackCHTools, cancellationToken);

            CheckInformationSet(informationSet, callbackQueryParser.Direction, callbackQueryParser.SubDirection);

            return informationSet;
        }

        protected Func<SettingsCH, CallBackCHTools, CancellationToken, Task<IInformationSet>> GetSelectedCommand(string subDirection)
            => commandMap.GetValueOrDefault(subDirection)
                ?? throw new NotImplementedException($"Неожиданный callbackQueryParser.SubDirection: {subDirection}");

        private IInformationSet SettingsCommand(CallBackCHTools callBackCHTools)
        {
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            currentUserContext.Navigation.SetQueryFrom(QueryFrom.Settings);

            ResponseTextBuilder responseTextBuilder = new ResponseTextBuilder("Выберите интересующие настройки");
            (ButtonsSet, ButtonsSet) buttonsSets = (ButtonsSet.Settings, ButtonsSet.Main);

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private IInformationSet ArchiveStoreCommand()
        {
            ResponseTextBuilder responseTextBuilder = new ResponseTextBuilder("Выберите интересующий архив для разархивирования");
            (ButtonsSet, ButtonsSet) buttonsSets = (ButtonsSet.ArchiveList, ButtonsSet.Settings);

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private IInformationSet ArchiveCommand(CallBackCHTools callBackCHTools)
        {
            CallbackQueryParser callbackQueryParser = callBackCHTools.CallbackQueryParser;
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets;

            switch (callbackQueryParser.DomainType)
            {
                case CommonConsts.DomainsAndEntities.Cycles:
                    responseTextBuilder = new ResponseTextBuilder("Выберите архивный цикл для разархивирования");
                    buttonsSets = (ButtonsSet.ArchiveCyclesList, ButtonsSet.ArchiveList);
                    break;
                case CommonConsts.DomainsAndEntities.Days:
                    responseTextBuilder = new ResponseTextBuilder("Выберите архивный день для разархивирования");
                    buttonsSets = (ButtonsSet.ArchiveDaysList, ButtonsSet.ArchiveList);
                    break;
                case CommonConsts.DomainsAndEntities.Exercises:
                    responseTextBuilder = new ResponseTextBuilder("Выберите архивное упражнение для разархивирования");
                    buttonsSets = (ButtonsSet.ArchiveExercisesList, ButtonsSet.ArchiveList);
                    break;
                default:
                    throw new NotImplementedException($"Неожиданный callbackQueryParser.DomainType: {callbackQueryParser.DomainType}");
            }

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private async Task <IInformationSet> UnArchiveCommand(CallBackCHTools callBackCHTools, CancellationToken cancellationToken)
        {
            CallbackQueryParser callbackQueryParser = callBackCHTools.CallbackQueryParser;
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            string domainIDStr = callbackQueryParser.GetRequiredAdditionalParameter(0);
            int domainID = int.Parse(domainIDStr);

            IDTODomain? DTODomain = null;

            if (callbackQueryParser.DomainType == CommonConsts.DomainsAndEntities.Cycle)
            {
                DTODomain = currentUserContext.UserInformation.Cycles.FirstOrDefault(x => x.Id == domainID && x.IsArchive)
                    ?? throw new InvalidOperationException($"Not found archive cycle for unarchiving with ID = {domainID}");
            }
            else if (callbackQueryParser.DomainType == CommonConsts.DomainsAndEntities.Day)
            {
                IEnumerable<DTODay> allDays = currentUserContext.UserInformation.Cycles.SelectMany(x => x.Days);

                DTODomain = allDays.FirstOrDefault(x => x.Id == domainID && x.IsArchive) ?? throw new InvalidOperationException($"Not found archive day for unarchiving with ID = {domainID}");
            }
            else if (callbackQueryParser.DomainType == CommonConsts.DomainsAndEntities.Exercise)
            {
                IEnumerable<DTOExercise> allExercise = currentUserContext.UserInformation.Cycles.SelectMany(x => x.Days)
                                                                                                     .SelectMany(x => x.Exercises);

                DTODomain = allExercise.FirstOrDefault(x => x.Id == domainID && x.IsArchive) ?? throw new InvalidOperationException($"Not found archive exercise for unarchiving with ID = {domainID}");
            }
            else
                throw new NotImplementedException($"Неожиданный callbackQueryParser.DomainType: {callbackQueryParser.DomainType}");

            DTODomain.IsArchive = false;
            await this.Db.UpdateEntity(DTODomain, cancellationToken);

            ResponseTextBuilder responseTextBuilder = new ResponseTextBuilder($"{DTODomain.Name.AddBoldAndQuotes()} разархивирован!");
            (ButtonsSet, ButtonsSet) buttonsSets = (ButtonsSet.ArchiveList, ButtonsSet.Settings);

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private IInformationSet AboutBotCommand()
        {
            string? aboutBotText = this.ConfigurationManager.AboutBotText;

            if (string.IsNullOrWhiteSpace(aboutBotText))
                aboutBotText = "Информации о боте не указано";

            ResponseTextBuilder responseTextBuilder = new ResponseTextBuilder(aboutBotText);
            (ButtonsSet, ButtonsSet) buttonsSets = (ButtonsSet.None, ButtonsSet.Settings);

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private IInformationSet ExportCommand()
        {
            ResponseTextBuilder responseTextBuilder = new ResponseTextBuilder("Выберите формат в котором экспортировать данные о ваших тренировках");
            (ButtonsSet, ButtonsSet) buttonsSets = (ButtonsSet.Export, ButtonsSet.Settings);

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private IInformationSet ExportToCommand(CallBackCHTools callBackCHTools)
        {
            CallbackQueryParser callbackQueryParser = callBackCHTools.CallbackQueryParser;

            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets;
            Dictionary<string, string> additionalParameters;

            string exportFormat = callbackQueryParser.GetRequiredAdditionalParameter(0);

            switch (exportFormat)
            {
                case "Excel":
                    responseTextBuilder = new ResponseTextBuilder($"Выберите временной промежуток формирования данных от последней тренировки для экспорта в {"Excel".AddBold()}");
                    additionalParameters = new() { { "Act", "Export/Excel" } };
                    break;
                case "JSON":
                    responseTextBuilder = new ResponseTextBuilder($"Выберите временной промежуток формирования данных от последней тренировки для экспорта в {"JSON".AddBold()}");
                    additionalParameters = new() { { "Act", "Export/JSON" } };
                    break;
                default:
                    throw new NotImplementedException($"Неожиданный {nameof(exportFormat)}: {exportFormat}");
            }

            buttonsSets = (ButtonsSet.Period, ButtonsSet.Export);

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets, additionalParameters);

            return informationSet;
        }

        private IInformationSet SettingCommand(CallBackCHTools callBackCHTools)
        {
            CallbackQueryParser callbackQueryParser = callBackCHTools.CallbackQueryParser;
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets;

            switch (callbackQueryParser.DomainType)
            {
                case CommonConsts.DomainsAndEntities.Cycles:
                    responseTextBuilder = new ResponseTextBuilder("Выберите интересующие настройки для циклов");
                    buttonsSets = (ButtonsSet.SettingCycles, ButtonsSet.Settings);
                    break;
                case CommonConsts.DomainsAndEntities.Days:
                    responseTextBuilder = new ResponseTextBuilder($"Выберите интересующие настройки для дней из цикла {currentUserContext.DataManager.CurrentCycle.ThrowIfNull().Name.AddBoldAndQuotes()}");
                    buttonsSets = (ButtonsSet.SettingDays, ButtonsSet.SettingCycle);
                    break;
                case CommonConsts.DomainsAndEntities.Exercises:
                    responseTextBuilder = new ResponseTextBuilder($"Выберите интересующие настройки для упражнений из дня {currentUserContext.DataManager.CurrentDay.ThrowIfNull().Name.AddBoldAndQuotes()} ({currentUserContext.DataManager.CurrentCycle.ThrowIfNull().Name.AddBold()})");
                    buttonsSets = (ButtonsSet.SettingExercises, ButtonsSet.SettingDay);
                    break;
                default:
                    throw new NotImplementedException($"Неожиданный callbackQueryParser.ObjectType: {callbackQueryParser.DomainType}");
            }

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private IInformationSet AddCommand(CallBackCHTools callBackCHTools)
        {
            CallbackQueryParser callbackQueryParser = callBackCHTools.CallbackQueryParser;
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets;

            switch (callbackQueryParser.DomainType)
            {
                case CommonConsts.DomainsAndEntities.Cycle:
                    currentUserContext.Navigation.SetMessageNavigationTarget(MessageNavigationTarget.AddCycle);

                    responseTextBuilder = new ResponseTextBuilder("Введите название тренировочного цикла");

                    switch (currentUserContext.Navigation.QueryFrom)
                    {
                        case QueryFrom.Start:
                            buttonsSets = (ButtonsSet.None, ButtonsSet.None);
                            break;

                        case QueryFrom.Settings:
                            buttonsSets = (ButtonsSet.None, ButtonsSet.SettingCycles);
                            break;
                        default:
                            throw new NotImplementedException($"Неожиданный CurrentUserContext.Navigation.QueryFrom: {currentUserContext.Navigation.QueryFrom}");
                    }
                    break;

                case CommonConsts.DomainsAndEntities.Day:
                    currentUserContext.Navigation.SetMessageNavigationTarget(MessageNavigationTarget.AddDays);

                    responseTextBuilder = new ResponseTextBuilder($"Введите название тренирочного дня для цикла {currentUserContext.DataManager.CurrentCycle.ThrowIfNull().Name.AddBoldAndQuotes()}");

                    switch (currentUserContext.Navigation.QueryFrom)
                    {
                        case QueryFrom.Start:
                            buttonsSets = (ButtonsSet.None, ButtonsSet.None);
                            break;

                        case QueryFrom.Settings:
                            buttonsSets = (ButtonsSet.None, ButtonsSet.SettingDays);
                            break;
                        default:
                            throw new NotImplementedException($"Неожиданный CurrentUserContext.Navigation.QueryFrom: {currentUserContext.Navigation.QueryFrom}");
                    }
                    break;

                case CommonConsts.DomainsAndEntities.Exercise:
                    currentUserContext.Navigation.SetMessageNavigationTarget(MessageNavigationTarget.AddExercises);

                    responseTextBuilder = new ResponseTextBuilder($"Введите название(я) и тип(ы) упражнения(й) для дня {currentUserContext.DataManager.CurrentDay.ThrowIfNull().Name.AddBoldAndQuotes()}",
                        CommonConsts.Exercise.ExamplesTypesExercise,
                        CommonConsts.Exercise.InputFormatExercise);

                    switch (currentUserContext.Navigation.QueryFrom)
                    {
                        case QueryFrom.Start:
                            buttonsSets = (ButtonsSet.None, ButtonsSet.None);
                            break;

                        case QueryFrom.Settings:
                            buttonsSets = (ButtonsSet.None, ButtonsSet.SettingExercises);
                            break;
                        default:
                            throw new NotImplementedException($"Неожиданный CurrentUserContext.Navigation.QueryFrom: {currentUserContext.Navigation.QueryFrom}");
                    }
                    break;
                default:
                    throw new NotImplementedException($"Неожиданный callbackQueryParser.DomainType: {callbackQueryParser.DomainType}");
            }

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private IInformationSet ResetTempDomainsCommand(CallBackCHTools callBackCHTools)
        {
            CallbackQueryParser callbackQueryParser = callBackCHTools.CallbackQueryParser;
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets;

            switch (callbackQueryParser.DomainType)
            {
                case CommonConsts.DomainsAndEntities.Exercise:
                    currentUserContext.DataManager.ResetTempExercises();

                    responseTextBuilder = new ResponseTextBuilder("Упражнения для сохранения сброшены!", "Выберите интересующую настройку");
                    buttonsSets = (ButtonsSet.SettingExercises, ButtonsSet.None);

                    break;

                default:
                    throw new NotImplementedException($"Неожиданный callbackQueryParser.DomainType: {callbackQueryParser.DomainType}");
            }

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private async Task<IInformationSet> SaveExercisesCommand(CallBackCHTools callBackCHTools, CancellationToken cancellationToken)
        {
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            foreach (DTOExercise tempExercise in currentUserContext.DataManager.TempExercises.ThrowIfNull())
            {
                tempExercise.Day = currentUserContext.DataManager.CurrentDay;
                currentUserContext.DataManager.CurrentDay.ThrowIfNull().Exercises.Add(tempExercise);
            }
            await this.Db.AddEntities(currentUserContext.DataManager.TempExercises, cancellationToken);

            currentUserContext.DataManager.ResetTempExercises();

            currentUserContext.Navigation.ResetMessageNavigationTarget();

            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets;

            switch (currentUserContext.Navigation.QueryFrom)
            {
                case QueryFrom.Start:
                    responseTextBuilder = new ResponseTextBuilder("Упражнения сохранены", "Выберите дальнейшее действие");
                    buttonsSets = (ButtonsSet.RedirectAfterSaveExercise, ButtonsSet.None);
                    break;

                case QueryFrom.Settings:
                    responseTextBuilder = new ResponseTextBuilder("Упражнения сохранены", $"Выберите интересующие настройки для упражнений из дня {currentUserContext.DataManager.CurrentDay.ThrowIfNull().Name.AddBoldAndQuotes()} ({currentUserContext.DataManager.CurrentCycle.ThrowIfNull().Name.AddBold()})");
                    buttonsSets = (ButtonsSet.SettingExercises, ButtonsSet.SettingDays);
                    break;
                default:
                    throw new NotImplementedException($"Неожиданный CurrentUserContext.Navigation.QueryFrom: {currentUserContext.Navigation.QueryFrom}");
            }

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private IInformationSet SettingExistingCommand(CallBackCHTools callBackCHTools)
        {
            CallbackQueryParser callbackQueryParser = callBackCHTools.CallbackQueryParser;
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets;

            switch (callbackQueryParser.DomainType)
            {
                case CommonConsts.DomainsAndEntities.Cycles:
                    responseTextBuilder = new ResponseTextBuilder("Выберите интересующий цикл");
                    buttonsSets = (ButtonsSet.CyclesList, ButtonsSet.SettingCycles);
                    break;
                case CommonConsts.DomainsAndEntities.Days:
                    responseTextBuilder = new ResponseTextBuilder($"Выберите интересующий день из цикла {currentUserContext.DataManager.CurrentCycle.ThrowIfNull().Name.AddBoldAndQuotes()}");
                    buttonsSets = (ButtonsSet.DaysList, ButtonsSet.SettingDays);
                    break;
                case CommonConsts.DomainsAndEntities.Exercises:
                    responseTextBuilder = new ResponseTextBuilder($"Выберите интересующее упражнение из дня {currentUserContext.DataManager.CurrentDay.ThrowIfNull().Name.AddBoldAndQuotes()} ({currentUserContext.DataManager.CurrentCycle.ThrowIfNull().Name.AddBold()})");
                    buttonsSets = (ButtonsSet.ExercisesList, ButtonsSet.SettingExercises);
                    break;
                default:
                    throw new NotImplementedException($"Неожиданный callbackQueryParser.DomainType: {callbackQueryParser.DomainType}");
            }

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private IInformationSet SelectedCommand(CallBackCHTools callBackCHTools)
        {
            CallbackQueryParser callbackQueryParser = callBackCHTools.CallbackQueryParser;
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets;

            string domainIDStr = callbackQueryParser.GetRequiredAdditionalParameter(0);
            int domainID = int.Parse(domainIDStr);

            switch (callbackQueryParser.DomainType)
            {
                case CommonConsts.DomainsAndEntities.Cycle:
                    currentUserContext.DataManager.SetCurrentDomain(currentUserContext.UserInformation.Cycles.First(c => c.Id == domainID));

                    responseTextBuilder = new ResponseTextBuilder($"Выберите интересующую настройку для цикла {currentUserContext.DataManager.CurrentCycle.ThrowIfNull().Name.AddBoldAndQuotes()}");
                    buttonsSets = (ButtonsSet.SettingCycle, ButtonsSet.CyclesList);
                    break;

                case CommonConsts.DomainsAndEntities.Day:
                    switch (currentUserContext.Navigation.QueryFrom)
                    {
                        case QueryFrom.NoMatter:
                            currentUserContext.DataManager.SetCurrentDomain(currentUserContext.ActiveCycle.ThrowIfNull().Days.First(d => d.Id == domainID));

                            responseTextBuilder = new ResponseTextBuilder($"Выберите упражнение или посмотрите предыдущие результаты дня {currentUserContext.DataManager.CurrentDay.ThrowIfNull().Name.AddBoldAndQuotes()} ({currentUserContext.DataManager.CurrentCycle.ThrowIfNull().Name.AddBold()})");
                            buttonsSets = (ButtonsSet.ExercisesListWithLastWorkoutForDay, ButtonsSet.DaysListWithLastWorkout);
                            break;

                        case QueryFrom.Settings:
                            currentUserContext.DataManager.SetCurrentDomain(currentUserContext.DataManager.CurrentCycle.ThrowIfNull().Days.First(d => d.Id == domainID));

                            responseTextBuilder = new ResponseTextBuilder($"Выберите интересующую настройку для дня {currentUserContext.DataManager.CurrentDay.ThrowIfNull().Name.AddBoldAndQuotes()} ({currentUserContext.DataManager.CurrentCycle.Name.AddBold()})");
                            buttonsSets = (ButtonsSet.SettingDay, ButtonsSet.DaysList);
                            break;
                        default:
                            throw new NotImplementedException($"Неожиданный CurrentUserContext.Navigation.QueryFrom: {currentUserContext.Navigation.QueryFrom}");
                    }
                    break;

                case CommonConsts.DomainsAndEntities.Exercise:
                    DTOExercise currentExercise = currentUserContext.DataManager.CurrentDay.ThrowIfNull().Exercises.First(e => e.Id == domainID);

                    currentUserContext.DataManager.SetCurrentDomain(currentExercise);

                    string currentExerciseNameBoldAndQuotes = currentExercise.Name.AddBoldAndQuotes();

                    string inputFormatExerciseResult = currentExercise.Mode switch
                    {
                        ExercisesMods.Count => CommonConsts.ResultExercise.InputFormatExerciseResultCount,
                        ExercisesMods.WeightCount => CommonConsts.ResultExercise.InputFormatExerciseResultWeightCount,
                        ExercisesMods.Timer => CommonConsts.ResultExercise.InputFormatExerciseResultTimer,
                        ExercisesMods.FreeResult => CommonConsts.ResultExercise.InputFormatExerciseResultFreeResult,
                        _ => throw new NotImplementedException($"Неожиданный тип упражнения: {currentExercise.Mode.ToString()}")
                    };

                    switch (currentUserContext.Navigation.QueryFrom)
                    {
                        case QueryFrom.NoMatter:
                            if (currentExercise.Mode == ExercisesMods.Timer)
                            {
                                responseTextBuilder = new ResponseTextBuilder($"Включение таймера для упражнения {currentExerciseNameBoldAndQuotes}");
                                buttonsSets = (ButtonsSet.EnableExerciseTimer, ButtonsSet.ExercisesListWithLastWorkoutForDay);
                            }
                            else
                            {
                                currentUserContext.Navigation.SetMessageNavigationTarget(MessageNavigationTarget.AddResultForExercise);

                                responseTextBuilder = new ResponseTextBuilder($"Фиксирование результатов упражнения {currentExerciseNameBoldAndQuotes}",
                                    inputFormatExerciseResult,
                                    $"Введите результат(ы) подхода(ов)");
                                buttonsSets = (ButtonsSet.None, ButtonsSet.ExercisesListWithLastWorkoutForDay);
                            }
                                
                            break;

                        case QueryFrom.Settings:
                            responseTextBuilder = new ResponseTextBuilder($"Выберите интересующую настройку для упражнения {currentExerciseNameBoldAndQuotes} ({currentUserContext.DataManager.CurrentDay.Name.AddBold()}-{currentUserContext.DataManager.CurrentCycle.ThrowIfNull().Name.AddBold()})");
                            buttonsSets = (ButtonsSet.SettingExercise, ButtonsSet.ExercisesList);
                            break;
                        default:
                            throw new NotImplementedException($"Неожиданный CurrentUserContext.Navigation.QueryFrom: {currentUserContext.Navigation.QueryFrom}");
                    }
                    break;
                default:
                    throw new NotImplementedException($"Неожиданный callbackQueryParser.DomainType: {callbackQueryParser.DomainType}");
            }

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private async Task<IInformationSet> ChangeActiveCommand(CallBackCHTools callBackCHTools, CancellationToken cancellationToken)
        {
            CallbackQueryParser callbackQueryParser = callBackCHTools.CallbackQueryParser;
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets;
            IInformationSet informationSet;

            switch (callbackQueryParser.DomainType)
            {
                case CommonConsts.DomainsAndEntities.Cycle:

                    currentUserContext.ActiveCycle.ThrowIfNull();

                    if (currentUserContext.DataManager.CurrentCycle.ThrowIfNull().IsActive)
                    {
                        responseTextBuilder = new ResponseTextBuilder($"Выбранный цикл {currentUserContext.ActiveCycle.Name.AddBoldAndQuotes()} уже является активным!",
                            $"Выберите интересующую настройку для цикла {currentUserContext.DataManager.CurrentCycle.Name.AddBoldAndQuotes()}");
                        buttonsSets = (ButtonsSet.SettingCycle, ButtonsSet.SettingCycles);

                        informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

                        return informationSet;
                    }

                    // Начинаем транзакцию
                    using (var transaction = await this.Db.Database.BeginTransactionAsync(cancellationToken))
                    {
                        try
                        {
                            currentUserContext.ActiveCycle.IsActive = false;
                            await this.Db.UpdateEntity(currentUserContext.ActiveCycle, cancellationToken, false);
                            currentUserContext.SetNewActiveCycleForce(currentUserContext.DataManager.CurrentCycle);
                            await this.Db.UpdateEntity(currentUserContext.ActiveCycle, cancellationToken);

                            await transaction.CommitAsync();
                        }
                        catch
                        {
                            await transaction.RollbackAsync();
                            throw;
                        }
                    }  

                    responseTextBuilder = new ResponseTextBuilder($"Активный цикл изменён на {currentUserContext.ActiveCycle.Name.AddBoldAndQuotes()}",
                    $"Выберите интересующую настройку для цикла {currentUserContext.DataManager.CurrentCycle.Name.AddBoldAndQuotes()}");
                    buttonsSets = (ButtonsSet.SettingCycle, ButtonsSet.SettingCycles);
                    break;
                default:
                    throw new NotImplementedException($"Неожиданный callbackQueryParser.DomainType: {callbackQueryParser.DomainType}");
            }

            informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private async Task<IInformationSet> ArchivingCommand(CallBackCHTools callBackCHTools, CancellationToken cancellationToken)
        {
            CallbackQueryParser callbackQueryParser = callBackCHTools.CallbackQueryParser;
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            IDTODomain DTODomain = currentUserContext.DataManager.GetRequiredCurrentDomain(callbackQueryParser.DomainType);

            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets;
            IInformationSet informationSet;

            switch (callbackQueryParser.DomainType)
            {
                case CommonConsts.DomainsAndEntities.Cycle:
                    if (currentUserContext.DataManager.CurrentCycle.ThrowIfNull().IsActive)
                    {
                        responseTextBuilder = new ResponseTextBuilder("Ошибка при архивации!", $"Нельзя архивировать цикл {DTODomain.Name.AddBoldAndQuotes()}, т.к. он является активным!",
                            $"Выберите интересующую настройку для цикла {currentUserContext.DataManager.CurrentCycle.Name.AddBoldAndQuotes()}");
                        buttonsSets = (ButtonsSet.SettingCycle, ButtonsSet.CyclesList);

                        informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

                        return informationSet;
                    }

                    responseTextBuilder = new ResponseTextBuilder($"Цикл {DTODomain.Name.AddBoldAndQuotes()} был добавлен в архив", $"Выберите интересующий цикл");
                    buttonsSets = (ButtonsSet.CyclesList, ButtonsSet.SettingCycles);
                    break;

                case CommonConsts.DomainsAndEntities.Day:
                    responseTextBuilder = new ResponseTextBuilder($"День {DTODomain.Name.AddBoldAndQuotes()} был добавлен в архив", $"Выберите интересующий день из цикла {currentUserContext.DataManager.CurrentCycle.ThrowIfNull().Name.AddBoldAndQuotes()}");
                    buttonsSets = (ButtonsSet.DaysList, ButtonsSet.SettingDays);
                    break;

                case CommonConsts.DomainsAndEntities.Exercise:
                    responseTextBuilder = new ResponseTextBuilder($"Упражнение {DTODomain.Name.AddBoldAndQuotes()} было добавлено в архив", $"Выберите интересующее упражнение из дня {currentUserContext.DataManager.CurrentDay.ThrowIfNull().Name.AddBoldAndQuotes()} ({currentUserContext.DataManager.CurrentCycle.ThrowIfNull().Name.AddBold()})");
                    buttonsSets = (ButtonsSet.ExercisesList, ButtonsSet.SettingExercises);
                    break;
                default:
                    throw new NotImplementedException($"Неожиданный callbackQueryParser.DomainType: {callbackQueryParser.DomainType}");
            }

            DTODomain.IsArchive = true;
            await this.Db.UpdateEntity(DTODomain, cancellationToken);

            currentUserContext.DataManager.ResetCurrentDomain(DTODomain);

            informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private IInformationSet ReplaceCommand(CallBackCHTools callBackCHTools)
        {
            CallbackQueryParser callbackQueryParser = callBackCHTools.CallbackQueryParser;
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets;

            switch (callbackQueryParser.DomainType)
            {
                case CommonConsts.DomainsAndEntities.Day:
                    responseTextBuilder = new ResponseTextBuilder($"Выберите цикл, в который хотите перенести день {currentUserContext.DataManager.CurrentDay.ThrowIfNull().Name.AddBoldAndQuotes()}");
                    buttonsSets = (ButtonsSet.ReplaceToCycle, ButtonsSet.SettingDay);
                    break;
                case CommonConsts.DomainsAndEntities.Exercise:
                    responseTextBuilder = new ResponseTextBuilder($"Выберите день, в который хотите перенести упражнение {currentUserContext.DataManager.CurrentExercise.ThrowIfNull().Name.AddBoldAndQuotes()}");
                    buttonsSets = (ButtonsSet.ReplaceToDay, ButtonsSet.SettingExercise);
                    break;
                default:
                    throw new NotImplementedException($"Неожиданный callbackQueryParser.DomainType: {callbackQueryParser.DomainType}");
            }

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private async Task<IInformationSet> ReplaceToCommand(CallBackCHTools callBackCHTools, CancellationToken cancellationToken)
        {
            CallbackQueryParser callbackQueryParser = callBackCHTools.CallbackQueryParser;
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets;
            IInformationSet informationSet;

            string targetDomainIDStr = callbackQueryParser.GetRequiredAdditionalParameter(0);
            int targetDomainID = int.Parse(targetDomainIDStr);

            switch (callbackQueryParser.DomainType)
            {
                case CommonConsts.DomainsAndEntities.Cycle:
                    if (currentUserContext.DataManager.CurrentDay.ThrowIfNull().CycleId == targetDomainID)
                    {
                        responseTextBuilder = new ResponseTextBuilder($"Ошибка при переносе дня!", "Нельзя перенести день в тот же самый цикл",
                            $"Выберите цикл, в который хотите перенести день {currentUserContext.DataManager.CurrentDay.Name.AddBoldAndQuotes()}");
                        buttonsSets = (ButtonsSet.ReplaceToCycle, ButtonsSet.SettingDay);

                        informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

                        return informationSet;
                    }

                    DTOCycle targetCycle = currentUserContext.UserInformation.Cycles.FirstOrDefault(x => x.Id == targetDomainID)
                        ?? throw new InvalidOperationException($"Не удалось найти targetDomain c ID = '{targetDomainID}' среди циклов у пользователя '{currentUserContext.UserInformation.UserId}'");

                    DTODay currentDay = currentUserContext.DataManager.CurrentDay;

                    targetCycle.Days.Add(currentDay);

                    DTOCycle oldCycleByDay = currentDay.Cycle.ThrowIfNull();

                    int indexToDeleteDay = oldCycleByDay.Days.FindIndex(x => x.Id == currentDay.Id);
                    if (indexToDeleteDay == -1)
                         throw new InvalidOperationException($"Не удалось определить индекс дня (ID = {currentDay.Id}) для удаления из старого цикла (ID = '{oldCycleByDay.Id})' среди дней ({string.Join(",", oldCycleByDay.Days.Select(x => x.Id))}) у пользователя '{currentUserContext.UserInformation.UserId}'");

                    oldCycleByDay.Days.RemoveAt(indexToDeleteDay);

                    currentDay.Cycle = targetCycle;
                    currentDay.CycleId = targetCycle.Id;

                    await this.Db.UpdateEntity(currentDay, cancellationToken);

                    responseTextBuilder = new ResponseTextBuilder($"День {currentDay.Name.AddBoldAndQuotes()} перенесён в цикл {targetCycle.Name.AddBoldAndQuotes()}",
                        $"Выберите интересующую настройку для цикла {currentUserContext.DataManager.CurrentCycle.ThrowIfNull().Name.AddBoldAndQuotes()}");

                    buttonsSets = (ButtonsSet.SettingCycle, ButtonsSet.CyclesList);

                    break;

                case CommonConsts.DomainsAndEntities.Day:
                    if (currentUserContext.DataManager.CurrentExercise.ThrowIfNull().DayId == targetDomainID)
                    {
                        responseTextBuilder = new ResponseTextBuilder($"Ошибка при переносе упражнения!", "Нельзя перенести упражнение в тот же самый день",
                            $"Выберите день, в который хотите перенести упражнение {currentUserContext.DataManager.CurrentExercise.Name.AddBoldAndQuotes()}");
                        buttonsSets = (ButtonsSet.ReplaceToDay, ButtonsSet.SettingExercise);

                        informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

                        return informationSet;
                    }

                    DTODay targetDay = currentUserContext.UserInformation.Cycles.SelectMany(cycle => cycle.Days)
                                                                                      ?.FirstOrDefault(day => day.Id == targetDomainID)
                        ?? throw new InvalidOperationException($"Не удалось найти targetDomain c ID = '{targetDomainID}' среди дней неархивных циклов у пользователя '{currentUserContext.UserInformation.UserId}'");

                    DTOExercise currentExercise = currentUserContext.DataManager.CurrentExercise;

                    targetDay.Exercises.Add(currentExercise);

                    DTODay oldDayByExercise = currentExercise.Day.ThrowIfNull();

                    int indexToDeleteExercise = oldDayByExercise.Exercises.FindIndex(x => x.Id == currentExercise.Id);
                    if (indexToDeleteExercise == -1)
                        throw new InvalidOperationException($"Не удалось определить индекс упражнения (ID = {currentExercise.Id}) для удаления из старого дня (ID = '{oldDayByExercise.Id})' среди упражнений ({string.Join(",", oldDayByExercise.Exercises.Select(x => x.Id))}) у пользователя '{currentUserContext.UserInformation.UserId}'");

                    oldDayByExercise.Exercises.RemoveAt(indexToDeleteExercise);

                    currentExercise.Day = targetDay;
                    currentExercise.DayId = targetDay.Id;

                    await this.Db.UpdateEntity(currentExercise, cancellationToken);

                    responseTextBuilder = new ResponseTextBuilder($"Упражнение {currentExercise.Name.AddBoldAndQuotes()} перенесено в день {targetDay.Name.AddBoldAndQuotes()}",
                        $"Выберите интересующую настройку для дня {currentUserContext.DataManager.CurrentDay.ThrowIfNull().Name.AddBoldAndQuotes()} ({currentUserContext.DataManager.CurrentCycle.ThrowIfNull().Name.AddBold()})");

                    buttonsSets = (ButtonsSet.SettingDay, ButtonsSet.DaysList);

                    break;
                default:
                    throw new NotImplementedException($"Неожиданный callbackQueryParser.DomainType: {callbackQueryParser.DomainType}");
            }

            informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private IInformationSet ChangeNameCommand(CallBackCHTools callBackCHTools)
        {
            CallbackQueryParser callbackQueryParser = callBackCHTools.CallbackQueryParser;
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets;

            switch (callbackQueryParser.DomainType)
            {
                case CommonConsts.DomainsAndEntities.Cycle:
                    currentUserContext.Navigation.SetMessageNavigationTarget(MessageNavigationTarget.ChangeNameCycle);

                    responseTextBuilder = new ResponseTextBuilder($"Введите новое название для цикла {currentUserContext.DataManager.CurrentCycle.ThrowIfNull().Name.AddBoldAndQuotes()}");
                    buttonsSets = (ButtonsSet.None, ButtonsSet.SettingCycle);
                    break;

                case CommonConsts.DomainsAndEntities.Day:
                    currentUserContext.Navigation.SetMessageNavigationTarget(MessageNavigationTarget.ChangeNameDay);

                    responseTextBuilder = new ResponseTextBuilder($"Введите новое название для дня {currentUserContext.DataManager.CurrentDay.ThrowIfNull().Name.AddBoldAndQuotes()}");
                    buttonsSets = (ButtonsSet.None, ButtonsSet.SettingDay);
                    break;

                case CommonConsts.DomainsAndEntities.Exercise:
                    currentUserContext.Navigation.SetMessageNavigationTarget(MessageNavigationTarget.ChangeNameExercise);

                    responseTextBuilder = new ResponseTextBuilder($"Введите новое название для упражнения {currentUserContext.DataManager.CurrentExercise.ThrowIfNull().Name.AddBoldAndQuotes()}");
                    buttonsSets = (ButtonsSet.None, ButtonsSet.SettingExercise);
                    break;
                default:
                    throw new NotImplementedException($"Неожиданный callbackQueryParser.DomainType: {callbackQueryParser.DomainType}");
            }

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private IInformationSet ChangeModeCommand(CallBackCHTools callBackCHTools)
        {
            CallbackQueryParser callbackQueryParser = callBackCHTools.CallbackQueryParser;
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets;

            switch (callbackQueryParser.DomainType)
            {
                case CommonConsts.DomainsAndEntities.Exercise:

                    responseTextBuilder = new ResponseTextBuilder($"Выберите новый тип для упражнения {currentUserContext.DataManager.CurrentExercise.ThrowIfNull().Name.AddBoldAndQuotes()}");
                    buttonsSets = (ButtonsSet.ChangeType, ButtonsSet.SettingExercise);
                    break;
                default:
                    throw new NotImplementedException($"Неожиданный callbackQueryParser.DomainType: {callbackQueryParser.DomainType}");
            }

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private async Task<IInformationSet> ChangedModeCommand(CallBackCHTools callBackCHTools, CancellationToken cancellationToken)
        {
            CallbackQueryParser callbackQueryParser = callBackCHTools.CallbackQueryParser;
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            IDTODomain DTODomain = currentUserContext.DataManager.GetRequiredCurrentDomain(callbackQueryParser.DomainType);

            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets;

            switch (callbackQueryParser.DomainType)
            {
                case CommonConsts.DomainsAndEntities.Exercise:

                    callbackQueryParser.TryGetAdditionalParameter(0, out string? modeStr);

                    if (string.IsNullOrWhiteSpace(modeStr))
                        throw new InvalidOperationException($"Не удалось получить новый режим упражнения");

                    ExercisesMods newMode = (ExercisesMods)int.Parse(modeStr);

                    ((DTOExercise)DTODomain).Mode = newMode;
                    await this.Db.UpdateEntity(DTODomain, cancellationToken);

                    responseTextBuilder = new ResponseTextBuilder($"Режим для упражнения {DTODomain.Name.AddBoldAndQuotes()} изменён на {newMode.ToString().AddBoldAndQuotes()}",
                        $"Выберите интересующую настройку для упражнения {DTODomain.Name.AddBoldAndQuotes()}");
                    buttonsSets = (ButtonsSet.SettingExercise, ButtonsSet.ExercisesList);
                    break;
                default:
                    throw new NotImplementedException($"Неожиданный callbackQueryParser.DomainType: {callbackQueryParser.DomainType}");
            }

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private async Task<IInformationSet> PeriodCommand(CallBackCHTools callBackCHTools, CancellationToken cancellationToken)
        {
            CallbackQueryParser callbackQueryParser = callBackCHTools.CallbackQueryParser;
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            IInformationSet informationSet;

            string operation = callbackQueryParser.GetRequiredAdditionalParameter(0);
            string monthFilterPeriodStr = callbackQueryParser.GetRequiredAdditionalParameter(1);
            int monthFilterPeriod = int.Parse(monthFilterPeriodStr);

            switch (operation)
            {
                case "Export/Excel":

                    informationSet = await TryGetExportFile(currentUserContext, ".xlsx", monthFilterPeriod, cancellationToken);
                       
                    break;
                case "Export/JSON":

                    informationSet = await TryGetExportFile(currentUserContext, ".json", monthFilterPeriod, cancellationToken);

                    break;
                default:
                    throw new NotImplementedException($"Неожиданный {nameof(operation)}: {operation}");
            }

            return informationSet;
        }

        private IInformationSet DeleteCommand(CallBackCHTools callBackCHTools)
        {
            CallbackQueryParser callbackQueryParser = callBackCHTools.CallbackQueryParser;
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            Dictionary<string, string> additionalParameters = new Dictionary<string, string>() { { "DomainType", callbackQueryParser.DomainType } };
            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets;

            switch (callbackQueryParser.DomainType)
            {
                case CommonConsts.DomainsAndEntities.Account:
                    responseTextBuilder = new ResponseTextBuilder("Вы уверены?", $"{"Удаление аккаунта приведёт к полной и безвозвратной потере информации о ваших тренировках".AddBold()}");
                    buttonsSets = (ButtonsSet.ConfirmDelete, ButtonsSet.Settings);

                    break;

                case CommonConsts.DomainsAndEntities.Cycle:
                    responseTextBuilder = new ResponseTextBuilder("Вы уверены?", $"{"Удаление цикла приведёт к полной и безвозвратной потере информации о ваших тренировках в этом цикле".AddBold()}");
                    buttonsSets = (ButtonsSet.ConfirmDelete, ButtonsSet.SettingCycle);

                    break;

                case CommonConsts.DomainsAndEntities.Day:
                    responseTextBuilder = new ResponseTextBuilder("Вы уверены?", $"{"Удаление дня приведёт к полной и безвозвратной потере информации о ваших тренировках в этом дне".AddBold()}");
                    buttonsSets = (ButtonsSet.ConfirmDelete, ButtonsSet.SettingDay);

                    break;

                case CommonConsts.DomainsAndEntities.Exercise:
                    responseTextBuilder = new ResponseTextBuilder("Вы уверены?", $"{"Удаление упражнения приведёт к полной и безвозвратной потере информации о ваших тренировках с этим упражнением".AddBold()}");
                    buttonsSets = (ButtonsSet.ConfirmDelete, ButtonsSet.SettingExercise);

                    break;

                case CommonConsts.DomainsAndEntities.ResultsExercise:
                    responseTextBuilder = new ResponseTextBuilder("Вы уверены?", $"{"Удаление подходов приведёт к полной и безвозвратной потере информации".AddBold()}",
                        "Для удаления введите кол-во последних записей, которые требуется удалить");
                    buttonsSets = (ButtonsSet.None, ButtonsSet.SettingExercise);

                    currentUserContext.Navigation.SetMessageNavigationTarget(MessageNavigationTarget.DeleteResultsExercise);

                    break;
                default:
                    throw new NotImplementedException($"Неожиданный callbackQueryParser.DomainType: {callbackQueryParser.DomainType}");
            }

            IInformationSet informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets, additionalParameters);

            return informationSet;
        }

        private async Task<IInformationSet> ConfirmDeleteCommand(CallBackCHTools callBackCHTools, CancellationToken cancellationToken)
        {
            CallbackQueryParser callbackQueryParser = callBackCHTools.CallbackQueryParser;
            UserContext currentUserContext = callBackCHTools.HandlerResult.CurrentUserContext;

            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets;
            IInformationSet informationSet;

            if (callbackQueryParser.DomainType == CommonConsts.DomainsAndEntities.Account)
            {
                await this.ContextKeeper.RemoveUserContext(currentUserContext.UserInformation.UserId, cancellationToken);
                callBackCHTools.HandlerResult.IsContextRemoved = true;

                UserInformation currentUser = await this.UserInformationRepository.GetRequiredUserInformation(currentUserContext.UserInformation.UserId, cancellationToken);
                await this.UserInformationRepository.DeleteAccount(currentUser, cancellationToken);
                await this.LimitsKeeper.RemoveAllUserLimits(currentUser.UserId, cancellationToken);

                buttonsSets = (ButtonsSet.None, ButtonsSet.None);
                responseTextBuilder = new ResponseTextBuilder("Аккаунт успешно удалён");
            }
            else
            {
                IDTODomain DTODomain = currentUserContext.DataManager.GetRequiredCurrentDomain(callbackQueryParser.DomainType);

                switch (callbackQueryParser.DomainType)
                {
                    case CommonConsts.DomainsAndEntities.Cycle:
                        if (currentUserContext.DataManager.CurrentCycle.ThrowIfNull().IsActive)
                        {
                            responseTextBuilder = new ResponseTextBuilder("Ошибка при удалении!", "Нельзя удалить активный цикл!",
                                $"Выберите интересующую настройку для цикла {currentUserContext.DataManager.CurrentCycle.Name.AddBoldAndQuotes()}");
                            buttonsSets = (ButtonsSet.SettingCycle, ButtonsSet.CyclesList);

                            informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

                            return informationSet;
                        }

                        currentUserContext.UserInformation.Cycles.Remove((DTOCycle)DTODomain);

                        responseTextBuilder = new ResponseTextBuilder($"Цикл {DTODomain.Name.AddBoldAndQuotes()} удалён!", "Выберите интересующий цикл");
                        buttonsSets = (ButtonsSet.CyclesList, ButtonsSet.SettingCycles);
                        break;

                    case CommonConsts.DomainsAndEntities.Day:

                        currentUserContext.DataManager.CurrentCycle.ThrowIfNull().Days.Remove((DTODay)DTODomain);

                        responseTextBuilder = new ResponseTextBuilder($"День {DTODomain.Name.AddBoldAndQuotes()} удалён!", $"Выберите интересующий день из цикла {currentUserContext.DataManager.CurrentCycle.ThrowIfNull().Name.AddBoldAndQuotes()}");
                        buttonsSets = (ButtonsSet.DaysList, ButtonsSet.SettingDays);
                        break;

                    case CommonConsts.DomainsAndEntities.Exercise:

                        currentUserContext.DataManager.CurrentDay.ThrowIfNull().Exercises.Remove((DTOExercise)DTODomain);

                        responseTextBuilder = new ResponseTextBuilder($"Упражнение {DTODomain.Name.AddBoldAndQuotes()} удалёно!", $"Выберите интересующее упражнение из дня {currentUserContext.DataManager.CurrentDay.ThrowIfNull().Name.AddBoldAndQuotes()} ({currentUserContext.DataManager.CurrentCycle.ThrowIfNull().Name.AddBold()})");
                        buttonsSets = (ButtonsSet.ExercisesList, ButtonsSet.SettingExercises);
                        break;
                    default:
                        throw new NotImplementedException($"Неожиданный callbackQueryParser.DomainType: {callbackQueryParser.DomainType}");
                }

                await this.Db.RemoveEntity(DTODomain, cancellationToken);
                currentUserContext.DataManager.ResetCurrentDomain(DTODomain);
            }

            informationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            return informationSet;
        }

        private async Task<IInformationSet> TryGetExportFile(UserContext currentUserContext, string fileExtenstion, int monthFilterPeriod, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(fileExtenstion) || !fileExtenstion.StartsWith("."))
                throw new InvalidOperationException($"Получено некорректное расширение файла");

            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets = (ButtonsSet.Settings, ButtonsSet.Main);

            long userId = currentUserContext.UserInformation.UserId;

            IInformationSet result;

            DateTime? endLimitDateTime = await LimitsKeeper.GetUserTimeLimit(userId, "Export", cancellationToken);

            if (endLimitDateTime != null && endLimitDateTime.Value > DateTime.UtcNow)
            {
                string userLocalDateTimeStr = TimeHelper.FormatUtcAsUserLocalDateTime(endLimitDateTime.Value,
                                                                                      TimeHelper.GetTimeZoneInfo(currentUserContext.UserInformation.TimeZoneId), 
                                                                                      CommonConsts.Common.DateTimeFormatHoursFirst);

                responseTextBuilder = new ResponseTextBuilder($"Следующее выполнение этой операции будет доступно {userLocalDateTimeStr})",
                                                               "Выберите интересующую настройку");

                result = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);
            }
            else
            {
                IQueryable<ResultExercise> resultsExercisesForExcel = SharedExercisesAndResultsLogicHelper.GetAllUserResultsExercises(this.Db, currentUserContext);

                if (!await resultsExercisesForExcel.AnyAsync(cancellationToken))
                {
                    responseTextBuilder = new ResponseTextBuilder("Отсутствуют результаты для экспорта", 
                        "Выберите интересующую настройку");

                    result = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);
                    return result;
                }

                await LimitsKeeper.SetUserTimeLimit(userId, "Export", TimeSpan.FromHours(6), cancellationToken);

                TimeZoneInfo timeZone = TimeHelper.GetTimeZoneInfo(currentUserContext.UserInformation.TimeZoneId);

                RecyclableMemoryStream recyclableMemoryStream;

                switch (fileExtenstion)
                {
                    case ".xlsx":
                        recyclableMemoryStream = await ExcelExportHelper.GetExcelFile(currentUserContext.UserInformation.Cycles, 
                                                                                      resultsExercisesForExcel,
                                                                                      monthFilterPeriod,
                                                                                      timeZone,
                                                                                      cancellationToken);
                    break;
                    case ".json":
                        recyclableMemoryStream = await JsonExportHelper.GetJSONFile(currentUserContext.UserInformation, 
                                                                                    resultsExercisesForExcel, 
                                                                                    monthFilterPeriod,
                                                                                    timeZone,
                                                                                    cancellationToken);
                    break;
                    default:
                        throw new NotSupportedException("Неподдерживаемый формат экспорта");
                }

                string fileName = $"Workout{fileExtenstion}";

                if (recyclableMemoryStream.CanSeek && recyclableMemoryStream.Position != 0)
                    recyclableMemoryStream.Position = 0;

                result = new FileInformationSet(recyclableMemoryStream, fileName, $"Тренировки успешно экспортированы!", buttonsSets);
            }

            return result;
        }
    }
}