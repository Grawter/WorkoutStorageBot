using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using StackExchange.Redis;
using System.Globalization;
using WorkoutStorageBot.Application.Configuration;
using WorkoutStorageBot.BusinessLogic.Context.Global.LimitsKeeper;
using WorkoutStorageBot.TestCommon.Fakes;

namespace WorkoutStorageBot.UnitTests.BusinessLogic.Context.Global.LimitsKeeper
{
    public class RedisLimitsKeeperTests
    {
        private const string KeyPrefix = "wsb";
        private const long UserId = 1;
        private const string LimitName = "Export";

        private static readonly string LimitsKey = $"{KeyPrefix}:limits:{UserId}";
        private static readonly string DisabledKey = $"{KeyPrefix}:limits:{UserId}:disabled";
        private static readonly string IsNeedLimitsFlagKey = $"{KeyPrefix}:flags:IsNeedLimits";

        private readonly FakeRedis fakeRedis;
        private readonly Mock<ILogger<ConfigurationManager>> configurationManagerLoggerMock;
        private readonly ConfigurationManager configurationManager;
        private readonly ILimitsKeeper limitsKeeper;

        public RedisLimitsKeeperTests()
        {
            fakeRedis = new FakeRedis();
            configurationManagerLoggerMock = new();

            ConfigurationData configurationData = new ConfigurationData()
            {
                DB = new DbSettings() { ConnectionString = "Data Source=test" },
                Bot = new BotSettings() { IsNeedLimits = true, Token = "123" },
            };

            // Distributed-путь целиком: глобальный флаг тоже живёт в Redis (тот же фейк)
            configurationManager = new ConfigurationManager(configurationManagerLoggerMock.Object,
                configurationData,
                fakeRedis.Multiplexer,
                KeyPrefix);

            limitsKeeper = new RedisLimitsKeeper(configurationManager, TimeProvider.System, fakeRedis.Multiplexer, KeyPrefix);
        }

        [Fact]
        public void Ctor_WithEmptyKeyPrefix_ShouldThrowArgumentException()
        {
            // Arrange
            Action act = () => new RedisLimitsKeeper(configurationManager, TimeProvider.System, fakeRedis.Multiplexer, "   ");

            // Act && Assert
            act.Should().Throw<ArgumentException>();
        }

        [Fact]
        public void Ctor_WithNullMultiplexer_ShouldThrowArgumentNullException()
        {
            // Arrange
            Action act = () => new RedisLimitsKeeper(configurationManager, TimeProvider.System, null!, KeyPrefix);

            // Act && Assert
            act.Should().Throw<ArgumentNullException>();
        }

        [Fact]
        public async Task SetUserTimeLimit_ShouldWriteHashFieldInUtcAndSetKeyTtl()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            DateTime beforeSet = DateTime.UtcNow;

            // Act
            await limitsKeeper.SetUserTimeLimit(UserId, LimitName, TimeSpan.FromHours(1), cancellationToken);

            // Assert
            DateTime afterSet = DateTime.UtcNow;
            fakeRedis.Hashes.Should().ContainKey(LimitsKey);

            string rawValue = fakeRedis.Hashes[LimitsKey][LimitName];
            DateTime endUtc = DateTime.ParseExact(rawValue, "O", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
            endUtc.Kind.Should().Be(DateTimeKind.Utc);
            endUtc.Should().BeOnOrAfter(beforeSet.AddHours(1)).And.BeOnOrBefore(afterSet.AddHours(1));

            // TTL ключа — страховка от мусора, а не срок лимита: срок обеспечивает ленивая проверка при чтении
            fakeRedis.KeyExpirations[LimitsKey].Should().Be(TimeSpan.FromDays(30));
            fakeRedis.ExpireCalls.Should().ContainSingle(key => key == LimitsKey);
        }

