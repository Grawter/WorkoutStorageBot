namespace WorkoutStorageBot.Application.Configuration
{
    internal class ConfigurationData
    {
        public DbSettings DB { get; set; } = new DbSettings() { Database = string.Empty };
        public BotSettings Bot { get; set; } = new BotSettings() { Token = string.Empty };
        public NotificationsSettings Notifications { get; set; } = new NotificationsSettings();

        public string? AboutBotText { get; set; }
    }

    internal class DbSettings
    {
        public bool EnsureCreated { get; set; }
        public string? Server { get; set; }
        public required string Database { get; set; }
        public string? UserName { get; set; }
        public string? Password { get; set; }

        public string ConnectionString
        {
            get
            {
                if (string.IsNullOrWhiteSpace(Database))
                    throw new InvalidDataException("Не удалось сформировать строку подключения");

                return $"Data Source= {Database}";
            }
        }
    }

    internal class BotSettings
    {
        public required string Token { get; set; }
        public bool WhiteListIsEnable { get; set; }
        public IEnumerable<string> OwnersChatIDs { get; set; } = [];
        public bool IsNeedCacheContext { get; set; }
        public bool IsNeedLimits { get; set; }
        public bool IsSupportOnlyKnownTypes { get; set; }
    }

    internal class NotificationsSettings
    {
        public bool NotifyOwnersAboutCriticalErrors { get; set; }
        public bool NotifyOwnersAboutRuntimeErrors { get; set; }
    }
}