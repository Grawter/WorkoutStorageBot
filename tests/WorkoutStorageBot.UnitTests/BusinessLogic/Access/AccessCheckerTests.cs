using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using WorkoutStorageBot.Application.Configuration;
using WorkoutStorageBot.BusinessLogic.Enums;
using WorkoutStorageBot.BusinessLogic.Extensions;
using WorkoutStorageBot.BusinessLogic.Helpers.Access;
using WorkoutStorageBot.Model.AppContext;
using WorkoutStorageBot.Model.DTO.BusinessLogic;
using WorkoutStorageBot.UnitTests.Builders;
using WorkoutStorageModels.Entities.BusinessLogic;

namespace WorkoutStorageBot.UnitTests.BusinessLogic.Access
{
    public class AccessCheckerTests : IDisposable
    {
        private readonly EntityContextBuilder builder;
        private readonly EntityContext entityContext;
        private readonly ConfigurationManager configurationManager;
        private readonly AccessChecker accessChecker;

        public AccessCheckerTests()
        {
            builder = new EntityContextBuilder();

            entityContext = builder.Create()
                                   .WithUserInformation()
                                   .WithCycle()
                                   .Build();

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

            Mock<ILogger<ConfigurationManager>> configurationManagerLoggerMock = new();

            configurationManager = new ConfigurationManager(configurationManagerLoggerMock.Object, configurationData);
            accessChecker = new AccessChecker(configurationManager);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task UserIsOwner_ShouldReturnUserIsOwnerOrNot(bool userWasContainsInOwners)
        {
            // Arrange
            bool userIsOwner = false;

            UserInformation userInformation = await entityContext.UsersInformation.FirstAsync(TestContext.Current.CancellationToken);

            if (userWasContainsInOwners)
            {
                // Act
                userIsOwner = accessChecker.UserIsOwner(userInformation.UserId);
                // Assert
                userIsOwner.Should().BeTrue();
            }
            else
            {
                userInformation.UserId = 3;
                // Act
                userIsOwner = accessChecker.UserIsOwner(userInformation.UserId);
                // Assert
                userIsOwner.Should().BeFalse();
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(5)]
        public async Task UserHasAccess_ShouldReturnUserHasAccessOrNot(int testCase)
        {
            // Arrange
            bool userHasAccess = false;

            UserInformation userInformation = await entityContext.UsersInformation.FirstAsync(TestContext.Current.CancellationToken);

            switch (testCase)
            {
                case 0:
                    userInformation.UserId = 3;

                    // Act
                    userHasAccess = accessChecker.UserHasAccess(userInformation);

                    // Assert
                    userHasAccess.Should().BeTrue();
                    break;

                case 1:
                    // Act
                    userHasAccess = accessChecker.UserHasAccess(userInformation);

                    // Assert
                    userHasAccess.Should().BeTrue();
                    break;

                case 2:
                    userInformation.UserId = 3;
                    userInformation.BlackList = true;

                    // Act
                    userHasAccess = accessChecker.UserHasAccess(userInformation);

                    // Assert
                    userHasAccess.Should().BeFalse();

                    break;

                case 3:
                    userInformation.UserId = 3;

                    // Act
                    userHasAccess = accessChecker.UserHasAccess(userInformation);

                    // Assert
                    userHasAccess.Should().BeTrue();
                    break;

                case 4:
                    userInformation.UserId = 3;
                    configurationManager.WhiteListIsEnable = !configurationManager.WhiteListIsEnable;

                    // Act
                    userHasAccess = accessChecker.UserHasAccess(userInformation);

                    // Assert
                    userHasAccess.Should().BeFalse();
                    break;

                case 5:
                    userInformation.UserId = 3;
                    configurationManager.WhiteListIsEnable = !configurationManager.WhiteListIsEnable;
                    userInformation.WhiteList = true;

                    // Act
                    userHasAccess = accessChecker.UserHasAccess(userInformation);

                    // Assert
                    userHasAccess.Should().BeTrue();
                    break;

                default:
                    throw new InvalidOperationException($"Неожиданный {nameof(testCase)}:{testCase}");
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(5)]
        public async Task UserHasAccess_WithDTOUserInformation_ShouldReturnUserHasAccessOrNot(int testCase)
        {
            // Arrange
            bool userHasAccess = false;

            UserInformation userInformation = await entityContext.UsersInformation.FirstAsync(TestContext.Current.CancellationToken);

            DTOUserInformation DTOuserInformation = userInformation.ToDTOUserInformation();

            switch (testCase)
            {
                case 0:
                    DTOuserInformation.UserId = 3;

                    // Act
                    userHasAccess = accessChecker.UserHasAccess(DTOuserInformation);

                    // Assert
                    userHasAccess.Should().BeTrue();
                    break;

                case 1:
                    // Act
                    userHasAccess = accessChecker.UserHasAccess(DTOuserInformation);

                    // Assert
                    userHasAccess.Should().BeTrue();
                    break;

                case 2:
                    DTOuserInformation.UserId = 3;
                    DTOuserInformation.BlackList = true;

                    // Act
                    userHasAccess = accessChecker.UserHasAccess(DTOuserInformation);

                    // Assert
                    userHasAccess.Should().BeFalse();

                    break;

                case 3:
                    DTOuserInformation.UserId = 3;

                    // Act
                    userHasAccess = accessChecker.UserHasAccess(DTOuserInformation);

                    // Assert
                    userHasAccess.Should().BeTrue();
                    break;

                case 4:
                    DTOuserInformation.UserId = 3;
                    configurationManager.WhiteListIsEnable = !configurationManager.WhiteListIsEnable;

                    // Act
                    userHasAccess = accessChecker.UserHasAccess(DTOuserInformation);

                    // Assert
                    userHasAccess.Should().BeFalse();
                    break;

                case 5:
                    DTOuserInformation.UserId = 3;
                    configurationManager.WhiteListIsEnable = !configurationManager.WhiteListIsEnable;
                    DTOuserInformation.WhiteList = true;

                    // Act
                    userHasAccess = accessChecker.UserHasAccess(DTOuserInformation);

                    // Assert
                    userHasAccess.Should().BeTrue();
                    break;

                default:
                    throw new InvalidOperationException($"Неожиданный {nameof(testCase)}:{testCase}");
            }
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task GetUserRoles_ShouldReturnUserRoles(bool userIsAdmin)
        {
            // Arrange
            UserInformation userInformation = await entityContext.UsersInformation.FirstAsync(TestContext.Current.CancellationToken);

            Roles roles;
            if (userIsAdmin)
            {
                // Act
                roles = accessChecker.GetUserRoles(userInformation);
                // Assert
                roles.Should().Be(Roles.Admin);
            }
            else
            {
                userInformation.UserId = 3;
                // Act
                roles = accessChecker.GetUserRoles(userInformation);
                // Assert
                roles.Should().Be(Roles.User);
            }
        }

        public void Dispose()
        {
            builder.Dispose();
        }
    }
}