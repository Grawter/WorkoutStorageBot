using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using WorkoutStorageModels.Entities.BusinessLogic;
using WorkoutStorageModels.Entities.Core.Logging;
using WorkoutStorageModels.Entities.Import;

namespace WorkoutStorageModels.AppContext
{
    public class EntityContext : DbContext
    {
        public DbSet<UserInformation> UsersInformation => Set<UserInformation>();
        public DbSet<Cycle> Cycles => Set<Cycle>();
        public DbSet<Day> Days => Set<Day>();
        public DbSet<Exercise> Exercises => Set<Exercise>();
        public DbSet<ResultExercise> ResultsExercises => Set<ResultExercise>();
        public DbSet<Log> Logs => Set<Log>();
        public DbSet<ImportInfo> ImportInfo => Set<ImportInfo>();

        public EntityContext(DbContextOptions<EntityContext> options) : base(options)
        { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // SQLite не хранит Kind у DateTime: при чтении всегда приходит DateTimeKind.Unspecified.
            // В БД хранится только UTC. Конвертер помечает прочитанные даты как Kind=Utc.
            // Для Npgsql конвертер не нужен: DateTime маппится в timestamptz, при чтении Kind=Utc,
            // а запись требует Kind=Utc — это обеспечивает код через TimeProvider.GetUtcNow().UtcDateTime.
            if (Database.IsSqlite())
            {
                ValueConverter<DateTime, DateTime> utcConverter = new(
                    convertToProviderExpression: value => value, // на запись Kind не меняем; обеспечивает код через TimeProvider
                    convertFromProviderExpression: value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

                foreach (IMutableEntityType entityType in modelBuilder.Model.GetEntityTypes())
                {
                    foreach (IMutableProperty property in entityType.GetProperties())
                    {
                        if (property.ClrType == typeof(DateTime))
                            property.SetValueConverter(utcConverter);
                    }
                }
            }
        }
    }
}