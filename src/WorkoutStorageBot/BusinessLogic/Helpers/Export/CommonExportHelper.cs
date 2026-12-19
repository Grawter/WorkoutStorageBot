using Microsoft.EntityFrameworkCore;
using WorkoutStorageBot.Core.Helpers;
using WorkoutStorageModels.Entities.BusinessLogic;

namespace WorkoutStorageBot.BusinessLogic.Helpers.Export
{
    internal static class CommonExportHelper
    {
        internal static async Task<DateTime> GetFilterDateTime(int monthFilterPeriod, IQueryable<ResultExercise> fromDBData, TimeZoneInfo timeZone, CancellationToken cancellationToken)
        {
            DateTime filterDateTime = DateTime.MinValue;
            if (monthFilterPeriod > 0)
            {
                DateTime maxDateResult = await fromDBData.Select(r => r.DateTime).MaxAsync(cancellationToken);
                DateTime filterDateForUserLocal = TimeHelper.ConvertUtcToUserLocalDateTime(maxDateResult, timeZone).AddMonths(-monthFilterPeriod);
                filterDateTime = TimeHelper.ConvertUserLocalDateTimeToUtc(filterDateForUserLocal, timeZone);
            }
            return filterDateTime;
        }

        internal static IQueryable<ResultExercise> GetResultExercisesByFilterDate (IQueryable<ResultExercise> sourceDBData, DateTime filterDate)
        {
            if (filterDate > DateTime.MinValue)
                return sourceDBData.Where(re => re.DateTime >= filterDate);
            else
                return sourceDBData;
        }
    }
}