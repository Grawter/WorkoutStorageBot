using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using WorkoutStorageBot.Application.Configuration;
using WorkoutStorageBot.BusinessLogic.Context.Global.LimitsKeeper;

namespace WorkoutStorageBot.UnitTests.BusinessLogic.Context.Global
{
    public class LimitsKeeperTests
    {
        private readonly Mock<ILogger<ConfigurationManager>> configurationManagerLoggerMock;
        private readonly ConfigurationManager configurationManager;
        private readonly ILimitsKeeper limitsKeeper;

        public LimitsKeeperTests()
        {
            configurationManagerLoggerMock = new();

            ConfigurationData configurationData = new ConfigurationData() { DB = new DbSettings() { Database = "test" }, Bot = new BotSettings() { IsNeedLimits = true, Token = "" } };
            configurationManager = new ConfigurationManager(configurationManagerLoggerMock.Object, configurationData);

            limitsKeeper = new DictionaryLimitsKeeper(configurationManager);
        }

        [Fact]
        public void ChangeIsNeedLimits_ShouldChangeIsNeedLimitsOnConfigurationManager()
        {
            // Arrange
            bool initialIsNeedLimits = limitsKeeper.IsNeedLimits;
            bool expectedIsNeedLimits = !initialIsNeedLimits;

            // Act
            limitsKeeper.IsNeedLimits = expectedIsNeedLimits;

            // Assert
            configurationManager.IsNeedLimits.Should().Be(expectedIsNeedLimits);

            configurationManagerLoggerMock.Verify(x => x.Log(LogLevel.Warning,
                                                             It.IsAny<EventId>(),
                                                             It.Is<It.IsAnyType>((state, type) => state != null && state.ToString() == $"Глобальный режим использования лимитов переключён в: {expectedIsNeedLimits}"),
                                                             It.IsAny<Exception>(),
                                                             It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                                                  Times.Once);
        }

        [Fact]
        public async Task SetUserTimeLimit_WithOffIsNeedLimits_ShouldNotSetUserTimeLimit()
        {
            // Arrange 
            limitsKeeper.IsNeedLimits = false;

            // Act
            await limitsKeeper.SetUserTimeLimit(1, "testLimit", TimeSpan.FromHours(1), TestContext.Current.CancellationToken);

            bool hasBlockByTimeLimit = await limitsKeeper.HasBlockByTimeLimit(1, "testLimit", TestContext.Current.CancellationToken);
            DateTime? userTimeLimit = await limitsKeeper.GetUserTimeLimit(1, "testLimit", TestContext.Current.CancellationToken);

            // Assert
            hasBlockByTimeLimit.Should().BeFalse();
            userTimeLimit.Should().BeNull();
        }

        [Fact]
        public async Task SetUserTimeLimit_WithOnIsNeedLimits_ShouldSetUserTimeLimit()
        {
            // Arrange
            DateTime beforeSet = DateTime.UtcNow;

            // Act
            await limitsKeeper.SetUserTimeLimit(1, "testLimit", TimeSpan.FromHours(1), TestContext.Current.CancellationToken);

            DateTime afterSet = DateTime.UtcNow;

            bool hasBlockByTimeLimit = await limitsKeeper.HasBlockByTimeLimit(1, "testLimit", TestContext.Current.CancellationToken);
            DateTime? userTimeLimit = await limitsKeeper.GetUserTimeLimit(1, "testLimit", TestContext.Current.CancellationToken);

            // Assert
            hasBlockByTimeLimit.Should().BeTrue();
            userTimeLimit.Should().NotBeNull();
            userTimeLimit.Value.Should().BeOnOrAfter(beforeSet.AddHours(1)).And.BeOnOrBefore(afterSet.AddHours(1));
        }

        [Fact]
        public async Task SetUserTimeLimit_WithOnIsNeedLimits_ShouldUpdateUserTimeLimit()
        {
            // Arrange 
            await limitsKeeper.SetUserTimeLimit(1, "testLimit", TimeSpan.FromHours(1), TestContext.Current.CancellationToken);

            DateTime beforeSet = DateTime.UtcNow;

            // Act
            await limitsKeeper.SetUserTimeLimit(1, "testLimit", TimeSpan.FromHours(2), TestContext.Current.CancellationToken);

            DateTime afterSet = DateTime.UtcNow;

            bool hasBlockByTimeLimit = await limitsKeeper.HasBlockByTimeLimit(1, "testLimit", TestContext.Current.CancellationToken);
            DateTime? userTimeLimit = await limitsKeeper.GetUserTimeLimit(1, "testLimit", TestContext.Current.CancellationToken);

            // Assert
            hasBlockByTimeLimit.Should().BeTrue();
            userTimeLimit.Should().NotBeNull();
            userTimeLimit.Value.Should().BeOnOrAfter(beforeSet.AddHours(2)).And.BeOnOrBefore(afterSet.AddHours(2));
        }

        [Fact]
        public async Task GetUserTimeLimit_WithExpiredLimit_ShouldReturnNull()
        {
            // Arrange
            await limitsKeeper.SetUserTimeLimit(1, "testLimit", TimeSpan.FromMilliseconds(50), TestContext.Current.CancellationToken);

            // Act
            await Task.Delay(200, TestContext.Current.CancellationToken);

            bool hasBlockByTimeLimit = await limitsKeeper.HasBlockByTimeLimit(1, "testLimit", TestContext.Current.CancellationToken);
            DateTime? userTimeLimit = await limitsKeeper.GetUserTimeLimit(1, "testLimit", TestContext.Current.CancellationToken);

            // Assert
            hasBlockByTimeLimit.Should().BeFalse();
            userTimeLimit.Should().BeNull();
        }

        [Fact]
        public async Task HasBlockByTimeLimit_WithoutUserTimeLimit_ShouldReturnFalse()
        {
            // Arrange && Act
            bool hasBlockByTimeLimit = await limitsKeeper.HasBlockByTimeLimit(1, "testLimit", TestContext.Current.CancellationToken);
            DateTime? userTimeLimit = await limitsKeeper.GetUserTimeLimit(1, "testLimit", TestContext.Current.CancellationToken);

            // Assert
            hasBlockByTimeLimit.Should().BeFalse();
            userTimeLimit.Should().BeNull();
        }

        [Fact]
        public async Task SetUserTimeLimit_ShouldNotSetOtherLimitName()
        {
            // Arrange && Act
            await limitsKeeper.SetUserTimeLimit(1, "testLimit1", TimeSpan.FromHours(1), TestContext.Current.CancellationToken);

            bool hasBlockByTimeLimit1 = await limitsKeeper.HasBlockByTimeLimit(1, "testLimit1", TestContext.Current.CancellationToken);
            bool hasBlockByTimeLimit2 = await limitsKeeper.HasBlockByTimeLimit(1, "testLimit2", TestContext.Current.CancellationToken);
            DateTime? userTimeLimit2 = await limitsKeeper.GetUserTimeLimit(1, "testLimit2", TestContext.Current.CancellationToken);

            // Assert
            hasBlockByTimeLimit1.Should().BeTrue();
            hasBlockByTimeLimit2.Should().BeFalse();
            userTimeLimit2.Should().BeNull();
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task SetUserTimeLimit_WithNonPositiveDuration_ShouldThrowArgumentOutOfRangeException(int seconds)
        {
            // Arrange
            Func<Task> act = async () => await limitsKeeper.SetUserTimeLimit(1, "testLimit", TimeSpan.FromSeconds(seconds), TestContext.Current.CancellationToken);

            // Act && Assert
            await act.Should().ThrowAsync<ArgumentOutOfRangeException>();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task SetUserTimeLimit_WithInvalidLimitName_ShouldThrowArgumentException(string? limitName)
        {
            // Arrange
            Func<Task> act = async () => await limitsKeeper.SetUserTimeLimit(1, limitName!, TimeSpan.FromHours(1), TestContext.Current.CancellationToken);

            // Act && Assert
            await act.Should().ThrowAsync<ArgumentException>();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task GetUserTimeLimit_WithInvalidLimitName_ShouldThrowArgumentException(string? limitName)
        {
            // Arrange
            Func<Task> act = async () => await limitsKeeper.GetUserTimeLimit(1, limitName!, TestContext.Current.CancellationToken);

            // Act && Assert
            await act.Should().ThrowAsync<ArgumentException>();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task HasBlockByTimeLimit_WithInvalidLimitName_ShouldThrowArgumentException(string? limitName)
        {
            // Arrange
            Func<Task> act = async () => await limitsKeeper.HasBlockByTimeLimit(1, limitName!, TestContext.Current.CancellationToken);

            // Act && Assert
            await act.Should().ThrowAsync<ArgumentException>();
        }

        [Fact]
        public async Task ChangeIsNeedLimits_WithExistingUserTimeLimit_ShouldHideLimitAndReturnItAfterEnable()
        {
            // Arrange 
            await limitsKeeper.SetUserTimeLimit(1, "testLimit", TimeSpan.FromHours(1), TestContext.Current.CancellationToken);

            // Act
            limitsKeeper.IsNeedLimits = false;

            bool hasBlockByTimeLimitWithOffLimits = await limitsKeeper.HasBlockByTimeLimit(1, "testLimit", TestContext.Current.CancellationToken);
            DateTime? userTimeLimitWithOffLimits = await limitsKeeper.GetUserTimeLimit(1, "testLimit", TestContext.Current.CancellationToken);

            limitsKeeper.IsNeedLimits = true;

            bool hasBlockByTimeLimitWithOnLimits = await limitsKeeper.HasBlockByTimeLimit(1, "testLimit", TestContext.Current.CancellationToken);
            DateTime? userTimeLimitWithOnLimits = await limitsKeeper.GetUserTimeLimit(1, "testLimit", TestContext.Current.CancellationToken);

            // Assert
            hasBlockByTimeLimitWithOffLimits.Should().BeFalse();
            userTimeLimitWithOffLimits.Should().BeNull();

            hasBlockByTimeLimitWithOnLimits.Should().BeTrue();
            userTimeLimitWithOnLimits.Should().NotBeNull();
        }

        [Fact]
        public async Task RemoveAllUserLimits_ShouldRemoveAllUserLimits()
        {
            // Arrange 
            await limitsKeeper.SetUserTimeLimit(1, "testLimit1", TimeSpan.FromHours(1), TestContext.Current.CancellationToken);
            await limitsKeeper.SetUserTimeLimit(1, "testLimit2", TimeSpan.FromHours(2), TestContext.Current.CancellationToken);

            // Act
            await limitsKeeper.RemoveAllUserLimits(1, TestContext.Current.CancellationToken);

            bool hasBlockByTimeLimit1 = await limitsKeeper.HasBlockByTimeLimit(1, "testLimit1", TestContext.Current.CancellationToken);
            DateTime? userTimeLimit1 = await limitsKeeper.GetUserTimeLimit(1, "testLimit1", TestContext.Current.CancellationToken);

            bool hasBlockByTimeLimit2 = await limitsKeeper.HasBlockByTimeLimit(1, "testLimit2", TestContext.Current.CancellationToken);
            DateTime? userTimeLimit2 = await limitsKeeper.GetUserTimeLimit(1, "testLimit2", TestContext.Current.CancellationToken);

            // Assert
            hasBlockByTimeLimit1.Should().BeFalse();
            userTimeLimit1.Should().BeNull();

            hasBlockByTimeLimit2.Should().BeFalse();
            userTimeLimit2.Should().BeNull();
        }

        [Fact]
        public async Task RemoveAllUserLimits_ShouldNotTouchOtherUsers()
        {
            // Arrange
            await limitsKeeper.SetUserTimeLimit(1, "Export", TimeSpan.FromHours(1), TestContext.Current.CancellationToken);
            await limitsKeeper.SetUserTimeLimit(2, "Export", TimeSpan.FromHours(1), TestContext.Current.CancellationToken);

            // Act
            await limitsKeeper.RemoveAllUserLimits(1, TestContext.Current.CancellationToken);

            bool hasBlockByTimeLimit1 = await limitsKeeper.HasBlockByTimeLimit(1, "Export", TestContext.Current.CancellationToken);
            bool hasBlockByTimeLimit2 = await limitsKeeper.HasBlockByTimeLimit(2, "Export", TestContext.Current.CancellationToken);

            // Assert
            hasBlockByTimeLimit1.Should().BeFalse();
            hasBlockByTimeLimit2.Should().BeTrue();
        }

        [Fact]
        public async Task RemoveAllUserLimits_WithOffIsNeedLimits_ShouldRemoveAllUserLimits()
        {
            // Arrange 
            await limitsKeeper.SetUserTimeLimit(1, "testLimit", TimeSpan.FromHours(1), TestContext.Current.CancellationToken);

            limitsKeeper.IsNeedLimits = false;

            // Act
            await limitsKeeper.RemoveAllUserLimits(1, TestContext.Current.CancellationToken);

            limitsKeeper.IsNeedLimits = true;

            bool hasBlockByTimeLimit = await limitsKeeper.HasBlockByTimeLimit(1, "testLimit", TestContext.Current.CancellationToken);
            DateTime? userTimeLimit = await limitsKeeper.GetUserTimeLimit(1, "testLimit", TestContext.Current.CancellationToken);

            // Assert
            hasBlockByTimeLimit.Should().BeFalse();
            userTimeLimit.Should().BeNull();
        }

        [Fact]
        public async Task HasSomeTimeLimitsByUser_WithUserTimeLimit_ShouldReturnTrue()
        {
            // Arrange
            await limitsKeeper.SetUserTimeLimit(1, "testLimit", TimeSpan.FromHours(1), TestContext.Current.CancellationToken);

            // Act
            bool hasSomeLimits = await limitsKeeper.HasSomeTimeLimitsByUser(1, TestContext.Current.CancellationToken);

            // Assert
            hasSomeLimits.Should().BeTrue();
        }

        [Fact]
        public async Task HasSomeTimeLimitsByUser_WithoutUserTimeLimits_ShouldReturnFalse()
        {
            // Arrange && Act
            bool hasSomeLimits = await limitsKeeper.HasSomeTimeLimitsByUser(1, TestContext.Current.CancellationToken);

            // Assert
            hasSomeLimits.Should().BeFalse();
        }

        [Fact]
        public async Task HasSomeTimeLimitsByUser_WithOtherUserTimeLimits_ShouldReturnFalse()
        {
            // Arrange
            await limitsKeeper.SetUserTimeLimit(2, "testLimit", TimeSpan.FromHours(1), TestContext.Current.CancellationToken);

            // Act
            bool hasSomeLimits = await limitsKeeper.HasSomeTimeLimitsByUser(1, TestContext.Current.CancellationToken);

            // Assert
            hasSomeLimits.Should().BeFalse();
        }

        [Fact]
        public async Task HasSomeTimeLimitsByUser_WithExpiredUserTimeLimit_ShouldReturnFalse()
        {
            // Arrange
            await limitsKeeper.SetUserTimeLimit(1, "testLimit", TimeSpan.FromMilliseconds(50), TestContext.Current.CancellationToken);

            // Act
            await Task.Delay(200, TestContext.Current.CancellationToken);

            bool hasSomeLimits = await limitsKeeper.HasSomeTimeLimitsByUser(1, TestContext.Current.CancellationToken);

            // Assert
            hasSomeLimits.Should().BeFalse();
        }

        [Fact]
        public async Task HasSomeTimeLimitsByUser_WithExpiredAndActiveUserTimeLimits_ShouldReturnTrue()
        {
            // Arrange
            await limitsKeeper.SetUserTimeLimit(1, "testLimit1", TimeSpan.FromMilliseconds(50), TestContext.Current.CancellationToken);
            await limitsKeeper.SetUserTimeLimit(1, "testLimit2", TimeSpan.FromHours(1), TestContext.Current.CancellationToken);

            // Act
            await Task.Delay(200, TestContext.Current.CancellationToken);

            bool hasSomeLimits = await limitsKeeper.HasSomeTimeLimitsByUser(1, TestContext.Current.CancellationToken);

            // Assert
            hasSomeLimits.Should().BeTrue();
        }

        [Fact]
        public async Task HasSomeTimeLimitsByUser_WithOffIsNeedLimits_ShouldReturnFalse()
        {
            // Arrange
            await limitsKeeper.SetUserTimeLimit(1, "testLimit", TimeSpan.FromHours(1), TestContext.Current.CancellationToken);

            limitsKeeper.IsNeedLimits = false;

            // Act
            bool hasSomeLimits = await limitsKeeper.HasSomeTimeLimitsByUser(1, TestContext.Current.CancellationToken);

            // Assert
            hasSomeLimits.Should().BeFalse();
        }

        [Fact]
        public async Task HasSomeTimeLimitsByUser_AfterRemoveAllUserLimits_ShouldReturnFalse()
        {
            // Arrange
            await limitsKeeper.SetUserTimeLimit(1, "testLimit1", TimeSpan.FromHours(1), TestContext.Current.CancellationToken);
            await limitsKeeper.SetUserTimeLimit(1, "testLimit2", TimeSpan.FromHours(2), TestContext.Current.CancellationToken);

            // Act
            await limitsKeeper.RemoveAllUserLimits(1, TestContext.Current.CancellationToken);

            bool hasSomeLimits = await limitsKeeper.HasSomeTimeLimitsByUser(1, TestContext.Current.CancellationToken);

            // Assert
            hasSomeLimits.Should().BeFalse();
        }
    }
}