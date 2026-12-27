using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using WorkoutStorageBot.Application.Configuration;
using WorkoutStorageBot.BusinessLogic.Context.Global.ContextKeeper;
using WorkoutStorageBot.BusinessLogic.Context.Session;
using WorkoutStorageBot.BusinessLogic.Handlers.MainHandlers;
using WorkoutStorageBot.BusinessLogic.Helpers.Access;
using WorkoutStorageBot.BusinessLogic.Repositories;
using WorkoutStorageBot.Core.Manager;
using WorkoutStorageBot.Core.Managers;
using WorkoutStorageBot.Core.Sender;
using WorkoutStorageBot.Model.DTO.BusinessLogic;
using WorkoutStorageBot.Model.DTO.HandlerData.Results;
using WorkoutStorageBot.Model.DTO.HandlerData.Results.UpdateInfo;
using WorkoutStorageBot.Model.DTO.InformationSetForSend;

namespace WorkoutStorageBot.UnitTests.Core.Managers
{
    public class UpdateManagerTests
    {
        private readonly Mock<ILogger<UpdateManager>> loggerMock;
        private readonly Mock<UserInformationRepository> userInformationRepositoryMock;
        private readonly Mock<AuthHandler> authHandlerMock;
        private readonly Mock<MainRouterHandler> mainRouterHandlerMock;
        private readonly Mock<IBotResponseSender> botResponseSenderMock;
        private readonly Mock<IContextKeeper> contextKeeperMock;

        private readonly CancellationManager cancellationManager;
        private readonly ConfigurationManager configurationManager;
        private readonly AccessChecker accessChecker;
        private readonly UpdateManager updateManager;

        public UpdateManagerTests()
        {
            loggerMock = new();
            contextKeeperMock = new();
            botResponseSenderMock = new();

            // У классов нет конструктора без параметров — прокси Castle создаётся с null-аргументами,
            // конструкторы только присваивают поля, реальная логика не вызывается
            userInformationRepositoryMock = new(null!, null!);
            authHandlerMock = new(null!, null!, null!, null!, null!, null!);
            mainRouterHandlerMock = new(null!, null!, null!, null!, null!);

            // ConfigurationManager/AccessChecker не мокируются (конструктор с работой, члены не virtual) —
            // берём реальные с выключенными уведомлениями владельцам
            configurationManager = new ConfigurationManager(Mock.Of<ILogger<ConfigurationManager>>(),
                new ConfigurationData()
                {
                    DB = new DbSettings() { ConnectionString = "Data Source=test" },
                    Bot = new BotSettings() { Token = "1" },
                });
            accessChecker = new AccessChecker(configurationManager);
            cancellationManager = new CancellationManager();

            updateManager = new UpdateManager(
                loggerMock.Object,
                cancellationManager,
                userInformationRepositoryMock.Object,
                authHandlerMock.Object,
                mainRouterHandlerMock.Object,
                botResponseSenderMock.Object,
                configurationManager,
                accessChecker,
                contextKeeperMock.Object);
        }

        [Fact]
        public async Task ProcessUpdate_WithAuthorizedResult_ShouldSaveContext()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            long userId = 123;
            UserContext userContext = CreateUserContext(userId);
            TestAuthorizedHandlerResult authorizedResult = CreateAuthorizedResult(userId, userContext);

            SetupHandlers(authorizedResult, authorizedResult);

            // Act
            await updateManager.ProcessUpdate(new Update(), cancellationToken);

