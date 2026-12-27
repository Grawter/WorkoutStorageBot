using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using WorkoutStorageBot.BusinessLogic.Extensions;

namespace WorkoutStorageBot.Application.Configuration
{
    internal class ConfigurationManager
    {
        private static JsonSerializerOptions jsonSerializerOptions = new JsonSerializerOptions
        {
            WriteIndented = true, // форматированная сериализация с табуляцией
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All), // Чтобы кириллические (или возможные другие) символы не экранировались
        };

        private const string FlagsKeySegment = "flags";
        private const string WhiteListFlagName = "WhiteListIsEnable";
        private const string IsNeedLimitsFlagName = "IsNeedLimits";

        private readonly ILogger logger;

        private readonly ConfigurationData originalConfigurationData;

        private readonly ConfigurationData changedConfigurationData;

        private readonly IConnectionMultiplexer? connectionMultiplexer;
        private readonly string flagsKeyPrefix;

        internal IEnumerable<string> OwnersChatIDs { get; }

        internal string? AboutBotText => originalConfigurationData.AboutBotText;

        internal bool IsNeedEnsureCreated => originalConfigurationData.DB.EnsureCreated;

        internal bool IsSupportOnlyKnownTypes => originalConfigurationData.Bot.IsSupportOnlyKnownTypes;

        internal bool NotifyOwnersAboutRuntimeErrors => originalConfigurationData.Notifications.NotifyOwnersAboutRuntimeErrors;
        internal bool NotifyOwnersAboutCriticalErrors => originalConfigurationData.Notifications.NotifyOwnersAboutCriticalErrors;

        public ConfigurationManager(ILogger<ConfigurationManager> logger, ConfigurationData configurationData)
            : this(logger, configurationData, null, null)
        {
        }

        public ConfigurationManager(ILogger<ConfigurationManager> logger,
                                    ConfigurationData configurationData,
                                    IConnectionMultiplexer? connectionMultiplexer,
                                    string? redisKeyPrefix)
        {
            this.logger = logger;
            this.originalConfigurationData = configurationData;
            this.changedConfigurationData = GetDeepCopy(configurationData);
            this.connectionMultiplexer = connectionMultiplexer;
            this.flagsKeyPrefix = string.IsNullOrWhiteSpace(redisKeyPrefix) ? "wsb" : redisKeyPrefix;

            this.OwnersChatIDs = configurationData.Bot.OwnersChatIDs;

            SetCensorToConfigurationData(this.originalConfigurationData, true);
            SetCensorToConfigurationData(this.changedConfigurationData, true);
        }

        internal string GetSerializedStartedConfigurationData()
            => JsonSerializer.Serialize(originalConfigurationData, jsonSerializerOptions);
        
        internal async Task<string> GetSerializedCurrentConfigurationData(CancellationToken cancellationToken)
        {
            changedConfigurationData.Bot.WhiteListIsEnable = await GetWhiteListIsEnable(cancellationToken);
            changedConfigurationData.Bot.IsNeedLimits = await GetIsNeedLimits(cancellationToken);

            return JsonSerializer.Serialize(this.changedConfigurationData, jsonSerializerOptions);
        }

        internal async Task<bool> GetWhiteListIsEnable(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (connectionMultiplexer == null)
                return changedConfigurationData.Bot.WhiteListIsEnable;

            RedisValue value = await connectionMultiplexer.GetDatabase().StringGetAsync(GetFlagKey(WhiteListFlagName));
            if (value.IsNullOrEmpty)
                return changedConfigurationData.Bot.WhiteListIsEnable;

            return (bool)value;
        }

        internal async Task SetWhiteListIsEnable(bool value, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            changedConfigurationData.Bot.WhiteListIsEnable = value;

            if (connectionMultiplexer != null)
                await connectionMultiplexer.GetDatabase().StringSetAsync(GetFlagKey(WhiteListFlagName), value);

            logger.LogWarning($"Глобальный режим белого списка установлен в: {value}");
        }

        internal async Task<bool> GetIsNeedLimits(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (connectionMultiplexer == null)
                return changedConfigurationData.Bot.IsNeedLimits;

            RedisValue value = await connectionMultiplexer.GetDatabase().StringGetAsync(GetFlagKey(IsNeedLimitsFlagName));
            if (value.IsNullOrEmpty)
                return changedConfigurationData.Bot.IsNeedLimits;

            return (bool)value;
        }

        internal async Task SetIsNeedLimits(bool value, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            changedConfigurationData.Bot.IsNeedLimits = value;

            if (connectionMultiplexer != null)
                await connectionMultiplexer.GetDatabase().StringSetAsync(GetFlagKey(IsNeedLimitsFlagName), value);

            logger.LogWarning($"Глобальный режим использования лимитов переключён в: {value}");
        }

        private ConfigurationData GetDeepCopy(ConfigurationData configurationData)
        {
            return JsonSerializer.Deserialize<ConfigurationData>(JsonSerializer.Serialize(configurationData))
                    ?? throw new InvalidOperationException("Десериализация configurationData вернула null");
        }

        private void SetCensorToConfigurationData(ConfigurationData configurationData, bool isNeedCensorOwnersChatIDs)
        {
            SetCensorToDBSettings(configurationData.DB);
            SetCensorToBotSettings(configurationData.Bot, isNeedCensorOwnersChatIDs);
            SetCensorToRedisSettings(configurationData.Redis);
        }

        private void SetCensorToDBSettings(DbSettings dbSettings)
        {
            dbSettings.ConnectionString = ConnectionStringCensor.CensorDb(dbSettings.ConnectionString);
        }

        private void SetCensorToBotSettings(BotSettings botSettings, bool isNeedCensorOwnersChatIDs)
        {
            botSettings.Token = botSettings.Token.GetValueWithCensor(3);

            if (isNeedCensorOwnersChatIDs)
                botSettings.OwnersChatIDs = botSettings.OwnersChatIDs.Where(x => !string.IsNullOrWhiteSpace(x))
                                                                     .Select(x => x.GetValueWithCensor(3))
                                                                     .ToArray();
        }

        private void SetCensorToRedisSettings(RedisSettings? redisSettings)
        {
            if (redisSettings == null)
                return;

            redisSettings.ConnectionString = ConnectionStringCensor.CensorRedis(redisSettings.ConnectionString);
        }

        private string GetFlagKey(string flagName) 
            => $"{flagsKeyPrefix}:{FlagsKeySegment}:{flagName}";
    }
}