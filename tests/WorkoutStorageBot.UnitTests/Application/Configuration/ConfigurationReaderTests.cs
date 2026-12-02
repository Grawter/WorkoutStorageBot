using FluentAssertions;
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
            templateConfigurationData.DB.EnsureCreated.Should().BeFalse();
            templateConfigurationData.DB.Server.Should().BeEmpty();
            templateConfigurationData.DB.Database.Should().Be("data/test.db");
            templateConfigurationData.DB.UserName.Should().BeEmpty();
            templateConfigurationData.DB.Password.Should().BeEmpty();

            templateConfigurationData.Bot.Token.Should().Be("<Your telegram bot token>");
            templateConfigurationData.Bot.WhiteListIsEnable.Should().BeFalse();
            templateConfigurationData.Bot.OwnersChatIDs.Single().Should().Be("000000000");
            templateConfigurationData.Bot.IsNeedCacheContext.Should().BeTrue();
            templateConfigurationData.Bot.WhiteListIsEnable.Should().BeFalse();
            templateConfigurationData.Bot.IsSupportOnlyKnownTypes.Should().BeTrue();

            templateConfigurationData.Notifications.NotifyOwnersAboutCriticalErrors.Should().BeTrue();
            templateConfigurationData.Notifications.NotifyOwnersAboutRuntimeErrors.Should().BeTrue();

            templateConfigurationData.AboutBotText.Should().Be("Some information about <b>bot</b>");
        }
    }
}