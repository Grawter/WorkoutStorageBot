using FluentAssertions;
using Moq;
using WorkoutStorageBot.Application.Configuration;
using WorkoutStorageBot.BusinessLogic.Extensions;
using Microsoft.Extensions.Logging;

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
                    Database = "Database",
                }
            };

            configurationManagerLoggerMock = new();
            configurationManager = new ConfigurationManager(configurationManagerLoggerMock.Object, configurationData);
        }

        [Fact]
        public void GetSerializedConfigurationData_WithTemplateAppSettings_ShouldCreateSerializedSafeConfigurationData()
        {
            // Arrange
            string pathToTemplateAppSettings = "./Application/Settings/TemplateAppSettings.json";

            ConfigurationData templateConfigurationData = ConfigurationReader.GetConfiguration(pathToTemplateAppSettings);
            ConfigurationManager configurationManager = new ConfigurationManager(configurationManagerLoggerMock.Object, templateConfigurationData);

            // Act
            string serializedConfigurationData = configurationManager.GetSerializedConfigurationData()
                                                                     .RemoveTags();

            // Assert
            // т.к. в шаблоне пустые логин и пароль, проверка реализована через проверку ***, правильная реализация, две строки ниже
            //serializedConfigurationData.Should().NotContain(templateConfigurationData.DB.UserName);
            //serializedConfigurationData.Should().NotContain(templateConfigurationData.DB.Password);
            serializedConfigurationData.Should().Contain("\"UserName\": \"******\"");
            serializedConfigurationData.Should().Contain("\"Password\": \"******\"");

            serializedConfigurationData.Should().NotContain(templateConfigurationData.Bot.Token);

            foreach (string ownerChatID in templateConfigurationData.Bot.OwnersChatIDs)
            {
                serializedConfigurationData.Should().NotContain(ownerChatID);
            }

            serializedConfigurationData.Should().NotContainAll(["<", ">"]);
        }

        [Fact]
        public void ChangeWhiteListMode_ShouldChangeWhiteListModeAndWriteWarningLog()
        {
            // Arrange
            bool currentWhiteListMode = configurationManager.WhiteListIsEnable;

            // Act
            configurationManager.WhiteListIsEnable = !configurationManager.WhiteListIsEnable;

            // Assert
            configurationManager.WhiteListIsEnable.Should().Be(!currentWhiteListMode);

            configurationManagerLoggerMock.Verify(x => x.Log(LogLevel.Warning,
                                                             It.IsAny<EventId>(),
                                                             It.IsAny<It.IsAnyType>(),
                                                             It.IsAny<Exception>(),
                                                             It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                                                             Times.Once);
        }

        
    }
}