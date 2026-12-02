using Microsoft.Extensions.Logging;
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

        private readonly ILogger logger;

        private readonly ConfigurationData originalConfigurationData;

        private readonly ConfigurationData changedConfigurationData;

        internal bool WhiteListIsEnable 
        { 
            get => changedConfigurationData.Bot.WhiteListIsEnable; 
            set
            {
                changedConfigurationData.Bot.WhiteListIsEnable = value;

                logger.LogWarning($"Глобальный режим белого списка установлен в: {changedConfigurationData.Bot.WhiteListIsEnable}");
            } 
        }

        internal bool IsNeedLimits
        {
            get => changedConfigurationData.Bot.IsNeedLimits;
            set
            {
                changedConfigurationData.Bot.IsNeedLimits = value;

                logger.LogWarning($"Глобальный режим использования лимитов переключён в: {changedConfigurationData.Bot.IsNeedLimits}");
            }
        }

        internal IEnumerable<string> OwnersChatIDs => originalConfigurationData.Bot.OwnersChatIDs;

        internal string? AboutBotText => originalConfigurationData.AboutBotText;

        internal bool IsNeedEnsureCreated => originalConfigurationData.DB.EnsureCreated;

        internal bool IsSupportOnlyKnownTypes => originalConfigurationData.Bot.IsSupportOnlyKnownTypes;

        internal bool NotifyOwnersAboutRuntimeErrors => originalConfigurationData.Notifications.NotifyOwnersAboutRuntimeErrors;
        internal bool NotifyOwnersAboutCriticalErrors => originalConfigurationData.Notifications.NotifyOwnersAboutCriticalErrors;

        public ConfigurationManager(ILogger<ConfigurationManager> logger, ConfigurationData configurationData)
        {
            this.logger = logger;
            this.originalConfigurationData = configurationData;
            this.changedConfigurationData = GetDeepCopy(configurationData);

            SetCensorToConfigurationData(this.originalConfigurationData, false);
            SetCensorToConfigurationData(this.changedConfigurationData, true);
        }

        internal string GetSerializedConfigurationData()
           => JsonSerializer.Serialize(this.changedConfigurationData, jsonSerializerOptions);
        
        private ConfigurationData GetDeepCopy(ConfigurationData configurationData)
        {
            return JsonSerializer.Deserialize<ConfigurationData>(JsonSerializer.Serialize(configurationData))
                    ?? throw new InvalidOperationException("Десериализация configurationData вернула null");
        }

        private void SetCensorToConfigurationData(ConfigurationData configurationData, bool isNeedCensorOwnersChatIDs)
        {
            SetCensorToDBSettings(configurationData.DB);
            SetCensorToBotSettings(configurationData.Bot, isNeedCensorOwnersChatIDs);
        }

        private void SetCensorToDBSettings(DbSettings dbSettings)
        {
            dbSettings.UserName = "******";
            dbSettings.Password = "******";
        }

        private void SetCensorToBotSettings(BotSettings botSettings, bool isNeedCensorOwnersChatIDs)
        {
            botSettings.Token = botSettings.Token.GetValueWithCensor(3);

            if (isNeedCensorOwnersChatIDs)
                botSettings.OwnersChatIDs = botSettings.OwnersChatIDs.Where(x => !string.IsNullOrWhiteSpace(x))
                                                                     .Select(x => x.GetValueWithCensor(3))
                                                                     .ToArray();
        }
    }
}