using FluentAssertions;
using WorkoutStorageBot.BusinessLogic.Context.Global.ContextKeeper;
using WorkoutStorageBot.BusinessLogic.Context.Session;
using WorkoutStorageBot.BusinessLogic.Enums;
using WorkoutStorageBot.Model.DTO.BusinessLogic;
using WorkoutStorageBot.UnitTests.Builders;

namespace WorkoutStorageBot.UnitTests.BusinessLogic.Context.Global.ContextKeeper
{
    public class MemoryCacheContextKeeperTests : IDisposable
    {
        private readonly IContextKeeper contextKeeper;

        public MemoryCacheContextKeeperTests() 
        {
            contextKeeper = new MemoryCacheContextKeeper(0);
        }

        [Fact]
        public async Task UserContextsCountProperty_WithNewContextKeeper_ShouldBeZero()
        {
            // Arrange && Act & Assert
            int userContextsCount = await contextKeeper.GetUserContextsCount(TestContext.Current.CancellationToken);
            userContextsCount.Should().Be(0);
        }

        [Fact]
        public async Task GetUserIdsFromUserContexts_WithNewContextKeeper_ShouldBeEmpty()
        {
            // Arrange && Act & Assert
            IEnumerable<long> userIdsFromUserContexts = await contextKeeper.GetUserIdsFromUserContexts(TestContext.Current.CancellationToken);
            userIdsFromUserContexts.Should().BeEmpty();
        }

        [Fact]
        public async Task SetUserContext_WithExistingContextKeeper_ShouldSaveContext()
        {
            // Arrange
            DTOModelBuilder DTOModelBuilder = new DTOModelBuilder().WithDTOUserInformation();
            DTOUserInformation DTOUserInformation = DTOModelBuilder.DTOTestUserInformation;
            UserContext userContext = new UserContext(DTOUserInformation, Roles.User);

            int userID = 123;

            // Act 
            await contextKeeper.SetUserContext(userID, userContext, TestContext.Current.CancellationToken);

            // Assert
            int userContextsCount = await contextKeeper.GetUserContextsCount(TestContext.Current.CancellationToken);

            userContextsCount.Should().Be(1);
            bool hasUserContext = await contextKeeper.HasUserContext(userID, TestContext.Current.CancellationToken);
            hasUserContext.Should().BeTrue();
            IEnumerable<long> userIdsFromUserContexts = await contextKeeper.GetUserIdsFromUserContexts(TestContext.Current.CancellationToken);
            userIdsFromUserContexts.Should().Contain(userID);
        }

        [Fact]
        public async Task GetUserContext_WithExistingContextKeeper_ShouldReturnExistingContext()
        {
            // Arrange
            DTOModelBuilder DTOModelBuilder = new DTOModelBuilder().WithDTOUserInformation();
            DTOUserInformation DTOUserInformation = DTOModelBuilder.DTOTestUserInformation;
            UserContext userContext = new UserContext(DTOUserInformation, Roles.User);

            int userID = 123;
            await contextKeeper.SetUserContext(userID, userContext, TestContext.Current.CancellationToken);

            // Act
            UserContext? existingContext = await contextKeeper.GetUserContext(userID, TestContext.Current.CancellationToken);

            // Assert
            existingContext.Should().NotBeNull();
            int userContextsCount = await contextKeeper.GetUserContextsCount(TestContext.Current.CancellationToken);
            userContextsCount.Should().Be(1);
            bool hasUserContext = await contextKeeper.HasUserContext(userID, TestContext.Current.CancellationToken);
            hasUserContext.Should().BeTrue();
            IEnumerable<long> userIdsFromUserContexts = await contextKeeper.GetUserIdsFromUserContexts(TestContext.Current.CancellationToken);
            userIdsFromUserContexts.Should().Contain(userID);
        }

        [Fact]
        public async Task RemoveUserContext_WithExistingContextKeeper_ShouldRemoveContext()
        {
            // Arrange
            DTOModelBuilder DTOModelBuilder = new DTOModelBuilder().WithDTOUserInformation();
            DTOUserInformation DTOUserInformation = DTOModelBuilder.DTOTestUserInformation;
            UserContext userContext = new UserContext(DTOUserInformation, Roles.User);

            int userID = 123;
            await contextKeeper.SetUserContext(userID, userContext, TestContext.Current.CancellationToken);

            // Act
            await contextKeeper.RemoveUserContext(userID, TestContext.Current.CancellationToken);

            // Assert
            int userContextsCount = await contextKeeper.GetUserContextsCount(TestContext.Current.CancellationToken);
            userContextsCount.Should().Be(0);
            bool hasUserContext = await contextKeeper.HasUserContext(userID, TestContext.Current.CancellationToken);
            hasUserContext.Should().BeFalse();
            IEnumerable<long> userIdsFromUserContexts = await contextKeeper.GetUserIdsFromUserContexts(TestContext.Current.CancellationToken);
            userIdsFromUserContexts.Should().NotContain(userID);
        }

        [Fact]
        public async Task GetUserContext_WithExistingContextKeeper_ShouldReturnSameInstanceAndSeeMutationsWithoutResave()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            DTOModelBuilder DTOModelBuilder = new DTOModelBuilder().WithDTOUserInformation();
            UserContext userContext = new UserContext(DTOModelBuilder.DTOTestUserInformation, Roles.User);

            int userID = 123;
            await contextKeeper.SetUserContext(userID, userContext, cancellationToken);

            // Act
            UserContext? existingContext = await contextKeeper.GetUserContext(userID, cancellationToken);
            existingContext.Should().NotBeNull();
            existingContext.Navigation.SetQueryFrom(QueryFrom.Settings);