        [Fact]
        public async Task SetUserTimeLimit_WithDurationLongerThanDefaultTtl_ShouldUseDurationAsKeyTtl()
        {
            // Arrange
            TimeSpan duration = TimeSpan.FromDays(40);

            // Act
            await limitsKeeper.SetUserTimeLimit(UserId, LimitName, duration, TestContext.Current.CancellationToken);

            // Assert
            fakeRedis.KeyExpirations[LimitsKey].Should().Be(duration);
        }

        [Fact]
        public async Task SetUserTimeLimit_WithOffIsNeedLimits_ShouldNotWriteAnything()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await limitsKeeper.SetIsNeedLimits(false, cancellationToken);

            // Act
            await limitsKeeper.SetUserTimeLimit(UserId, LimitName, TimeSpan.FromHours(1), cancellationToken);

            // Assert
            fakeRedis.Hashes.Should().BeEmpty();
            fakeRedis.ExpireCalls.Should().BeEmpty();
            (await limitsKeeper.HasBlockByTimeLimit(UserId, LimitName, cancellationToken)).Should().BeFalse();
            (await limitsKeeper.GetUserTimeLimit(UserId, LimitName, cancellationToken)).Should().BeNull();
        }

        [Fact]
        public async Task SetUserTimeLimit_WithDisabledUser_ShouldNotWriteAnything()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await limitsKeeper.SetUserTimeLimitsDisabled(UserId, true, cancellationToken);

            // Act
            await limitsKeeper.SetUserTimeLimit(UserId, LimitName, TimeSpan.FromHours(1), cancellationToken);

