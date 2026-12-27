using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using WorkoutStorageBot.Application.Configuration;
using WorkoutStorageBot.BusinessLogic.Context.Global.LimitsKeeper;

namespace WorkoutStorageBot.UnitTests.BusinessLogic.Context.Global.LimitsKeeper
{
    public class MemoryCacheLimitsKeeperTests : IDisposable
    {
        private readonly TimeProvider timeProvider = TimeProvider.System;
        private readonly Mock<ILogger<ConfigurationManager>> configurationManagerLoggerMock;
        private readonly ConfigurationManager configurationManager;
        private readonly ILimitsKeeper limitsKeeper;

        public MemoryCacheLimitsKeeperTests()
        {
            configurationManagerLoggerMock = new();

            ConfigurationData configurationData = new ConfigurationData() 
            { 
                DB = new DbSettings() { ConnectionString = "data source=Database" }, 
                Bot = new BotSettings() { IsNeedLimits = true, Token = "" } 
            };

            configurationManager = new ConfigurationManager(configurationManagerLoggerMock.Object, configurationData);

            limitsKeeper = new MemoryCacheLimitsKeeper(configurationManager, timeProvider);
        }

        [Fact]
        public async Task ChangeIsNeedLimits_ShouldChangeIsNeedLimitsOnConfigurationManager()
        {
            // Arrange
            bool initialIsNeedLimits = await limitsKeeper.GetIsNeedLimits(TestContext.Current.CancellationToken);
            bool expectedIsNeedLimits = !initialIsNeedLimits;

            // Act
            await limitsKeeper.SetIsNeedLimits(expectedIsNeedLimits, TestContext.Current.CancellationToken);

            // Assert
            bool isNeedLimits = await configurationManager.GetIsNeedLimits(TestContext.Current.CancellationToken);
            isNeedLimits.Should().Be(expectedIsNeedLimits);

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
            await limitsKeeper.SetIsNeedLimits(false, TestContext.Current.CancellationToken);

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
            await limitsKeeper.SetIsNeedLimits(false, TestContext.Current.CancellationToken);

            bool hasBlockByTimeLimitWithOffLimits = await limitsKeeper.HasBlockByTimeLimit(1, "testLimit", TestContext.Current.CancellationToken);
            DateTime? userTimeLimitWithOffLimits = await limitsKeeper.GetUserTimeLimit(1, "testLimit", TestContext.Current.CancellationToken);

            await limitsKeeper.SetIsNeedLimits(true, TestContext.Current.CancellationToken);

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

            await limitsKeeper.SetIsNeedLimits(false, TestContext.Current.CancellationToken);

            // Act
            await limitsKeeper.RemoveAllUserLimits(1, TestContext.Current.CancellationToken);

            await limitsKeeper.SetIsNeedLimits(true, TestContext.Current.CancellationToken);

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

            await limitsKeeper.SetIsNeedLimits(false, TestContext.Current.CancellationToken);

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

        [Fact]
        public async Task IsUserTimeLimitsDisabled_WithoutDisabledUser_ShouldReturnFalse()
        {
            // Arrange && Act
            bool isUserTimeLimitsDisabled = await limitsKeeper.IsUserTimeLimitsDisabled(1, TestContext.Current.CancellationToken);

            // Assert
            isUserTimeLimitsDisabled.Should().BeFalse();
        }

        [Fact]
        public async Task SetUserTimeLimitsDisabled_WithTrue_ShouldDisableTimeLimitsForUser()
        {
            // Arrange && Act
            await limitsKeeper.SetUserTimeLimitsDisabled(1, true, TestContext.Current.CancellationToken);

            bool isUserTimeLimitsDisabled = await limitsKeeper.IsUserTimeLimitsDisabled(1, TestContext.Current.CancellationToken);

            // Assert
            isUserTimeLimitsDisabled.Should().BeTrue();
        }

        [Fact]
        public async Task SetUserTimeLimitsDisabled_WithFalse_ShouldEnableTimeLimitsForUser()
        {
            // Arrange
            await limitsKeeper.SetUserTimeLimitsDisabled(1, true, TestContext.Current.CancellationToken);

            // Act
            await limitsKeeper.SetUserTimeLimitsDisabled(1, false, TestContext.Current.CancellationToken);

            bool isUserTimeLimitsDisabled = await limitsKeeper.IsUserTimeLimitsDisabled(1, TestContext.Current.CancellationToken);

            // Assert
            isUserTimeLimitsDisabled.Should().BeFalse();
        }

        [Fact]
        public async Task SetUserTimeLimitsDisabled_WithRepeatedValues_ShouldBeIdempotent()
        {
            // Arrange && Act
            await limitsKeeper.SetUserTimeLimitsDisabled(1, true, TestContext.Current.CancellationToken);
            await limitsKeeper.SetUserTimeLimitsDisabled(1, true, TestContext.Current.CancellationToken);

            bool isUserTimeLimitsDisabledAfterSetTrue = await limitsKeeper.IsUserTimeLimitsDisabled(1, TestContext.Current.CancellationToken);

            await limitsKeeper.SetUserTimeLimitsDisabled(1, false, TestContext.Current.CancellationToken);
            await limitsKeeper.SetUserTimeLimitsDisabled(1, false, TestContext.Current.CancellationToken);

            bool isUserTimeLimitsDisabledAfterSetFalse = await limitsKeeper.IsUserTimeLimitsDisabled(1, TestContext.Current.CancellationToken);

            // Assert
            isUserTimeLimitsDisabledAfterSetTrue.Should().BeTrue();
            isUserTimeLimitsDisabledAfterSetFalse.Should().BeFalse();
        }

        [Fact]
        public async Task SetUserTimeLimitsDisabled_ShouldNotTouchOtherUsers()
        {
            // Arrange && Act
            await limitsKeeper.SetUserTimeLimitsDisabled(1, true, TestContext.Current.CancellationToken);

            bool isUserTimeLimitsDisabled1 = await limitsKeeper.IsUserTimeLimitsDisabled(1, TestContext.Current.CancellationToken);
            bool isUserTimeLimitsDisabled2 = await limitsKeeper.IsUserTimeLimitsDisabled(2, TestContext.Current.CancellationToken);

            // Assert
            isUserTimeLimitsDisabled1.Should().BeTrue();
            isUserTimeLimitsDisabled2.Should().BeFalse();
        }

        [Fact]
        public async Task SetUserTimeLimitsDisabled_ShouldNotChangeIsNeedLimits()
        {
            // Arrange
            bool initialIsNeedLimits = await limitsKeeper.GetIsNeedLimits(TestContext.Current.CancellationToken);

            // Act
            await limitsKeeper.SetUserTimeLimitsDisabled(1, true, TestContext.Current.CancellationToken);

            // Assert
            bool currentIsNeedLimits = await limitsKeeper.GetIsNeedLimits(TestContext.Current.CancellationToken);

            currentIsNeedLimits.Should().Be(initialIsNeedLimits);
        }

        [Fact]
        public async Task SetUserTimeLimit_WithDisabledUser_ShouldNotSetUserTimeLimit()
        {
            // Arrange
            await limitsKeeper.SetUserTimeLimitsDisabled(1, true, TestContext.Current.CancellationToken);

            // Act
            await limitsKeeper.SetUserTimeLimit(1, "testLimit", TimeSpan.FromHours(1), TestContext.Current.CancellationToken);

            await limitsKeeper.SetUserTimeLimitsDisabled(1, false, TestContext.Current.CancellationToken);

            bool hasBlockByTimeLimit = await limitsKeeper.HasBlockByTimeLimit(1, "testLimit", TestContext.Current.CancellationToken);
            DateTime? userTimeLimit = await limitsKeeper.GetUserTimeLimit(1, "testLimit", TestContext.Current.CancellationToken);

            // Assert
            hasBlockByTimeLimit.Should().BeFalse();
            userTimeLimit.Should().BeNull();
        }

        [Fact]
        public async Task SetUserTimeLimitsDisabled_WithExistingUserTimeLimit_ShouldHideLimitAndReturnItAfterEnable()
        {
            // Arrange 
            await limitsKeeper.SetUserTimeLimit(1, "testLimit", TimeSpan.FromHours(1), TestContext.Current.CancellationToken);

            // Act
            await limitsKeeper.SetUserTimeLimitsDisabled(1, true, TestContext.Current.CancellationToken);

            bool hasBlockByTimeLimitWithDisabledUser = await limitsKeeper.HasBlockByTimeLimit(1, "testLimit", TestContext.Current.CancellationToken);
            DateTime? userTimeLimitWithDisabledUser = await limitsKeeper.GetUserTimeLimit(1, "testLimit", TestContext.Current.CancellationToken);
            bool hasSomeTimeLimitsWithDisabledUser = await limitsKeeper.HasSomeTimeLimitsByUser(1, TestContext.Current.CancellationToken);

            await limitsKeeper.SetUserTimeLimitsDisabled(1, false, TestContext.Current.CancellationToken);

            bool hasBlockByTimeLimitWithEnabledUser = await limitsKeeper.HasBlockByTimeLimit(1, "testLimit", TestContext.Current.CancellationToken);
            DateTime? userTimeLimitWithEnabledUser = await limitsKeeper.GetUserTimeLimit(1, "testLimit", TestContext.Current.CancellationToken);
            bool hasSomeTimeLimitsWithEnabledUser = await limitsKeeper.HasSomeTimeLimitsByUser(1, TestContext.Current.CancellationToken);

            // Assert
            hasBlockByTimeLimitWithDisabledUser.Should().BeFalse();
            userTimeLimitWithDisabledUser.Should().BeNull();
            hasSomeTimeLimitsWithDisabledUser.Should().BeFalse();

            hasBlockByTimeLimitWithEnabledUser.Should().BeTrue();
            userTimeLimitWithEnabledUser.Should().NotBeNull();
            hasSomeTimeLimitsWithEnabledUser.Should().BeTrue();
        }

        [Fact]
        public async Task SetUserTimeLimitsDisabled_WithOffIsNeedLimits_ShouldSetMarker()
        {
            // Arrange 
            await limitsKeeper.SetUserTimeLimit(1, "testLimit", TimeSpan.FromHours(1), TestContext.Current.CancellationToken);

            await limitsKeeper.SetIsNeedLimits(false, TestContext.Current.CancellationToken);

            // Act
            await limitsKeeper.SetUserTimeLimitsDisabled(1, true, TestContext.Current.CancellationToken);

            await limitsKeeper.SetIsNeedLimits(true, TestContext.Current.CancellationToken);

            bool isUserTimeLimitsDisabled = await limitsKeeper.IsUserTimeLimitsDisabled(1, TestContext.Current.CancellationToken);
            bool hasBlockByTimeLimit = await limitsKeeper.HasBlockByTimeLimit(1, "testLimit", TestContext.Current.CancellationToken);

            // Assert
            isUserTimeLimitsDisabled.Should().BeTrue();
            hasBlockByTimeLimit.Should().BeFalse();
        }

        [Fact]
        public async Task IsUserTimeLimitsDisabled_WithOffIsNeedLimits_ShouldReturnFalseForNotDisabledUser()
        {
            // Arrange
            await limitsKeeper.SetIsNeedLimits(false, TestContext.Current.CancellationToken);

            // Act
            bool isUserTimeLimitsDisabled = await limitsKeeper.IsUserTimeLimitsDisabled(1, TestContext.Current.CancellationToken);

            // Assert
            isUserTimeLimitsDisabled.Should().BeFalse();
        }

        [Fact]
        public async Task RemoveAllUserLimits_ShouldRemoveUserTimeLimitsDisabledMarker()
        {
            // Arrange
            await limitsKeeper.SetUserTimeLimitsDisabled(1, true, TestContext.Current.CancellationToken);

            // Act
            await limitsKeeper.RemoveAllUserLimits(1, TestContext.Current.CancellationToken);

            bool isUserTimeLimitsDisabled = await limitsKeeper.IsUserTimeLimitsDisabled(1, TestContext.Current.CancellationToken);

            // Assert
            isUserTimeLimitsDisabled.Should().BeFalse();
        }

        [Fact]
        public async Task RemoveAllUserLimits_WithDisabledUser_ShouldRemoveAllUserLimits()
        {
            // Arrange 
            await limitsKeeper.SetUserTimeLimit(1, "testLimit", TimeSpan.FromHours(1), TestContext.Current.CancellationToken);

            await limitsKeeper.SetUserTimeLimitsDisabled(1, true, TestContext.Current.CancellationToken);

            // Act
            await limitsKeeper.RemoveAllUserLimits(1, TestContext.Current.CancellationToken);

            bool hasBlockByTimeLimit = await limitsKeeper.HasBlockByTimeLimit(1, "testLimit", TestContext.Current.CancellationToken);
            DateTime? userTimeLimit = await limitsKeeper.GetUserTimeLimit(1, "testLimit", TestContext.Current.CancellationToken);
            bool isUserTimeLimitsDisabled = await limitsKeeper.IsUserTimeLimitsDisabled(1, TestContext.Current.CancellationToken);

            // Assert
            hasBlockByTimeLimit.Should().BeFalse();
            userTimeLimit.Should().BeNull();
            isUserTimeLimitsDisabled.Should().BeFalse();
        }

        [Fact]
        public async Task RemoveAllUserLimits_ShouldNotTouchOtherUsersDisabledMarker()
        {
            // Arrange
            await limitsKeeper.SetUserTimeLimitsDisabled(1, true, TestContext.Current.CancellationToken);
            await limitsKeeper.SetUserTimeLimitsDisabled(2, true, TestContext.Current.CancellationToken);

            // Act
            await limitsKeeper.RemoveAllUserLimits(1, TestContext.Current.CancellationToken);

            bool isUserTimeLimitsDisabled1 = await limitsKeeper.IsUserTimeLimitsDisabled(1, TestContext.Current.CancellationToken);
            bool isUserTimeLimitsDisabled2 = await limitsKeeper.IsUserTimeLimitsDisabled(2, TestContext.Current.CancellationToken);

            // Assert
            isUserTimeLimitsDisabled1.Should().BeFalse();
            isUserTimeLimitsDisabled2.Should().BeTrue();
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task SetUserTimeLimit_WithDisabledUserAndNonPositiveDuration_ShouldThrowArgumentOutOfRangeException(int seconds)
        {
            // Arrange
            await limitsKeeper.SetUserTimeLimitsDisabled(1, true, TestContext.Current.CancellationToken);

            Func<Task> act = async () => await limitsKeeper.SetUserTimeLimit(1, "testLimit", TimeSpan.FromSeconds(seconds), TestContext.Current.CancellationToken);

            // Act && Assert
            await act.Should().ThrowAsync<ArgumentOutOfRangeException>();
        }

        [Fact]
        public async Task SetUserTimeLimit_ShouldNotMarkUserAsDisabled()
        {
            // Arrange && Act
            await limitsKeeper.SetUserTimeLimit(1, "testLimit", TimeSpan.FromHours(1), TestContext.Current.CancellationToken);

            bool isUserTimeLimitsDisabled = await limitsKeeper.IsUserTimeLimitsDisabled(1, TestContext.Current.CancellationToken);
            bool hasBlockByTimeLimit = await limitsKeeper.HasBlockByTimeLimit(1, "testLimit", TestContext.Current.CancellationToken);

            // Assert
            // Лимиты и маркер живут в одном MemoryCache: ключ лимита — кортеж (long, string), ключ маркера — long.
            // Они не должны пересекаться.
            isUserTimeLimitsDisabled.Should().BeFalse();
            hasBlockByTimeLimit.Should().BeTrue();
        }

        [Fact]
        public async Task SetUserTimeLimitsDisabled_MarkerShouldNotExpireWithLimit()
        {
            // Arrange
            await limitsKeeper.SetUserTimeLimit(1, "testLimit", TimeSpan.FromMilliseconds(50), TestContext.Current.CancellationToken);
            await limitsKeeper.SetUserTimeLimitsDisabled(1, true, TestContext.Current.CancellationToken);

            // Act
            await Task.Delay(200, TestContext.Current.CancellationToken);

            bool isUserTimeLimitsDisabled = await limitsKeeper.IsUserTimeLimitsDisabled(1, TestContext.Current.CancellationToken);
            bool hasSomeLimits = await limitsKeeper.HasSomeTimeLimitsByUser(1, TestContext.Current.CancellationToken);

            // Assert
            // У маркера нет expiration — иначе лимиты молча включились бы обратно
            isUserTimeLimitsDisabled.Should().BeTrue();
            hasSomeLimits.Should().BeFalse();
        }

        [Fact]
        public async Task RemoveAllUserLimits_WithoutAnyLimits_ShouldNotThrow()
        {
            // Arrange
            Func<Task> act = async () => await limitsKeeper.RemoveAllUserLimits(1, TestContext.Current.CancellationToken);

            // Act && Assert
            await act.Should().NotThrowAsync();
            (await limitsKeeper.HasSomeTimeLimitsByUser(1, TestContext.Current.CancellationToken)).Should().BeFalse();
            (await limitsKeeper.IsUserTimeLimitsDisabled(1, TestContext.Current.CancellationToken)).Should().BeFalse();
        }

        public void Dispose()
        {
            ((IDisposable)limitsKeeper).Dispose();
        }
    }
}