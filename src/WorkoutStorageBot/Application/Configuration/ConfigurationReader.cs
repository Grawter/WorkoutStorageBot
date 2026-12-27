using Microsoft.Extensions.Configuration;
using StackExchange.Redis;
using System.Data.Common;
using WorkoutStorageBot.Core.Extensions;

namespace WorkoutStorageBot.Application.Configuration
{
    internal class ConfigurationReader
    {
        internal static ConfigurationData GetConfiguration(string pathFileConfig)
        {
            if (!File.Exists(pathFileConfig))
                throw new Exception($"Указанный config-файл {pathFileConfig} не найден");

            IConfigurationBuilder configurationBuilder = new ConfigurationBuilder();

            IConfigurationRoot configurationRoot = configurationBuilder.AddJsonFile(pathFileConfig, optional: false, reloadOnChange: true)
                                                                    // Переменные окружения переопределяют значения JSON (разделитель секций — "__", например App__Mode, DB__ConnectionString, Redis__ConnectionString)
                                                                   .AddEnvironmentVariables()
                                                                   .Build();
            
            return GetConfigurationData(configurationRoot);
        }

        internal static ConfigurationData GetConfiguration(Stream configStream)
        {
            IConfigurationBuilder configurationBuilder = new ConfigurationBuilder();

            IConfigurationRoot configurationRoot = configurationBuilder.AddJsonStream(configStream)
                                                                   // Переменные окружения переопределяют значения JSON (разделитель секций — "__", например App__Mode, DB__ConnectionString, Redis__ConnectionString)
                                                                   .AddEnvironmentVariables()
                                                                   .Build();

            return GetConfigurationData(configurationRoot);
        }

        private static ConfigurationData GetConfigurationData(IConfigurationRoot configurationRoot)
        {
            ConfigurationData configurationData = new ConfigurationData();

            FillAboutBotText(configurationData, configurationRoot);

            FillAppSettings(configurationData.App, configurationRoot);

            FillDBSetting(configurationData.DB, configurationRoot);

            FillBotSettings(configurationData.Bot, configurationRoot);

            FillNotificationsSettings(configurationData.Notifications, configurationRoot);

            TryFillRedisSettings(configurationData, configurationRoot);

            ValidateConfiguration(configurationData);

            return configurationData;
        }

        private static void FillAboutBotText(ConfigurationData configurationData, IConfigurationRoot configuration)
            => configurationData.AboutBotText = configuration.GetSection("AboutBot")?.Value;

        private static void FillAppSettings(AppSettings settings, IConfigurationRoot configuration)
        {
            IConfigurationSection appSection = configuration.GetSection("App");
            settings.Mode = GetEnumOrDefault(appSection["Mode"], AppMode.SelfHosted, "Не удалось получить режим работы приложения");
        }

        private static void FillDBSetting(DbSettings settings, IConfigurationRoot configuration)
        {
            IConfigurationSection DBSection = configuration.GetRequiredSection("DB");

            settings.EnsureCreated = bool.Parse(GetValueOrDefault(DBSection["EnsureCreated"], "False"));
            settings.Provider = GetEnumOrDefault(DBSection["Provider"], DbProvider.Sqlite, "Не удалось получить провайдер БД");
            settings.ConnectionString = GetRequiredValue(DBSection["ConnectionString"], "Не удалось получить строку подключения к БД");
        }

        private static void FillBotSettings(BotSettings settings, IConfigurationRoot configuration)
        {
            IConfigurationSection botSection = configuration.GetRequiredSection("Bot");

            settings.Token = GetRequiredValue(botSection["Token"], "Не удалось получить токен телеграм бота");
            settings.WhiteListIsEnable = bool.Parse(GetRequiredValue(botSection["WhiteListIsEnable"], "Не удалось получить флаг белого списка"));
            settings.SlidingExpirationLocalCache = int.Parse(GetValueOrDefault(botSection["SlidingExpirationLocalCache"], "0"));
            settings.IsNeedLimits = bool.Parse(GetValueOrDefault(botSection["IsNeedLimits"], "True"));
            settings.IsSupportOnlyKnownTypes = bool.Parse(GetValueOrDefault(botSection["IsSupportOnlyKnownTypes"], "True"));

            IEnumerable<string> ownersChatIDs = GetChildrenCollection(botSection, "OwnersChatIDs");

            if (ownersChatIDs.HasItemsInCollection())
                settings.OwnersChatIDs = ownersChatIDs;
            else
                throw new InvalidOperationException("Не удалось получить идентификаторы владельцев");
        }

