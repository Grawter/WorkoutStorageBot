using FluentAssertions;
using StackExchange.Redis;
using WorkoutStorageBot.BusinessLogic.Context.Global.ContextKeeper;
using WorkoutStorageBot.BusinessLogic.Context.Session;
using WorkoutStorageBot.BusinessLogic.Enums;
using WorkoutStorageBot.Model.DTO.BusinessLogic;
using WorkoutStorageBot.TestCommon.Fakes;
using WorkoutStorageBot.UnitTests.Builders;

namespace WorkoutStorageBot.UnitTests.BusinessLogic.Context.Global.ContextKeeper
{
    public class RedisContextKeeperTests
    {
        private const string KeyPrefix = "wsb";
        private const int SlidingExpirationHours = 6;

        private readonly FakeRedis fakeRedis;
        private readonly IContextKeeper contextKeeper;

        public RedisContextKeeperTests()
        {
            fakeRedis = new FakeRedis();
            contextKeeper = new RedisContextKeeper(fakeRedis.Multiplexer, KeyPrefix, SlidingExpirationHours);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(null)]
        public async Task SetAndGetUserContext_WithNonPositiveOrNullTtl_ShouldStoreWithoutTtl(int? slidingExpirationHours)
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            IContextKeeper keeperWithoutTtl = new RedisContextKeeper(fakeRedis.Multiplexer, KeyPrefix, slidingExpirationHours);
            long userID = 123;
            string expectedKey = $"{KeyPrefix}:ctx:{userID}";

            // Act
            await keeperWithoutTtl.SetUserContext(userID, CreateUserContext(), cancellationToken);
            UserContext? existingContext = await keeperWithoutTtl.GetUserContext(userID, cancellationToken);

            // Assert
            existingContext.Should().NotBeNull();
            fakeRedis.Expirations[expectedKey].Should().Be(default(Expiration));
            fakeRedis.KeyExpirations.Should().NotContainKey(expectedKey);
            fakeRedis.ExpireCalls.Should().BeEmpty();
        }

        [Fact]
        public void Ctor_WithEmptyKeyPrefix_ShouldThrowArgumentException()
        {
            // Arrange
            Action act = () => new RedisContextKeeper(fakeRedis.Multiplexer, "   ", SlidingExpirationHours);

            // Act && Assert
            act.Should().Throw<ArgumentException>();
        }

        [Fact]
        public async Task SetUserContext_ShouldWriteSnapshotWithSlidingTtl()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            UserContext userContext = CreateUserContext();
            long userID = 123;
            string expectedKey = $"{KeyPrefix}:ctx:{userID}";

            // Act
            await contextKeeper.SetUserContext(userID, userContext, cancellationToken);