            // Assert
            fakeRedis.Hashes.Should().BeEmpty();
            fakeRedis.ExpireCalls.Should().BeEmpty();
        }

        [Fact]
        public async Task GetUserTimeLimit_WithActiveLimit_ShouldReturnEndUtcAndKeepField()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            DateTime endUtc = DateTime.UtcNow.AddHours(2);
            fakeRedis.SeedHashField(LimitsKey, LimitName, endUtc.ToString("O", CultureInfo.InvariantCulture));

            // Act
            DateTime? userTimeLimit = await limitsKeeper.GetUserTimeLimit(UserId, LimitName, cancellationToken);

            // Assert
            userTimeLimit.Should().NotBeNull();
            userTimeLimit!.Value.Should().Be(endUtc);
            userTimeLimit.Value.Kind.Should().Be(DateTimeKind.Utc);
            fakeRedis.Hashes[LimitsKey].Should().ContainKey(LimitName);
        }

        [Fact]
        public async Task GetUserTimeLimit_WithExpiredLimit_ShouldReturnNullAndDeleteField()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            DateTime expiredEndUtc = DateTime.UtcNow.AddMinutes(-1);
            fakeRedis.SeedHashField(LimitsKey, LimitName, expiredEndUtc.ToString("O", CultureInfo.InvariantCulture));

            // Act
            DateTime? userTimeLimit = await limitsKeeper.GetUserTimeLimit(UserId, LimitName, cancellationToken);

            // Assert
            userTimeLimit.Should().BeNull();
            // Ленивая очистка: у полей hash нет TTL, просроченное убираем при чтении
            fakeRedis.Hashes[LimitsKey].Should().NotContainKey(LimitName);
            (await limitsKeeper.HasBlockByTimeLimit(UserId, LimitName, cancellationToken)).Should().BeFalse();
        }

        [Theory]
        [InlineData("not-a-date")]
        [InlineData("2030-01-01T00:00:00.0000000")]
        [InlineData("2030-01-01T00:00:00.0000000+03:00")]
        public async Task GetUserTimeLimit_WithBrokenOrNonUtcValue_ShouldReturnNullAndDeleteField(string rawValue)
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            fakeRedis.SeedHashField(LimitsKey, LimitName, rawValue);

            // Act
            DateTime? userTimeLimit = await limitsKeeper.GetUserTimeLimit(UserId, LimitName, cancellationToken);

            // Assert
            // Контракт хранения времени: только UTC, битое/не-UTC treated как просроченное
            userTimeLimit.Should().BeNull();
            fakeRedis.Hashes[LimitsKey].Should().NotContainKey(LimitName);
        }

        [Fact]
        public async Task HasSomeTimeLimitsByUser_WithExpiredAndActiveLimits_ShouldReturnTrueAndDeleteOnlyExpired()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            fakeRedis.SeedHashField(LimitsKey, "Expired", DateTime.UtcNow.AddMinutes(-1).ToString("O", CultureInfo.InvariantCulture));
            fakeRedis.SeedHashField(LimitsKey, LimitName, DateTime.UtcNow.AddHours(1).ToString("O", CultureInfo.InvariantCulture));

            // Act
            bool hasSomeLimits = await limitsKeeper.HasSomeTimeLimitsByUser(UserId, cancellationToken);

            // Assert
            hasSomeLimits.Should().BeTrue();
            fakeRedis.Hashes[LimitsKey].Should().NotContainKey("Expired");
            fakeRedis.Hashes[LimitsKey].Should().ContainKey(LimitName);
        }

        [Fact]
        public async Task HasSomeTimeLimitsByUser_WithOnlyExpiredLimits_ShouldReturnFalseAndDeleteAllFields()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            fakeRedis.SeedHashField(LimitsKey, "Expired1", DateTime.UtcNow.AddMinutes(-1).ToString("O", CultureInfo.InvariantCulture));
            fakeRedis.SeedHashField(LimitsKey, "Expired2", DateTime.UtcNow.AddHours(-1).ToString("O", CultureInfo.InvariantCulture));

            // Act
            bool hasSomeLimits = await limitsKeeper.HasSomeTimeLimitsByUser(UserId, cancellationToken);

            // Assert
            hasSomeLimits.Should().BeFalse();
            fakeRedis.Hashes[LimitsKey].Should().BeEmpty();
        }

        [Fact]
        public async Task SetUserTimeLimitsDisabled_ShouldWriteMarkerWithoutTtl()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;

            // Act
            await limitsKeeper.SetUserTimeLimitsDisabled(UserId, true, cancellationToken);

            // Assert
            fakeRedis.Strings[DisabledKey].Should().Be("1");
            // Маркер живёт до RemoveAllUserLimits: TTL не ставим, иначе лимиты молча включатся обратно
            fakeRedis.Expirations[DisabledKey].Should().Be(default(Expiration));
            fakeRedis.KeyExpirations.Should().NotContainKey(DisabledKey);
            (await limitsKeeper.IsUserTimeLimitsDisabled(UserId, cancellationToken)).Should().BeTrue();
        }

        [Fact]
        public async Task SetUserTimeLimitsDisabled_WithFalse_ShouldDeleteMarker()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await limitsKeeper.SetUserTimeLimitsDisabled(UserId, true, cancellationToken);

            // Act
            await limitsKeeper.SetUserTimeLimitsDisabled(UserId, false, cancellationToken);

            // Assert
            fakeRedis.Strings.Should().NotContainKey(DisabledKey);
            (await limitsKeeper.IsUserTimeLimitsDisabled(UserId, cancellationToken)).Should().BeFalse();
        }

        [Fact]
        public async Task IsUserTimeLimitsDisabled_WithOffIsNeedLimits_ShouldStillSeeMarker()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await limitsKeeper.SetUserTimeLimitsDisabled(UserId, true, cancellationToken);

            // Act
            await limitsKeeper.SetIsNeedLimits(false, cancellationToken);

            // Assert
            // Маркер не зависит от глобального флага
            (await limitsKeeper.IsUserTimeLimitsDisabled(UserId, cancellationToken)).Should().BeTrue();
        }

        [Fact]
        public async Task RemoveAllUserLimits_ShouldDeleteLimitsAndMarkerEvenWithOffIsNeedLimits()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await limitsKeeper.SetUserTimeLimit(UserId, LimitName, TimeSpan.FromHours(1), cancellationToken);
            await limitsKeeper.SetUserTimeLimitsDisabled(UserId, true, cancellationToken);
            await limitsKeeper.SetIsNeedLimits(false, cancellationToken);

            // Act
            await limitsKeeper.RemoveAllUserLimits(UserId, cancellationToken);

            // Assert
            fakeRedis.Hashes.Should().NotContainKey(LimitsKey);
            fakeRedis.Strings.Should().NotContainKey(DisabledKey);

            await limitsKeeper.SetIsNeedLimits(true, cancellationToken);
            (await limitsKeeper.IsUserTimeLimitsDisabled(UserId, cancellationToken)).Should().BeFalse();
            (await limitsKeeper.HasSomeTimeLimitsByUser(UserId, cancellationToken)).Should().BeFalse();
        }

        [Fact]
        public async Task GlobalFlag_ShouldBeStoredInRedisAndReadFromIt()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            // Локальная копия из конфига = true, но в Redis флаг выключен (например, другим инстансом)
            fakeRedis.SeedString(IsNeedLimitsFlagKey, "0");

            // Act && Assert
            (await limitsKeeper.GetIsNeedLimits(cancellationToken)).Should().BeFalse();

            await limitsKeeper.SetIsNeedLimits(true, cancellationToken);

            fakeRedis.Strings.Should().ContainKey(IsNeedLimitsFlagKey);
            (await limitsKeeper.GetIsNeedLimits(cancellationToken)).Should().BeTrue();
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task SetUserTimeLimit_WithNonPositiveDuration_ShouldThrowArgumentOutOfRangeException(int seconds)
        {
            // Arrange
            Func<Task> act = async () => await limitsKeeper.SetUserTimeLimit(UserId, LimitName, TimeSpan.FromSeconds(seconds), TestContext.Current.CancellationToken);

            // Act && Assert
            await act.Should().ThrowAsync<ArgumentOutOfRangeException>();
            fakeRedis.Hashes.Should().BeEmpty();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task Operations_WithInvalidLimitName_ShouldThrowArgumentException(string? limitName)
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;

            Func<Task>[] actions =
            [
                async () => await limitsKeeper.SetUserTimeLimit(UserId, limitName!, TimeSpan.FromHours(1), cancellationToken),
                async () => await limitsKeeper.GetUserTimeLimit(UserId, limitName!, cancellationToken),
                async () => await limitsKeeper.HasBlockByTimeLimit(UserId, limitName!, cancellationToken),
            ];

            // Act && Assert
            foreach (Func<Task> action in actions)
                await action.Should().ThrowAsync<ArgumentException>();
        }

        [Fact]
        public async Task AllOperations_WithCancelledToken_ShouldThrowOperationCanceledException()
        {
            // Arrange
            using CancellationTokenSource cancellationTokenSource = new CancellationTokenSource();
            cancellationTokenSource.Cancel();
            CancellationToken cancelledToken = cancellationTokenSource.Token;

            Func<Task>[] actions =
            [
                async () => await limitsKeeper.GetIsNeedLimits(cancelledToken),
                async () => await limitsKeeper.SetIsNeedLimits(true, cancelledToken),
                async () => await limitsKeeper.IsUserTimeLimitsDisabled(UserId, cancelledToken),
                async () => await limitsKeeper.SetUserTimeLimitsDisabled(UserId, true, cancelledToken),
                async () => await limitsKeeper.HasSomeTimeLimitsByUser(UserId, cancelledToken),
                async () => await limitsKeeper.HasBlockByTimeLimit(UserId, LimitName, cancelledToken),
                async () => await limitsKeeper.GetUserTimeLimit(UserId, LimitName, cancelledToken),
                async () => await limitsKeeper.SetUserTimeLimit(UserId, LimitName, TimeSpan.FromHours(1), cancelledToken),
                async () => await limitsKeeper.RemoveAllUserLimits(UserId, cancelledToken),
            ];

            // Act && Assert
            foreach (Func<Task> action in actions)
                await action.Should().ThrowAsync<OperationCanceledException>();

            fakeRedis.Hashes.Should().BeEmpty();
            fakeRedis.Strings.Should().BeEmpty();
        }
    }
}