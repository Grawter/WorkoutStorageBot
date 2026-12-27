using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using System.Text.Json;
using WorkoutStorageBot.Application.Configuration;
using WorkoutStorageBot.BusinessLogic.Extensions;
using WorkoutStorageBot.Core.Extensions;

namespace WorkoutStorageBot.UnitTests.Application.Configuration
{
    public class ConfigurationManagerTests
    {
        private readonly Mock<ILogger<ConfigurationManager>> configurationManagerLoggerMock;
        private readonly ConfigurationManager configurationManager;

        public ConfigurationManagerTests()
        {
            ConfigurationData configurationData = new ConfigurationData()
            {
                Bot = new BotSettings()
                {
                    WhiteListIsEnable = false,
                    OwnersChatIDs = ["1", "2"],
                    Token = "123",
                },
                DB = new DbSettings()
                {
                    ConnectionString = "data source=Database",
                }
            };

            configurationManagerLoggerMock = new();
            configurationManager = new ConfigurationManager(configurationManagerLoggerMock.Object, configurationData);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task GetSerializedConfigurationData_WithTemplateAppSettings_ShouldCreateSerializedSafeConfigurationData(bool isCurrentConfiguration)
        {
            // Arrange
            string pathToTemplateAppSettings = "./Application/Settings/TemplateAppSettings.json";
            ConfigurationData templateConfigurationData = ConfigurationReader.GetConfiguration(pathToTemplateAppSettings);

            string rawToken = templateConfigurationData.Bot.Token;
            string[] rawOwnersChatIDs = templateConfigurationData.Bot.OwnersChatIDs.ToArray();

            ConfigurationManager configurationManager = new ConfigurationManager(configurationManagerLoggerMock.Object, templateConfigurationData);

            // Act
            string serializedConfigurationData = isCurrentConfiguration
                ? await configurationManager.GetSerializedCurrentConfigurationData(TestContext.Current.CancellationToken)
                : configurationManager.GetSerializedStartedConfigurationData();

            serializedConfigurationData = serializedConfigurationData.RemoveTags();

            // Assert
            if (templateConfigurationData.DB.Provider == DbProvider.PostgreSql)
            {
                serializedConfigurationData.Should().Contain("\"UserName\": \"******\"");
                serializedConfigurationData.Should().Contain("\"Password\": \"******\"");
            }

            serializedConfigurationData.Should().Contain("data source=");
            serializedConfigurationData.Should().Contain("test.db");

            serializedConfigurationData.Should().NotContain(rawToken);

            foreach (string ownerChatID in rawOwnersChatIDs)
            {
                serializedConfigurationData.Should().NotContain(ownerChatID);
            }

            serializedConfigurationData.Should().NotContainAll(["<", ">"]);
        }

        [Fact]
        public async Task GetSerializedConfigurationData_AfterChangeFlags_ShouldKeepConfigValuesInStartedAndShowNewValuesInCurrent()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            bool initialWhiteListIsEnable = await configurationManager.GetWhiteListIsEnable(cancellationToken);
            bool initialIsNeedLimits = await configurationManager.GetIsNeedLimits(cancellationToken);

            // Act
            await configurationManager.SetWhiteListIsEnable(!initialWhiteListIsEnable, cancellationToken);
            await configurationManager.SetIsNeedLimits(!initialIsNeedLimits, cancellationToken);

            string serializedStartedConfigurationData = configurationManager.GetSerializedStartedConfigurationData();
            string serializedCurrentConfigurationData = await configurationManager.GetSerializedCurrentConfigurationData(cancellationToken);

            ConfigurationData startedConfigurationData = JsonSerializer.Deserialize<ConfigurationData>(serializedStartedConfigurationData).ThrowIfNull();
            ConfigurationData currentConfigurationData = JsonSerializer.Deserialize<ConfigurationData>(serializedCurrentConfigurationData).ThrowIfNull();

            // Assert
            startedConfigurationData.Bot.WhiteListIsEnable.Should().Be(initialWhiteListIsEnable);
            startedConfigurationData.Bot.IsNeedLimits.Should().Be(initialIsNeedLimits);
            currentConfigurationData.Bot.WhiteListIsEnable.Should().Be(!initialWhiteListIsEnable);
            currentConfigurationData.Bot.IsNeedLimits.Should().Be(!initialIsNeedLimits);
        }