            // Assert
            // Локальный кипер хранит ссылку (в отличие от Redis, где возвращается копия снимка),
            // поэтому правки видны без повторного SetUserContext
            existingContext.Should().BeSameAs(userContext);

            UserContext? contextAfterMutation = await contextKeeper.GetUserContext(userID, cancellationToken);
            contextAfterMutation.Should().NotBeNull();
            contextAfterMutation.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
        }

        [Fact]
        public async Task SetUserContext_WithSlidingExpirationEnabled_ShouldSaveContext()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            DTOModelBuilder DTOModelBuilder = new DTOModelBuilder().WithDTOUserInformation();
            UserContext userContext = new UserContext(DTOModelBuilder.DTOTestUserInformation, Roles.User);

            int userID = 123;

            // Act
            await contextKeeper.SetUserContext(userID, userContext, cancellationToken);

            // Assert
            UserContext? existingContext = await contextKeeper.GetUserContext(userID, cancellationToken);
            existingContext.Should().BeSameAs(userContext);
            (await contextKeeper.GetUserContextsCount(cancellationToken)).Should().Be(1);
        }

        [Fact]
        public async Task SetUserContext_WithExistingContextForSameUser_ShouldReplaceContextAndKeepSingleEntry()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            DTOModelBuilder DTOModelBuilder = new DTOModelBuilder().WithDTOUserInformation();
            UserContext firstUserContext = new UserContext(DTOModelBuilder.DTOTestUserInformation, Roles.User);
            UserContext secondUserContext = new UserContext(DTOModelBuilder.DTOTestUserInformation, Roles.Admin);

            int userID = 123;
            await contextKeeper.SetUserContext(userID, firstUserContext, cancellationToken);

            // Act
            await contextKeeper.SetUserContext(userID, secondUserContext, cancellationToken);

            // Assert
            UserContext? existingContext = await contextKeeper.GetUserContext(userID, cancellationToken);
            existingContext.Should().BeSameAs(secondUserContext);
            (await contextKeeper.GetUserContextsCount(cancellationToken)).Should().Be(1);
        }

        [Fact]
        public async Task RemoveUserContext_WithSeveralUsers_ShouldRemoveOnlySpecifiedUser()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            DTOModelBuilder DTOModelBuilder = new DTOModelBuilder().WithDTOUserInformation();
            UserContext firstUserContext = new UserContext(DTOModelBuilder.DTOTestUserInformation, Roles.User);
            UserContext secondUserContext = new UserContext(DTOModelBuilder.DTOTestUserInformation, Roles.User);

            int firstUserID = 123;
            int secondUserID = 456;
            await contextKeeper.SetUserContext(firstUserID, firstUserContext, cancellationToken);
            await contextKeeper.SetUserContext(secondUserID, secondUserContext, cancellationToken);

            // Act
            await contextKeeper.RemoveUserContext(firstUserID, cancellationToken);

            // Assert
            (await contextKeeper.GetUserContextsCount(cancellationToken)).Should().Be(1);
            (await contextKeeper.HasUserContext(firstUserID, cancellationToken)).Should().BeFalse();
            (await contextKeeper.HasUserContext(secondUserID, cancellationToken)).Should().BeTrue();
            IEnumerable<long> userIdsFromUserContexts = await contextKeeper.GetUserIdsFromUserContexts(cancellationToken);
            userIdsFromUserContexts.Should().BeEquivalentTo(new long[] { secondUserID });
        }

        [Fact]
        public async Task Operations_WithoutExistingContext_ShouldReturnEmptyResultsAndNotThrow()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;

            int userID = 123;

            // Act
            UserContext? existingContext = await contextKeeper.GetUserContext(userID, cancellationToken);
            bool hasUserContext = await contextKeeper.HasUserContext(userID, cancellationToken);
            Func<Task> removeAction = async () => await contextKeeper.RemoveUserContext(userID, cancellationToken);

            // Assert
            existingContext.Should().BeNull();
            hasUserContext.Should().BeFalse();
            // Инвалидация в UpdateManager может вызвать Remove, когда записи уже нет
            await removeAction.Should().NotThrowAsync();
            (await contextKeeper.GetUserContextsCount(cancellationToken)).Should().Be(0);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task SetUserContext_WithNonPositiveUserId_ShouldThrowInvalidOperationException(int userID)
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            DTOModelBuilder DTOModelBuilder = new DTOModelBuilder().WithDTOUserInformation();
            UserContext userContext = new UserContext(DTOModelBuilder.DTOTestUserInformation, Roles.User);


            // Act
            Func<Task> act = async () => await contextKeeper.SetUserContext(userID, userContext, cancellationToken);

            // Assert
            await act.Should().ThrowAsync<InvalidOperationException>();
            (await contextKeeper.GetUserContextsCount(cancellationToken)).Should().Be(0);
        }

        [Fact]
        public async Task RemoveUserContext_AfterDispose_ShouldNotThrow()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            DTOModelBuilder DTOModelBuilder = new DTOModelBuilder().WithDTOUserInformation();
            UserContext userContext = new UserContext(DTOModelBuilder.DTOTestUserInformation, Roles.User);
            int userID = 123;
            await contextKeeper.SetUserContext(userID, userContext, cancellationToken);
            ((IDisposable)contextKeeper).Dispose();

            // Act
            Func<Task> act = async () => await contextKeeper.RemoveUserContext(userID, CancellationToken.None);

            // Assert
            await act.Should().NotThrowAsync();
        }

        public void Dispose()
        {
            ((IDisposable)contextKeeper).Dispose();
        }
    }
}