            // Assert
            fakeRedis.Strings.Should().ContainKey(expectedKey);
            // Expiration не отдаёт TimeSpan обратно — сравниваем с сконструированным значением (Equals переопределён)
            fakeRedis.Expirations[expectedKey].Should().Be((Expiration)TimeSpan.FromHours(SlidingExpirationHours));
            // ReferenceHandler.Preserve обязан быть включён, иначе граф DTO не переживёт round-trip
            fakeRedis.Strings[expectedKey].Should().Contain("\"$id\"");
            (await contextKeeper.HasUserContext(userID, cancellationToken)).Should().BeTrue();
        }

        [Fact]
        public async Task GetUserContext_ShouldReturnCopyWithPreservedStateAndProlongTtl()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            UserContext userContext = CreateUserContext();
            long userID = 123;
            string expectedKey = $"{KeyPrefix}:ctx:{userID}";
            await contextKeeper.SetUserContext(userID, userContext, cancellationToken);

            // Act
            UserContext? existingContext = await contextKeeper.GetUserContext(userID, cancellationToken);

            // Assert
            existingContext.Should().NotBeNull();
            // В отличие от локального кипера Redis отдаёт десериализованную копию — на этом держится save-back
            existingContext.Should().NotBeSameAs(userContext);
            existingContext.UserInformation.UserId.Should().Be(userContext.UserInformation.UserId);
            existingContext.Roles.Should().Be(Roles.Admin);
            existingContext.CallBackId.Should().Be(userContext.CallBackId);
            existingContext.ActiveCycle.Should().NotBeNull();
            existingContext.ActiveCycle.Should().BeSameAs(existingContext.UserInformation.Cycles.Single());
            existingContext.DataManager.CurrentCycle.Should().BeSameAs(existingContext.ActiveCycle);
            existingContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);

            // sliding TTL: KeyExpire вызывается только на чтение (на запись TTL уходит в StringSet)
            fakeRedis.ExpireCalls.Should().ContainSingle(key => key == expectedKey);
            fakeRedis.KeyExpirations[expectedKey].Should().Be(TimeSpan.FromHours(SlidingExpirationHours));
        }

        [Fact]
        public async Task GetUserContext_WithoutStoredContext_ShouldReturnNullAndNotProlongTtl()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;

            // Act
            UserContext? existingContext = await contextKeeper.GetUserContext(123, cancellationToken);

            // Assert
            existingContext.Should().BeNull();
            fakeRedis.ExpireCalls.Should().BeEmpty();
            (await contextKeeper.HasUserContext(123, cancellationToken)).Should().BeFalse();
        }

        [Fact]
        public async Task RemoveUserContext_ShouldRemoveKey()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            long userID = 123;
            await contextKeeper.SetUserContext(userID, CreateUserContext(), cancellationToken);

            // Act
            await contextKeeper.RemoveUserContext(userID, cancellationToken);

            // Assert
            fakeRedis.Strings.Should().NotContainKey($"{KeyPrefix}:ctx:{userID}");
            (await contextKeeper.HasUserContext(userID, cancellationToken)).Should().BeFalse();
            (await contextKeeper.GetUserContext(userID, cancellationToken)).Should().BeNull();
        }

        [Fact]
        public async Task GetUserIdsFromUserContexts_ShouldParseIdsSkipForeignKeysAndDeduplicate()
        {
            // Arrange
            // Два endpoint'а отдают один и тот же набор ключей — HashSet обязан схлопнуть дубли
            FakeRedis multiEndpointRedis = new FakeRedis(endpointCount: 2);
            IContextKeeper multiEndpointContextKeeper = new RedisContextKeeper(multiEndpointRedis.Multiplexer, KeyPrefix, SlidingExpirationHours);

            multiEndpointRedis.SeedString($"{KeyPrefix}:ctx:1", "json");
            multiEndpointRedis.SeedString($"{KeyPrefix}:ctx:2", "json");
            multiEndpointRedis.SeedString($"{KeyPrefix}:ctx:not-a-number", "json");
            multiEndpointRedis.SeedString($"{KeyPrefix}:limits:3", "json");
            multiEndpointRedis.SeedString("other:ctx:4", "json");

            // Act
            IEnumerable<long> userIds = await multiEndpointContextKeeper.GetUserIdsFromUserContexts(TestContext.Current.CancellationToken);

            // Assert
            userIds.Should().BeEquivalentTo(new long[] { 1, 2 });
        }

        [Fact]
        public async Task GetUserContextsCount_ShouldReturnNumberOfStoredContexts()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await contextKeeper.SetUserContext(1, CreateUserContext(), cancellationToken);
            await contextKeeper.SetUserContext(2, CreateUserContext(), cancellationToken);

            // Act
            int count = await contextKeeper.GetUserContextsCount(cancellationToken);

            // Assert
            count.Should().Be(2);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task SetUserContext_WithNonPositiveUserId_ShouldThrowInvalidOperationException(int userID)
        {
            // Arrange
            UserContext userContext = CreateUserContext();

            // Act
            Func<Task> act = async () => await contextKeeper.SetUserContext(userID, userContext, TestContext.Current.CancellationToken);

            // Assert
            await act.Should().ThrowAsync<InvalidOperationException>();
            fakeRedis.Strings.Should().BeEmpty();
        }

        [Fact]
        public async Task SetUserContext_WithNullUserContext_ShouldThrowInvalidOperationException()
        {
            // Arrange & Act
            Func<Task> act = async () => await contextKeeper.SetUserContext(123, null!, TestContext.Current.CancellationToken);

            // Assert
            await act.Should().ThrowAsync<InvalidOperationException>();
            fakeRedis.Strings.Should().BeEmpty();
        }

        [Fact]
        public async Task AllOperations_WithCancelledToken_ShouldThrowOperationCanceledException()
        {
            // Arrange
            UserContext userContext = CreateUserContext();
            long userID = 123;

            using CancellationTokenSource cancellationTokenSource = new CancellationTokenSource();
            cancellationTokenSource.Cancel();
            CancellationToken cancelledToken = cancellationTokenSource.Token;

            Func<Task>[] actions =
            [
                async () => await contextKeeper.HasUserContext(userID, cancelledToken),
                async () => await contextKeeper.GetUserContext(userID, cancelledToken),
                async () => await contextKeeper.SetUserContext(userID, userContext, cancelledToken),
                async () => await contextKeeper.RemoveUserContext(userID, cancelledToken),
                async () => await contextKeeper.GetUserContextsCount(cancelledToken),
                async () => await contextKeeper.GetUserIdsFromUserContexts(cancelledToken),
            ];

            // Act && Assert
            foreach (Func<Task> action in actions)
                await action.Should().ThrowAsync<OperationCanceledException>();

            fakeRedis.Strings.Should().BeEmpty();
        }

        private static UserContext CreateUserContext()
        {
            DTOModelBuilder DTOModelBuilder = new DTOModelBuilder().WithDTOUserInformation();
            DTOUserInformation DTOUserInformation = DTOModelBuilder.DTOTestUserInformation;

            UserContext userContext = new UserContext(DTOUserInformation, Roles.Admin);

            DTOCycle cycle = userContext.DataManager.CreateAndSetCurrentCycle("Cycle1", isActive: true, DTOUserInformation);
            DTOUserInformation.Cycles.Add(cycle);
            userContext.SetNewActiveCycleForce(cycle);

            userContext.Navigation.SetQueryFrom(QueryFrom.Settings);
            userContext.GenerateNewCallBackId();

            return userContext;
        }
    }
}