        [Fact]
        public async Task OwnersChatIDs_ShouldStayRawForNotificationsAndBeMaskedInSerializedConfigurationData()
        {
            // Arrange & Act
            string serializedConfigurationData = await configurationManager.GetSerializedCurrentConfigurationData(TestContext.Current.CancellationToken);
            ConfigurationData serializedConfigurationDataModel = JsonSerializer.Deserialize<ConfigurationData>(serializedConfigurationData).ThrowIfNull();

            // Assert
            // Сырые ID нужны для рассылки владельцам, в отображении они замаскированы
            configurationManager.OwnersChatIDs.Should().BeEquivalentTo(new[] { "1", "2" });
            serializedConfigurationDataModel.Bot.OwnersChatIDs.Should().OnlyContain(x => x == "******");
        }

        [Fact]
        public async Task GetSerializedConfigurationData_WithPostgreSqlAndRedisSecrets_ShouldCensorOnlySecrets()
        {
            // Arrange
            ConfigurationData configurationData = new ConfigurationData()
            {
                App = new AppSettings() { Mode = AppMode.Distributed },
                DB = new DbSettings()
                {
                    Provider = DbProvider.PostgreSql,
                    ConnectionString = "Host=pg-prod-1;Port=5432;Database=workout;Username=botUser;Password=dbSecret",
                },
                Bot = new BotSettings() { Token = "123" },
                Redis = new RedisSettings()
                {
                    ConnectionString = "redis-prod-1:6379,password=redisSecret,user=redisUser",
                },
            };

            // Мультиплексор не передаём: цензура строк выполняется независимо от наличия подключения,
            // а GetSerializedCurrentConfigurationData без мультиплексора берёт флаги из локальной копии
            ConfigurationManager configurationManager = new ConfigurationManager(configurationManagerLoggerMock.Object, configurationData);

            // Act
            string serializedStartedConfigurationData = configurationManager.GetSerializedStartedConfigurationData();
            string serializedCurrentConfigurationData = await configurationManager.GetSerializedCurrentConfigurationData(TestContext.Current.CancellationToken);

            // Assert
            foreach (string serializedConfigurationData in new[] { serializedStartedConfigurationData, serializedCurrentConfigurationData })
            {
                // Инфраструктурные параметры видны — по ним проверяем, к тому ли серверу подключились
                serializedConfigurationData.Should().Contain("host=pg-prod-1");
                serializedConfigurationData.Should().Contain("database=workout");
                serializedConfigurationData.Should().Contain("redis-prod-1:6379");

                // Секреты наружу не отдаём
                serializedConfigurationData.Should().NotContain("dbSecret");
                serializedConfigurationData.Should().NotContain("botUser");
                serializedConfigurationData.Should().NotContain("redisSecret");
                serializedConfigurationData.Should().NotContain("redisUser");
            }
        }

        [Fact]
        public async Task ChangeWhiteListMode_ShouldChangeWhiteListModeAndWriteWarningLog()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            bool currentWhiteListMode = await configurationManager.GetWhiteListIsEnable(cancellationToken);

            // Act
            await configurationManager.SetWhiteListIsEnable(!currentWhiteListMode, cancellationToken);

            // Assert
            (await configurationManager.GetWhiteListIsEnable(cancellationToken)).Should().Be(!currentWhiteListMode);

            configurationManagerLoggerMock.Verify(x => x.Log(LogLevel.Warning,
                                                             It.IsAny<EventId>(),
                                                             It.IsAny<It.IsAnyType>(),
                                                             It.IsAny<Exception>(),
                                                             It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
        }

        [Fact]
        public async Task ChangeIsNeedLimits_ShouldChangeIsNeedLimitsAndWriteWarningLog()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            bool currentIsNeedLimits = await configurationManager.GetIsNeedLimits(cancellationToken);

            // Act
            await configurationManager.SetIsNeedLimits(!currentIsNeedLimits, cancellationToken);

            // Assert
            (await configurationManager.GetIsNeedLimits(cancellationToken)).Should().Be(!currentIsNeedLimits);
            configurationManagerLoggerMock.Verify(x => x.Log(LogLevel.Warning,
                                                             It.IsAny<EventId>(),
                                                             It.IsAny<It.IsAnyType>(),
                                                             It.IsAny<Exception>(),
                                                             It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
        }
    }
}