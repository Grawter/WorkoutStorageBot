using FluentAssertions;
using WorkoutStorageBot.BusinessLogic.Context.Global;
using WorkoutStorageBot.BusinessLogic.Context.Global.ContextKeeper;
using WorkoutStorageBot.BusinessLogic.Context.Session;
using WorkoutStorageBot.Model.DTO.BusinessLogic;
using WorkoutStorageBot.UnitTests.Builders;

namespace WorkoutStorageBot.UnitTests.BusinessLogic.Context.Global
{
    public class MemoryCacheAdapterContextKeeperTests
    {
        [Fact]
        public void UserContextsCountProperty_WithNewContextKeeper_ShouldBeZero()
        {
            // Arrange
            IContextKeeper context = new MemoryCacheAdapterContextKeeper();

            // Act & Assert
            context.UserContextsCount.Should().Be(0);
        }

        [Fact]
        public void GetUserIdsFromUserContexts_WithNewContextKeeper_ShouldBeEmpty()
        {
            // Arrange
            IContextKeeper context = new MemoryCacheAdapterContextKeeper();

            // Act & Assert
            context.GetUserIdsFromUserContexts().Should().BeEmpty();
        }

        [Fact]
        public void SetUserContext_WithExistingContextKeeper_ShouldSaveContext()
        {
            // Arrange
            DTOModelBuilder DTOModelBuilder = new DTOModelBuilder().WithDTOUserInformation();
            DTOUserInformation DTOUserInformation = DTOModelBuilder.DTOTestUserInformation;
            UserContext userContext = new UserContext(DTOUserInformation, WorkoutStorageBot.BusinessLogic.Enums.Roles.User);

            IContextKeeper context = new MemoryCacheAdapterContextKeeper();

            int userID = 123;

            // Act 
            context.SetUserContext(userID, userContext);

            // Assert
            context.UserContextsCount.Should().Be(1);
            context.HasUserContext(userID).Should().BeTrue();
            context.GetUserIdsFromUserContexts().Should().Contain(userID);
        }

        [Fact]
        public void GetUserContext_WithExistingContextKeeper_ShouldReturnExistingContext()
        {
            // Arrange
            DTOModelBuilder DTOModelBuilder = new DTOModelBuilder().WithDTOUserInformation();
            DTOUserInformation DTOUserInformation = DTOModelBuilder.DTOTestUserInformation;
            UserContext userContext = new UserContext(DTOUserInformation, WorkoutStorageBot.BusinessLogic.Enums.Roles.User);

            IContextKeeper context = new MemoryCacheAdapterContextKeeper();

            int userID = 123;
            context.SetUserContext(userID, userContext);

            // Act
            UserContext? existingContext = context.GetUserContext(userID);

            // Assert
            existingContext.Should().NotBeNull();
            context.UserContextsCount.Should().Be(1);
            context.HasUserContext(userID).Should().BeTrue();
            context.GetUserIdsFromUserContexts().Should().Contain(userID);
        }

        [Fact]
        public void RemoveUserContext_WithExistingContextKeeper_ShouldRemoveContext()
        {
            // Arrange
            DTOModelBuilder DTOModelBuilder = new DTOModelBuilder().WithDTOUserInformation();
            DTOUserInformation DTOUserInformation = DTOModelBuilder.DTOTestUserInformation;
            UserContext userContext = new UserContext(DTOUserInformation, WorkoutStorageBot.BusinessLogic.Enums.Roles.User);

            IContextKeeper context = new MemoryCacheAdapterContextKeeper();

            int userID = 123;
            context.SetUserContext(userID, userContext);

            // Act
            context.RemoveUserContext(userID);

            // Assert
            context.UserContextsCount.Should().Be(0);
            context.HasUserContext(userID).Should().BeFalse();
            context.GetUserIdsFromUserContexts().Should().NotContain(userID);
        }
    }
}