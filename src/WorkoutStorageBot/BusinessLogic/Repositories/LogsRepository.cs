using Microsoft.EntityFrameworkCore;
using WorkoutStorageBot.Model.AppContext;
using WorkoutStorageModels.Entities.Core.Logging;

namespace WorkoutStorageBot.BusinessLogic.Repositories
{
    internal class LogsRepository
    {
        private readonly EntityContext db;

        public LogsRepository(EntityContext db)
        {
            this.db = db;
        }

        internal IQueryable<Log> GetLastLogs(int count)
            => db.Logs.AsNoTracking()
                      .OrderByDescending(x => x.Id)
                      .Take(count);

        internal IQueryable<Log> GetLastLogs(string logLevel, int count)
            => db.Logs.AsNoTracking()
                      .Where(x => x.LogLevel == logLevel)
                      .OrderByDescending(x => x.Id)
                      .Take(count);

        internal async Task<Log?> GetLogByEventId(int eventID, CancellationToken cancellationToken)
           => await db.Logs.AsNoTracking()
                           .FirstOrDefaultAsync(x => x.EventID == eventID, cancellationToken);

        internal async Task<Log?> GetLogById(int id, CancellationToken cancellationToken)
            => await db.Logs.AsNoTracking()
                            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }
}