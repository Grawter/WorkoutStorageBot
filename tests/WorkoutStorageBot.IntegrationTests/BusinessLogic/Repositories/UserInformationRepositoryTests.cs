using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Telegram.Bot.Types;
using WorkoutStorageBot.BusinessLogic.Repositories;
using WorkoutStorageBot.Model.AppContext;
using WorkoutStorageBot.UnitTests.Helpers;
using WorkoutStorageModels.Entities.BusinessLogic;

namespace WorkoutStorageBot.IntegrationTests.BusinessLogic.Repositories
{
    public class UserInformationRepositoryTests : IDisposable
    {
        private readonly EntityContextBuilder builder;
        private readonly EntityContext entityContext;
        private readonly Mock<ILogger<UserInformationRepository>> userInformationRepositoryLoggerMock;
        private readonly UserInformationRepository userInformationRepository;

        public UserInformationRepositoryTests() 
        {
            builder = new EntityContextBuilder();

            userInformationRepositoryLoggerMock = new();

            entityContext = builder.Create()
                                   .WithUserInformation()
                                   .WithCycle()
                                   .Build();

            userInformationRepository = new UserInformationRepository(userInformationRepositoryLoggerMock.Object, entityContext);
        }

        [Fact]
        public async Task GetUserInformationWithoutTracking_WithUserID_ShouldReturnUserInformation()
        {
            // Arrange
            long userID = 1;

            // Act
            UserInformation? userInformation = await userInformationRepository.GetUserInformationWithoutTracking(userID, TestContext.Current.CancellationToken);

            // Assert
            userInformation.Should().NotBeNull();
            userInformation.UserId.Should().Be(userID);
        }

        [Fact]
        public async Task GetUserInformationWithoutTracking_WithUserName_ShouldReturnUserInformation()
        {
            // Arrange
            string userName = "@TestUsername";

            // Act 
            UserInformation? userInformation = await userInformationRepository.GetUserInformationWithoutTracking(userName, TestContext.Current.CancellationToken);

            // Assert
            userInformation.Should().NotBeNull();
            userInformation.Username.Should().Be(userName);
        }

        [Fact]
        public async Task GetRequiredUserInformation_WithUserID_ShouldReturnUserInformation()
        {
            // Arrange
            long userID = 1;

            // Act 
            UserInformation userInformation = await userInformationRepository.GetRequiredUserInformation(userID, TestContext.Current.CancellationToken);

            // Assert
            userInformation.Should().NotBeNull();
            userInformation.UserId.Should().Be(userID);
        }

        [Fact]
        public async Task GetUserInformation_WithUserID_ShouldReturnUserInformation()
        {
            // Arrange
            long userID = 1;

            // Act 
            UserInformation? userInformation = await userInformationRepository.GetUserInformation(userID, TestContext.Current.CancellationToken);

            // Assert
            userInformation.Should().NotBeNull();
            userInformation.UserId.Should().Be(userID);
        }

        [Fact]
        public async Task GetRequiredUserInformation_WithUserName_ShouldReturnUserInformation()
        {
            // Arrange
            string userName = "@TestUsername";

            // Act
            UserInformation userInformation = await userInformationRepository.GetRequiredUserInformation(userName, TestContext.Current.CancellationToken);

            // Assert
            userInformation.Should().NotBeNull();
            userInformation.Username.Should().Be(userName);
        }

        [Fact]
        public async Task GetUserInformation_WithUserName_ShouldReturnUserInformation()
        {
            // Arrange
            string userName = "@TestUsername";

            // Act
            UserInformation? userInformation = await userInformationRepository.GetUserInformation(userName, TestContext.Current.CancellationToken);

            // Assert
            userInformation.Should().NotBeNull();
            userInformation.Username.Should().Be(userName);
        }

        [Fact]
        public async Task GetFullUserInformationWithoutTracking_WithUserID_ShouldReturnUserInformation()
        {
            // Arrange
            long userID = 1;

            // Act 
            UserInformation? userInformation = await userInformationRepository.GetFullUserInformationWithoutTracking(userID, TestContext.Current.CancellationToken);

            // Assert
            userInformation.Should().NotBeNull();
            userInformation.UserId.Should().Be(userID);
            userInformation.Cycles.Should().NotBeNullOrEmpty();
            userInformation.Cycles.Count.Should().BeGreaterThan(0);
        }