            // Assert
            contextKeeperMock.Verify(
                x => x.SetUserContext(userId, userContext, It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task ProcessUpdate_WithIsContextRemoved_ShouldNotSaveContext()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            long userId = 123;
            UserContext userContext = CreateUserContext(userId);
            TestAuthorizedHandlerResult authorizedResult = CreateAuthorizedResult(userId, userContext);
            authorizedResult.IsContextRemoved = true;

            SetupHandlers(authorizedResult, authorizedResult);

            // Act
            await updateManager.ProcessUpdate(new Update(), cancellationToken);

            // Assert
            contextKeeperMock.Verify(
                x => x.SetUserContext(It.IsAny<long>(), It.IsAny<UserContext>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task ProcessUpdate_WithSetUserContextException_ShouldInvalidateContext()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            long userId = 123;
            UserContext userContext = CreateUserContext(userId);
            TestAuthorizedHandlerResult authorizedResult = CreateAuthorizedResult(userId, userContext);

            SetupHandlers(authorizedResult, authorizedResult);

            contextKeeperMock
                .Setup(x => x.SetUserContext(userId, userContext, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("Redis unavailable"));

            // Act
            await updateManager.ProcessUpdate(new Update(), cancellationToken);

            // Assert
            // Инвалидация обязана пройти даже при отмене — CancellationToken.None
            contextKeeperMock.Verify(
                x => x.RemoveUserContext(userId, CancellationToken.None),
                Times.Once);
        }

        [Fact]
        public async Task ProcessUpdate_WithoutAuthorizedResult_ShouldNotSaveContext()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            HandlerResult nonAuthorizedResult = new HandlerResult()
            {
                Update = new Update(),
                IsNeedStopFurtherProcessing = true,
            };

            authHandlerMock
                .Setup(x => x.Process(It.IsAny<HandlerResult>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(nonAuthorizedResult);

            // Act
            await updateManager.ProcessUpdate(new Update(), cancellationToken);

            // Assert
            contextKeeperMock.Verify(
                x => x.SetUserContext(It.IsAny<long>(), It.IsAny<UserContext>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task ProcessUpdate_WithOperationCanceledException_ShouldNotThrow()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;

            authHandlerMock
                .Setup(x => x.Process(It.IsAny<HandlerResult>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new OperationCanceledException());

            // Act
            Func<Task> act = async () => await updateManager.ProcessUpdate(new Update(), cancellationToken);

            // Assert
            await act.Should().NotThrowAsync();
            loggerMock.Verify(
                x => x.Log(LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((state, type) => state != null && state.ToString()!.Contains("OperationCanceledException")),
                    It.IsAny<OperationCanceledException>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Fact]
        public async Task ProcessUpdate_WithException_ShouldLogError()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Exception testException = new InvalidOperationException("Test error");

            authHandlerMock
                .Setup(x => x.Process(It.IsAny<HandlerResult>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(testException);

            // Act
            await updateManager.ProcessUpdate(new Update(), cancellationToken);

            // Assert
            // Пустой Update даёт UnknownUpdateInfo: логируется ошибка без обращения к репозиторию и без уведомления владельцев
            loggerMock.Verify(
                x => x.Log(LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.IsAny<It.IsAnyType>(),
                    testException,
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Fact]
        public async Task ProcessUpdate_WithIsNeedSendResponse_ShouldSendResponse()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            long userId = 123;
            UserContext userContext = CreateUserContext(userId);
            TestAuthorizedHandlerResult authorizedResult = CreateAuthorizedResult(userId, userContext);
            authorizedResult.IsNeedSendResponse = true;
            authorizedResult.InformationSet = new MessageInformationSet("Test message");

            // Второй хендлер ответ не формирует: UpdateManager шлёт SendResponse на каждый результат
            // с IsNeedSendResponse, поэтому один и тот же экземпляр в обоих хендлерах дал бы два вызова
            TestAuthorizedHandlerResult routerResult = CreateAuthorizedResult(userId, userContext);
            SetupHandlers(authorizedResult, routerResult);

            // Act
            await updateManager.ProcessUpdate(new Update(), cancellationToken);

            // Assert
            botResponseSenderMock.Verify(
                x => x.SendResponse(userId, authorizedResult.InformationSet, userContext, It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task ProcessUpdate_WithExceptionAfterAuthorizedResult_ShouldNotSaveContext()
        {
            // Arrange
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            long userId = 123;
            UserContext userContext = CreateUserContext(userId);
            TestAuthorizedHandlerResult authorizedResult = CreateAuthorizedResult(userId, userContext);

            authHandlerMock
                .Setup(x => x.Process(It.IsAny<HandlerResult>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(authorizedResult);
            mainRouterHandlerMock
                .Setup(x => x.Process(It.IsAny<HandlerResult>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("Test error"));

            // Act
            await updateManager.ProcessUpdate(new Update(), cancellationToken);

            // Assert
            contextKeeperMock.Verify(
                x => x.SetUserContext(It.IsAny<long>(), It.IsAny<UserContext>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        private void SetupHandlers(HandlerResult authResult, HandlerResult routerResult)
        {
            authHandlerMock
                .Setup(x => x.Process(It.IsAny<HandlerResult>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(authResult);

            mainRouterHandlerMock
                .Setup(x => x.Process(It.IsAny<HandlerResult>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(routerResult);
        }

        private static TestAuthorizedHandlerResult CreateAuthorizedResult(long userId, UserContext userContext)
        {
            return new TestAuthorizedHandlerResult()
            {
                Update = new Update(),
                ShortUpdateInfo = CreateShortUpdateInfo(userId),
                CurrentUserContext = userContext,
            };
        }

        private static UserContext CreateUserContext(long userId)
        {
            DTOUserInformation DTOUserInformation = new DTOUserInformation()
            {
                UserId = userId,
                Username = "TestUser",
                FirstName = "Test",
                TimeZoneId = "Europe/Moscow",
            };

            return new UserContext(DTOUserInformation);
        }

        private static ShortUpdateInfo CreateShortUpdateInfo(long userId)
        {
            // Конструктор позиционный: object initializer не работает
            return new ShortUpdateInfo(
                new Update(),
                new User() { Id = userId, Username = "TestUser" },
                userId,
                "test",
                UpdateType.Message,
                isExpectedType: true);
        }

        // AuthorizedHandlerResult абстрактный — для тестов нужен конкретный наследник без дополнительной логики
        private sealed class TestAuthorizedHandlerResult : AuthorizedHandlerResult
        {
        }
    }
}