using FluentAssertions;
using System.Text;
using WorkoutStorageBot.Application.Configuration;

namespace WorkoutStorageBot.UnitTests.Application.Configuration
{
    public class ConfigurationReaderTests
    {
        [Fact]
        public void GetConfiguration_WithTemplateAppSettings_ShouldSetSpecifiedPropertiesToConfigModel()
        {
            // Arrange
            string pathToTemplateAppSettings = "./Application/Settings/TemplateAppSettings.json";

            // Act
            ConfigurationData templateConfigurationData = ConfigurationReader.GetConfiguration(pathToTemplateAppSettings);

            // Assert
            templateConfigurationData.App.Mode.Should().Be(AppMode.SelfHosted);

            templateConfigurationData.DB.EnsureCreated.Should().BeFalse();
            templateConfigurationData.DB.Provider.Should().Be(DbProvider.Sqlite);
            templateConfigurationData.DB.ConnectionString.Should().Be("Data Source=data/test.db");

            templateConfigurationData.Bot.Token.Should().Be("<Your telegram bot token>");
            templateConfigurationData.Bot.WhiteListIsEnable.Should().BeFalse();
            templateConfigurationData.Bot.OwnersChatIDs.Single().Should().Be("000000000");
            templateConfigurationData.Bot.SlidingExpirationLocalCache.Should().Be(0);
            templateConfigurationData.Bot.IsNeedLimits.Should().BeTrue();
            templateConfigurationData.Bot.WhiteListIsEnable.Should().BeFalse();
            templateConfigurationData.Bot.IsSupportOnlyKnownTypes.Should().BeTrue();

            templateConfigurationData.Notifications.NotifyOwnersAboutCriticalErrors.Should().BeFalse();
            templateConfigurationData.Notifications.NotifyOwnersAboutRuntimeErrors.Should().BeFalse();

            templateConfigurationData.Redis.Should().BeNull();

            templateConfigurationData.AboutBotText.Should().Be("Some information about <b>bot</b>");
        }

        [Fact]
        public void GetConfiguration_WithDistributedModeAndSqliteProvider_ShouldThrowInvalidOperationException()
        {
            // Arrange
            using MemoryStream configStream = CreateConfigStream("Distributed", "Sqlite", "Data Source=data/test.db", "redis:6379");

            // Act
            Action act = () => ConfigurationReader.GetConfiguration(configStream);

            // Assert
            act.Should().Throw<InvalidOperationException>()
                .WithMessage("App.Mode = Distributed допускается только с DB.Provider = PostgreSql");
        }

        [Fact]
        public void GetConfiguration_WithDistributedModeWithoutRedisSection_ShouldThrowInvalidOperationException()
        {
            // Arrange
            using MemoryStream configStream = CreateConfigStream("Distributed", "PostgreSql", "Host=localhost;Database=workout", null);

            // Act
            Action act = () => ConfigurationReader.GetConfiguration(configStream);

            // Assert
            act.Should().Throw<InvalidOperationException>()
                .WithMessage("App.Mode = Distributed требует секцию Redis с заполненным ConnectionString");
        }

        [Fact]
        public void GetConfiguration_WithDistributedModeAndEmptyRedisConnectionString_ShouldThrowInvalidOperationException()
        {
            // Arrange
            using MemoryStream configStream = CreateConfigStream("Distributed", "PostgreSql", "Host=localhost;Database=workout", string.Empty);

            // Act
            Action act = () => ConfigurationReader.GetConfiguration(configStream);

            // Assert
            act.Should().Throw<InvalidOperationException>()
                .WithMessage("Не удалось получить строку подключения к Redis");
        }

        [Fact]
        public void GetConfiguration_WithPostgreSqlProviderWithoutHost_ShouldThrowInvalidOperationException()
        {
            // Arrange
            // SelfHosted + PostgreSql — допустимая комбинация, но Host/Database в строке обязательны
            using MemoryStream configStream = CreateConfigStream("SelfHosted", "PostgreSql", "Database=workout", null);

            // Act
            Action act = () => ConfigurationReader.GetConfiguration(configStream);

            // Assert
            act.Should().Throw<InvalidOperationException>()
                .WithMessage("Для DB.Provider = PostgreSql в строке подключения обязательны Host и Database");
        }

        [Fact]
        public void GetConfiguration_WithBrokenDbConnectionString_ShouldThrowInvalidOperationException()
        {
            // Arrange
            using MemoryStream configStream = CreateConfigStream("SelfHosted", "Sqlite", "broken-without-separators", null);

            // Act
            Action act = () => ConfigurationReader.GetConfiguration(configStream);

            // Assert
            act.Should().Throw<InvalidOperationException>()
                .WithMessage("Некорректная строка подключения к БД:*");
        }

        /// <summary>
        /// redisConnectionString == null — секции Redis в конфиге нет;
        /// string.Empty — секция есть, но ConnectionString пустой.
        /// VolumeDirectory намеренно не задаём, чтобы тесты не создавали папки.
        /// </summary>
        private static MemoryStream CreateConfigStream(string appMode,
            string dbProvider,
            string dbConnectionString,
            string? redisConnectionString)
        {
            string template = """
            {
              "App": { "Mode": "%APP_MODE%" },
              "DB": {
                "EnsureCreated": "False",
                "Provider": "%DB_PROVIDER%",
                "ConnectionString": "%DB_CONNECTION_STRING%"
              },
              "Bot": {
                "Token": "1",
                "WhiteListIsEnable": "False",
                "OwnersChatIDs": [ "1" ],
                "SlidingExpirationLocalCache": "0",
                "IsNeedLimits": "True",
                "IsSupportOnlyKnownTypes": "True"
              },
              "Notifications": {
                "NotifyOwnersAboutCriticalErrors": "False",
                "NotifyOwnersAboutRuntimeErrors": "False"
              }%REDIS_SECTION%
            }
            """;

            string redisSection = redisConnectionString == null
                ? string.Empty
                : $",\n  \"Redis\": {{ \"ConnectionString\": \"{redisConnectionString}\", \"Prefix\": \"wsb\", \"ContextTtlHours\": \"6\" }}";

            string json = template
                .Replace("%APP_MODE%", appMode)
                .Replace("%DB_PROVIDER%", dbProvider)
                .Replace("%DB_CONNECTION_STRING%", dbConnectionString)
                .Replace("%REDIS_SECTION%", redisSection);

            return new MemoryStream(Encoding.UTF8.GetBytes(json));
        }
    }
}