        [Fact]
        public async Task GetFullUserInformationWithoutTracking_WithUserName_ShouldReturnUserInformation()
        {
            // Arrange
            string userName = "@TestUsername";

            // Act 
            UserInformation? userInformation = await userInformationRepository.GetFullUserInformationWithoutTracking(userName, TestContext.Current.CancellationToken);

            // Assert
            userInformation.Should().NotBeNull();
            userInformation.Username.Should().Be(userName);
            userInformation.Cycles.Should().NotBeNullOrEmpty();
            userInformation.Cycles.Count.Should().BeGreaterThan(0);
        }

        [Fact]
        public async Task CreateNewUserInformation_WithUserData_ShouldReturnUserInformation()
        {
            // Arrange
            User newUser = new User()
            {
                Id = 1,
                FirstName = "TestFirtsName",
                Username = "TestUserName",
            };

            // Act 
            UserInformation? userInformation = await this.userInformationRepository.CreateNewUserInformation(newUser, TestContext.Current.CancellationToken);

            // Assert
            userInformation.Should().NotBeNull();
            userInformation.FirstName.Should().Be(newUser.FirstName);
            userInformation.Username.Should().Be($"@{newUser.Username}");

            userInformationRepositoryLoggerMock.Verify(x => x.Log(LogLevel.Warning,
                                                                  It.IsAny<EventId>(),
                                                                  It.IsAny<It.IsAnyType>(),
                                                                  It.IsAny<Exception>(),
                                                                  It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                                                                  Times.Once);
        }

        [Fact]
        public async Task DeleteAccount_ShouldDeleteAccountAndWriteWarningLog()
        {
            // Arrange
            UserInformation userInformation = await entityContext.UsersInformation.FirstAsync(TestContext.Current.CancellationToken);

            // Act
            await userInformationRepository.DeleteAccount(userInformation, TestContext.Current.CancellationToken);

            // Assert
            entityContext.UsersInformation.Should().BeEmpty();

            userInformationRepositoryLoggerMock.Verify(x => x.Log(LogLevel.Warning,
                                                                  It.IsAny<EventId>(),
                                                                  It.IsAny<It.IsAnyType>(),
                                                                  It.IsAny<Exception>(),
                                                                  It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                                                                  Times.Once);
        }

        [Fact]
        public async Task ChangeBlackListByUser_ShouldChangeBlackListByUserAndWriteWarningLog()
        {
            // Arrange
            UserInformation userInformation = await entityContext.UsersInformation.FirstAsync(TestContext.Current.CancellationToken);
            bool currentBlackListUserMode = userInformation.BlackList;

            // Act
            await userInformationRepository.ChangeBlackListByUser(userInformation, TestContext.Current.CancellationToken);

            // Assert
            userInformation.BlackList.Should().Be(!currentBlackListUserMode);

            userInformationRepositoryLoggerMock.Verify(x => x.Log(LogLevel.Warning,
                                                                  It.IsAny<EventId>(),
                                                                  It.IsAny<It.IsAnyType>(),
                                                                  It.IsAny<Exception>(),
                                                                  It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                                                                  Times.Once);
        }

        [Fact]
        public async Task ChangeWhiteListByUser_ShouldChangeWhiteListByUserAndWriteWarningLog()
        {
            // Arrange
            UserInformation userInformation = await entityContext.UsersInformation.FirstAsync(TestContext.Current.CancellationToken);
            bool currentWhiteListUserMode = userInformation.WhiteList;

            // Act
            await userInformationRepository.ChangeWhiteListByUser(userInformation, TestContext.Current.CancellationToken);

            // Assert
            userInformation.WhiteList.Should().Be(!currentWhiteListUserMode);

            userInformationRepositoryLoggerMock.Verify(x => x.Log(LogLevel.Warning,
                                                                  It.IsAny<EventId>(),
                                                                  It.IsAny<It.IsAnyType>(),
                                                                  It.IsAny<Exception>(),
                                                                  It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                                                                  Times.Once);
        }

        public void Dispose()
        {
            builder.Dispose();
        }
    }
}