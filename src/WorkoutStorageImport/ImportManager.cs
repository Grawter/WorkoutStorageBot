using System.Text.Json;
using System.Text.Json.Serialization;
using WorkoutStorageImport.Models;
using WorkoutStorageModels.AppContext;
using WorkoutStorageModels.Entities.BusinessLogic;
using WorkoutStorageModels.Entities.Import;
using WorkoutStorageModels.Interfaces;

namespace WorkoutStorageImport
{
    internal class ImportManager
    {
        internal ImportManager(EntityContext entityContext)
        {
            ArgumentNullException.ThrowIfNull(entityContext);

            EntityContext = entityContext;
        }

        private readonly EntityContext EntityContext;

        internal string ImportResult { get; private set; } = "Результат будет сформирован после вызова метода 'ExecuteImport'";

        internal void ExecuteImport(UserInformation userInformation, string inputStr, JsonSerializerOptions? options = null)
        {
            if (!EntityContext.UsersInformation.Any(x => x.Id == userInformation.Id))
                throw new InvalidOperationException($"UserInformation с Id={userInformation.Id} отсутствует в БД.");

            DTOUserInformation DTOUserInformation = DeserializationWorkout(inputStr, options);

            ValidateData(userInformation, DTOUserInformation.Cycles);
            ImportData(userInformation, DTOUserInformation.Cycles);
        }

        private DTOUserInformation DeserializationWorkout(string workoutStr, JsonSerializerOptions? options)
        {
            JsonSerializerOptions jsonSerializerOptions = options ?? new JsonSerializerOptions()
            {
                ReferenceHandler = ReferenceHandler.IgnoreCycles,
            };

            DTOUserInformation DTOUserInformation = JsonSerializer.Deserialize<DTOUserInformation>(workoutStr, jsonSerializerOptions) ??
                throw new InvalidOperationException("Результат десериализации - null");

            return DTOUserInformation;
        }

        private void ValidateData(UserInformation userInformation, List<Cycle> cycles)
        {
            foreach (Cycle cycle in cycles)
            {
                if (cycle.UserInformationId != userInformation.Id)
                    throw new InvalidOperationException(
                        $"Не соответствие! Cycle.Id={cycle.Id}: Cycle.UserInformationId={cycle.UserInformationId} != UserInformation.Id={userInformation.Id}");

                if (cycle.Days == null)
                {
                    continue;
                }

                foreach (Day day in cycle.Days)
                {
                    if (day.CycleId != cycle.Id)
                        throw new InvalidOperationException(
                            $"Не соответствие! Day.Id={day.Id}: CycleId={day.CycleId} != Cycle.Id={cycle.Id}");

                    if (day.Exercises == null)
                    {
                        continue;
                    }

                    foreach (Exercise exercise in day.Exercises)
                    {
                        if (exercise.DayId != day.Id)
                            throw new InvalidOperationException(
                                $"Не соответствие! Exercise.Id={exercise.Id}: DayId={exercise.DayId} != Day.Id={day.Id}");

                        if (exercise.ResultsExercise == null)
                        {
                            continue;
                        }

                        foreach (ResultExercise re in exercise.ResultsExercise)
                        {
                            if (re.ExerciseId != exercise.Id)
                                throw new InvalidOperationException(
                                    $"Не соответствие! ResultExercise.Id={re.Id}: ExerciseId={re.ExerciseId} != Exercise.Id={exercise.Id}");

                            if (re.DateTime.Kind != DateTimeKind.Utc)
                                throw new InvalidOperationException(
                                    $"Файл импорта устаревшего формата: ResultExercise.Id={re.Id} содержит дату без UTC (Kind={re.DateTime.Kind}). Импорт таких файлов не поддерживается.");
                        }
                    }
                }
            }
        }

