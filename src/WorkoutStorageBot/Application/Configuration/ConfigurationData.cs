namespace WorkoutStorageBot.Application.Configuration
{
    internal class ConfigurationData
    {
        public AppSettings App { get; set; } = new AppSettings();
        public DbSettings DB { get; set; } = new DbSettings() { ConnectionString = string.Empty };
        public RedisSettings? Redis { get; set; }
        public BotSettings Bot { get; set; } = new BotSettings() { Token = string.Empty };
        public NotificationsSettings Notifications { get; set; } = new NotificationsSettings();

        public string? AboutBotText { get; set; }
    }

    internal class AppSettings
    {
        public AppMode Mode { get; set; } = AppMode.SelfHosted;
    }

    internal class DbSettings
    {
        public bool EnsureCreated { get; set; }
        public DbProvider Provider { get; set; } = DbProvider.Sqlite;
        public required string ConnectionString { get; set; }
    }

    internal class BotSettings
    {
        public required string Token { get; set; }
        public bool WhiteListIsEnable { get; set; }
        public IEnumerable<string> OwnersChatIDs { get; set; } = [];
        public int SlidingExpirationLocalCache { get; set; } = 0;
        public bool IsNeedLimits { get; set; }
        public bool IsSupportOnlyKnownTypes { get; set; }
    }

    internal class NotificationsSettings
    {
        public bool NotifyOwnersAboutCriticalErrors { get; set; }
        public bool NotifyOwnersAboutRuntimeErrors { get; set; }
    }

    internal class RedisSettings
    {
        public required string ConnectionString { get; set; }
        public string Prefix { get; set; } = "wsb";
        public int ContextTtlHours { get; set; }
    }

    internal enum AppMode
    {
        SelfHosted = 0,
        Distributed = 1,
    }

    internal enum DbProvider
    {
        Sqlite = 0,
        PostgreSql = 1,
    }
}