        private static void FillNotificationsSettings(NotificationsSettings settings, IConfigurationRoot configuration)
        {
            IConfigurationSection notifications = configuration.GetRequiredSection("Notifications");

            settings.NotifyOwnersAboutCriticalErrors = bool.Parse(
                GetRequiredValue(notifications["NotifyOwnersAboutCriticalErrors"], "Не удалось получить флаг уведомления о критических ошибках"));

            settings.NotifyOwnersAboutRuntimeErrors = bool.Parse(
                GetRequiredValue(notifications["NotifyOwnersAboutRuntimeErrors"], "Не удалось получить флаг уведомления о ошибках рантайма"));
        }

        private static void TryFillRedisSettings(ConfigurationData configurationData, IConfigurationRoot configuration)
        {
            if (configurationData.App.Mode == AppMode.SelfHosted)
                return;

            IConfigurationSection redisSection = configuration.GetSection("Redis");
            if (!redisSection.Exists())
                return;

            string redisConnectionStirng = GetRequiredValue(redisSection["ConnectionString"], "Не удалось получить строку подключения к Redis");

            RedisSettings settings = new RedisSettings()
            { 
                ConnectionString = redisConnectionStirng,
                Prefix = GetValueOrDefault(redisSection["Prefix"], "wsb")
            };

            string contextTtlHoursStr = GetValueOrDefault(redisSection["ContextTtlHours"], "0");
            if (!int.TryParse(contextTtlHoursStr, out int contextTtlHours))
                throw new InvalidOperationException($"Некорректное значение Redis.ContextTtlHours: '{contextTtlHoursStr}'");

            settings.ContextTtlHours = contextTtlHours;

            configurationData.Redis = settings;
        }

        private static void ValidateConfiguration(ConfigurationData configurationData)
        {
            DbConnectionStringBuilder builder;
            try
            {
                builder = new DbConnectionStringBuilder { ConnectionString = configurationData.DB.ConnectionString };
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Некорректная строка подключения к БД: {ex.Message}", ex);
            }

            switch (configurationData.DB.Provider)
            {
                case DbProvider.Sqlite:
                    if (!HasValue(builder, "Data Source"))
                        throw new InvalidOperationException("Для DB.Provider = Sqlite в строке подключения обязателен Data Source");
                    break;
                case DbProvider.PostgreSql:
                    if (!HasValue(builder, "Host") || !HasValue(builder, "Database"))
                        throw new InvalidOperationException("Для DB.Provider = PostgreSql в строке подключения обязательны Host и Database");
                    break;
                default:
                    throw new InvalidOperationException($"Неожиданный провайдер БД: {configurationData.DB.Provider}");
            }

            if (configurationData.Redis != null && !string.IsNullOrWhiteSpace(configurationData.Redis.ConnectionString))
            {
                try
                {
                    _ = ConfigurationOptions.Parse(configurationData.Redis.ConnectionString);
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException($"Некорректная строка подключения к Redis: {ex.Message}", ex);
                }
            }

            if (configurationData.App.Mode == AppMode.Distributed)
            {
                if (configurationData.DB.Provider != DbProvider.PostgreSql)
                    throw new InvalidOperationException("App.Mode = Distributed допускается только с DB.Provider = PostgreSql");

                if (configurationData.Redis == null || string.IsNullOrWhiteSpace(configurationData.Redis.ConnectionString))
                    throw new InvalidOperationException("App.Mode = Distributed требует секцию Redis с заполненным ConnectionString");
            }
        }

        private static bool HasValue(DbConnectionStringBuilder builder, string key)
            => builder.TryGetValue(key, out object? value) && !string.IsNullOrWhiteSpace(value?.ToString());

        private static TEnum GetEnumOrDefault<TEnum>(string? value, TEnum defaultValue, string errorMessage) where TEnum : struct, Enum
        {
            if (string.IsNullOrWhiteSpace(value))
                return defaultValue;

            if (!value.TryParseToEnum(out TEnum result))
                throw new InvalidOperationException($"{errorMessage}: '{value}'");

            return result;
        }

        private static string GetValueOrDefault(string? value, string defaultValue)
        {
            if (string.IsNullOrWhiteSpace(value))
                return defaultValue;

            return value;
        }

        private static string GetRequiredValue(string? value, string emptyOrNullErrorMessage)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new InvalidOperationException(emptyOrNullErrorMessage);

            return value;
        }

        private static IEnumerable<string> GetChildrenCollection(IConfigurationSection configurationSection, string sectionPath, bool isRequiredSection = true)
        {
            IConfigurationSection targerConfigurationSection = isRequiredSection
                                                               ? configurationSection.GetRequiredSection(sectionPath)
                                                               : configurationSection.GetSection(sectionPath);

            return targerConfigurationSection.GetChildren()
                                             .Where(x => !string.IsNullOrWhiteSpace(x.Value))
                                             .Select(c => c.Value!)
                                             .ToList();
        }
    }
}