        private void ImportData(UserInformation userInformation, List<Cycle> cycles)
        {
            DateTime currentDate = DateTime.UtcNow;

            int countCycles = 0, countDays = 0, countExercise = 0, countResultExercise = 0;

            foreach (Cycle cycle in cycles)
            {
                ProcessEntity(cycle, userInformation.Id, currentDate, ref countCycles);

                if (cycle.Days == null)
                {
                    continue;
                }

                foreach (Day day in cycle.Days)
                {
                    ProcessEntity(day, userInformation.Id, currentDate, ref countDays);

                    if (day.Exercises == null)
                    {
                        continue;
                    }

                    foreach (Exercise exercise in day.Exercises)
                    {
                        ProcessEntity(exercise, userInformation.Id, currentDate, ref countExercise);

                        if (exercise.ResultsExercise == null)
                        {
                            continue;
                        }

                        foreach (ResultExercise resultExercise in exercise.ResultsExercise)
                        {
                            ProcessEntity(resultExercise, userInformation.Id, currentDate, ref countResultExercise);
                        }
                    }
                }
            }

            EntityContext.SaveChanges();

            ImportResult = GetImportResult(userInformation, countCycles, countDays, countExercise, countResultExercise);
        }

        private void ProcessEntity(IEntity entityDomain, int userInformationId, DateTime currentDate, ref int countAddedEntityDomain)
        {
            if (TryAddIfEntityDomainIsUnique(entityDomain))
            {
                ++countAddedEntityDomain;
                AddImportInfoEntry(entityDomain, userInformationId, currentDate);
            }
        }

        private bool TryAddIfEntityDomainIsUnique(IEntity entityDomain)
        {
            bool entityIsNewForImport = false;

            switch (entityDomain)
            {
                case Cycle cycle:
                    if (EntityContext.Cycles.Any(x => x.Id == cycle.Id))
                    {
                        break;
                    }

                    if (EntityContext.Cycles.Local.Any(x => x.Id == cycle.Id))
                    {
                        entityIsNewForImport = true;
                    }
                    else
                    {
                        EntityContext.Cycles.Add(cycle);
                        entityIsNewForImport = true;
                    }

                    break;
                case Day day:
                    if (EntityContext.Days.Any(x => x.Id == day.Id))
                    {
                        break;
                    }

                    if (EntityContext.Days.Local.Any(x => x.Id == day.Id))
                    {
                        entityIsNewForImport = true;
                    }
                    else
                    {
                        EntityContext.Days.Add(day);
                        entityIsNewForImport = true;
                    }

                    break;

                case Exercise exercise:
                    if (EntityContext.Exercises.Any(x => x.Id == exercise.Id))
                    {
                        break;
                    }

                    if (EntityContext.Exercises.Local.Any(x => x.Id == exercise.Id))
                    {
                        entityIsNewForImport = true;
                    }
                    else
                    {
                        EntityContext.Exercises.Add(exercise);
                        entityIsNewForImport = true;
                    }

                    break;

                case ResultExercise resultExercise:
                    if (EntityContext.ResultsExercises.Any(x => x.Id == resultExercise.Id))
                    {
                        break;
                    }

                    if (EntityContext.ResultsExercises.Local.Any(x => x.Id == resultExercise.Id))
                    {
                        entityIsNewForImport = true;
                    }
                    else
                    {
                        EntityContext.ResultsExercises.Add(resultExercise);
                        entityIsNewForImport = true;
                    }

                    break;
                default:
                    throw new NotImplementedException($"Неожиданный entityDomain: {entityDomain.GetType().FullName}");
            }

            return entityIsNewForImport;
        }

        private void AddImportInfoEntry(IEntity entityDomain, int userInformationId, DateTime currentDate)
        {
            ImportInfo importInfo = new ImportInfo()
            {
                DomainId = entityDomain.Id,
                DomainType = entityDomain.GetType().Name,
                UserInformationId = userInformationId,
                DateTime = currentDate
            };

            EntityContext.ImportInfo.Add(importInfo);
        }

        private string GetImportResult(UserInformation userInformation, int countCycles, int countDays, int countExercise, int countResultExercise)
        {
            int allCountDomains = countCycles + countDays + countExercise + countResultExercise;

            return @$"Для пользователя с userInformationID = '{userInformation.Id}'/telegramID = '{userInformation.UserId}'/username = '{userInformation.Username}' было импортированно: 
{countCycles} циклов,
{countDays} дней,
{countExercise} упражнений,
{countResultExercise} результатов упражнений.
-----------------------
Всего импортированно записей: {allCountDomains}
";
        }
    }
}