using FluentAssertions;
using FluentAssertions.Specialized;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using WorkoutStorageBot.BusinessLogic.Context.Global.ContextKeeper;
using WorkoutStorageBot.BusinessLogic.Context.Global.LimitsKeeper;
using WorkoutStorageBot.BusinessLogic.Context.Session;
using WorkoutStorageBot.BusinessLogic.Enums;
using WorkoutStorageBot.BusinessLogic.Extensions;
using WorkoutStorageBot.BusinessLogic.Handlers.CommandHandlers.CallBackCommandHandler.Context;
using WorkoutStorageBot.BusinessLogic.Handlers.CommandHandlers.MessageCommandHandler.Context;
using WorkoutStorageBot.BusinessLogic.Helpers.Converters;
using WorkoutStorageBot.BusinessLogic.Repositories;
using WorkoutStorageBot.Consts;
using WorkoutStorageBot.Core.Extensions;
using WorkoutStorageBot.Core.Sender;
using WorkoutStorageBot.Model.DTO.BusinessLogic;
using WorkoutStorageBot.Model.DTO.HandlerData.Command;
using WorkoutStorageBot.Model.DTO.HandlerData.Results;
using WorkoutStorageBot.Model.DTO.HandlerData.Results.UpdateInfo;
using WorkoutStorageBot.Model.DTO.InformationSetForSend;
using WorkoutStorageBot.TestCommon.Builders;
using WorkoutStorageModels.AppContext;
using WorkoutStorageModels.Entities.BusinessLogic;
using WorkoutStorageModels.Entities.Core.Logging;

namespace WorkoutStorageBot.IntegrationTests.Core.Handlers.MessageCommandHandler
{
    public class TextMessageCHTests : IDisposable
    {
        private readonly EntityContextBuilder builder;

        private readonly EntityContext entityContext;

        private readonly LogsRepository logsRepository;

        private readonly UserInformationRepository userInformationRepository;

        private readonly Mock<IContextKeeper> contextKeeperMock;

        private readonly Mock<ILimitsKeeper> limitsKeeperMock;

        private readonly Mock<IBotResponseSender> botResponseSenderMock;

        private readonly CommandHandlerTools commandHandlerTools;

        private readonly TextMessageCH textMessageCH;

        public TextMessageCHTests()
        {
            builder = new EntityContextBuilder();
            entityContext = builder.Create()
                                   .WithUserInformation()
                                   .Build();

            Mock<ILogger<UserInformationRepository>> userInformationRepositoryLoggerMock = new();
            Mock<ILogger<AdminCH>> adminCHLoggerMock = new();

            contextKeeperMock = new();
            limitsKeeperMock = new();
            botResponseSenderMock = new();

            logsRepository = new LogsRepository(entityContext);
            userInformationRepository = new UserInformationRepository(userInformationRepositoryLoggerMock.Object, entityContext);

            DTOUserInformation DTOCurrentUser = entityContext.UsersInformation.First().ToDTOUserInformation();
            UserContext userContext = new UserContext(DTOCurrentUser, Roles.User | Roles.Admin);

            Update update = new Update();

            commandHandlerTools = new CommandHandlerTools()
            {
                HandlerResult = new MainRouterHandlerResult()
                {
                    CurrentUserContext = userContext,
                    Update = update,
                    ShortUpdateInfo = new ShortUpdateInfo(update, new User(), 1, "...", UpdateType.Message, true)
                },
            };

            TimeProvider timeProvider = TimeProvider.System;

            textMessageCH = new TextMessageCH(entityContext, logsRepository, userInformationRepository, botResponseSenderMock.Object, contextKeeperMock.Object, limitsKeeperMock.Object, timeProvider);
        }

        [Theory]
        [InlineData("/start", false)]
        [InlineData("/start", true)]
        [InlineData("Other", false)]
        public async Task GetInformationSet_WithDefaultNavigation_TargetShouldReturnExpectedIInformationSet(string data, bool hasActiveCycle)
        {
            // Поднимаем зависимости локально, чтобы можно было регулировать есть активный цикл или нет

            // Arrange
            MessageNavigationTarget messageNavigationTarget = MessageNavigationTarget.Default;

            if (hasActiveCycle)
            {
                builder.WithCycle(isActive: hasActiveCycle);
            }

            CommandHandlerTools localCommandHandlerTools = GetLocalCommandHandlerTools();
            UserContext localUserContext = localCommandHandlerTools.HandlerResult.CurrentUserContext;

            localUserContext.Navigation.SetMessageNavigationTarget(messageNavigationTarget);

            MessageTextBuilder messageTextBuilder = new MessageTextBuilder(data);

            TextMessageCHTools textMessageCHTools = new TextMessageCHTools()
            {
                HandlerResult = localCommandHandlerTools.HandlerResult,
                MessageTextBuilder = messageTextBuilder
            };

            // Act
            await textMessageCH.Process(textMessageCHTools, TestContext.Current.CancellationToken);

            IInformationSet? informationSet = localCommandHandlerTools.HandlerResult.InformationSet;
            informationSet.Should().NotBeNull();

            // Assert
            if (data == "Other")
            {
                informationSet.Message.Should().Be(@$"Неизвестная команда: {data.AddBoldAndQuotes()}
======================

Для получения разделов воспользуйтесь командой ""<b>/Start</b>""
");
                informationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.None));

                localUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
            }
            else
            {
                if (hasActiveCycle)
                {
                    informationSet.Message.Should().Be("Выберите интересующий раздел");
                    informationSet.ButtonsSets.Should().Be((ButtonsSet.Main, ButtonsSet.None));

                    localUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
                }
                else
                {
                    informationSet.Message.Should().Be("Начнём");
                    informationSet.ButtonsSets.Should().Be((ButtonsSet.AddCycle, ButtonsSet.None));

                    localUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.Start);
                }

                localUserContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

                localCommandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

                informationSet.ParseMode.Should().Be(ParseMode.Html);
                informationSet.AdditionalParameters.Should().BeNull();
            }
        }

        [Theory]
        [InlineData(true, false, "NoMatter")]
        [InlineData(true, true, "NoMatter")]
        [InlineData(true, false, "Start")]
        [InlineData(true, true, "Start")]
        [InlineData(true, false, "Settings")]
        [InlineData(true, true, "Settings")]
        [InlineData(false, false, "NoMatter")]
        [InlineData(false, true, "NoMatter")]
        [InlineData(false, false, "Start")]
        [InlineData(false, true, "Start")]
        [InlineData(false, false, "Settings")]
        [InlineData(false, true, "Settings")]
        public async Task GetInformationSet_WithAddCycleNavigationTarget_ShouldReturnExpectedIInformationSet(bool hasAlreadyExistDomain, bool hasActiveCycle, string queryFromStr)
        {
            // Поднимаем зависимости локально, чтобы можно было регулировать есть активный цикл или нет и какой он

            // Arrange
            QueryFrom queryFrom = Enum.Parse<QueryFrom>(queryFromStr);
            MessageNavigationTarget messageNavigationTarget = MessageNavigationTarget.AddCycle;

            if (hasAlreadyExistDomain || hasActiveCycle)
            {
                if (hasAlreadyExistDomain)
                    builder.WithCycle("newTestCycle", isActive: hasActiveCycle);
                else
                    builder.WithCycle(isActive: hasActiveCycle);
            }

            CommandHandlerTools localCommandHandlerTools = GetLocalCommandHandlerTools();
            UserContext localUserContext = localCommandHandlerTools.HandlerResult.CurrentUserContext;

            localUserContext.Navigation.SetMessageNavigationTarget(messageNavigationTarget);
            localUserContext.Navigation.SetQueryFrom(queryFrom);

            string data = "newTestCycle";
            MessageTextBuilder messageTextBuilder = new MessageTextBuilder(data);

            TextMessageCHTools textMessageCHTools = new TextMessageCHTools()
            {
                HandlerResult = localCommandHandlerTools.HandlerResult,
                MessageTextBuilder = messageTextBuilder
            };

            // Assert
            if (hasAlreadyExistDomain)
            {
                if (queryFrom == QueryFrom.NoMatter)
                {
                    // Act
                    Func<Task> func = async () => await textMessageCH.Process(textMessageCHTools, TestContext.Current.CancellationToken);

                    ExceptionAssertions<NotImplementedException> exceptionAssertions = await func.Should().ThrowAsync<NotImplementedException>();
                    exceptionAssertions.WithMessage($"Неожиданный CurrentUserContext.Navigation.QueryFrom: {queryFrom}");
                }
                else
                {
                    // Act
                    await textMessageCH.Process(textMessageCHTools, TestContext.Current.CancellationToken);

                    IInformationSet? informationSet = localCommandHandlerTools.HandlerResult.InformationSet;
                    informationSet.Should().NotBeNull();

                    informationSet.Message.Should().Be(@$"Ошибка при добавлении названия!
======================
Цикл с названием {data.AddBoldAndQuotes()} уже существует
======================

Ввведите другое название тренировочного цикла
");
                    if (queryFrom == QueryFrom.Start)
                        informationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.None));
                    else if (queryFrom == QueryFrom.Settings)
                        informationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.SettingCycles));


                    if (hasActiveCycle)
                        localUserContext.ActiveCycle.Should().NotBeNull();

                    localUserContext.Navigation.QueryFrom.Should().Be(queryFrom);
                    localUserContext.Navigation.MessageNavigationTarget.Should().Be(messageNavigationTarget);

                    localCommandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

                    informationSet.ParseMode.Should().Be(ParseMode.Html);
                    informationSet.AdditionalParameters.Should().BeNull();
                }
            }
            else
            {
                if (queryFrom == QueryFrom.NoMatter)
                {
                    // Act
                    Func<Task> func = async () => await textMessageCH.Process(textMessageCHTools, TestContext.Current.CancellationToken);

                    ExceptionAssertions<NotImplementedException> exceptionAssertions = await func.Should().ThrowAsync<NotImplementedException>();
                    exceptionAssertions.WithMessage($"Неожиданный CurrentUserContext.Navigation.QueryFrom: {queryFrom}");
                }
                else
                {
                    if (!hasActiveCycle)
                        localUserContext.ActiveCycle.Should().BeNull();

                    entityContext.Cycles.FirstOrDefault(x => x.Name == data && x.UserInformationId == localUserContext.UserInformation.Id).Should().BeNull();

                    // Act
                    await textMessageCH.Process(textMessageCHTools, TestContext.Current.CancellationToken);

                    IInformationSet? informationSet = localCommandHandlerTools.HandlerResult.InformationSet;
                    informationSet.Should().NotBeNull();

                    if (queryFrom == QueryFrom.Start)
                    {
                        localUserContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.AddDays);

                        informationSet.Message.Should().Be(@$"Цикл {data.AddBoldAndQuotes()} сохранён
======================

Введите название тренирочного дня для цикла {data.AddBoldAndQuotes()}
");
                        informationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.None));
                    }
                    else
                    {
                        localUserContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

                        informationSet.Message.Should().Be(@$"Цикл {data.AddBoldAndQuotes()} сохранён
======================

Выберите дальнейшие действия
");
                        informationSet.ButtonsSets.Should().Be((ButtonsSet.AddDays, ButtonsSet.SettingCycles));
                    }

                    entityContext.Cycles.FirstOrDefault(x => x.Name == data && x.UserInformationId == localUserContext.UserInformation.Id).Should().NotBeNull();

                    if (!hasActiveCycle)
                        localUserContext.ActiveCycle.Should().NotBeNull();

                    localUserContext.Navigation.QueryFrom.Should().Be(queryFrom);

                    localCommandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

                    informationSet.ParseMode.Should().Be(ParseMode.Html);
                    informationSet.AdditionalParameters.Should().BeNull();
                }
            }
        }

        [Theory]
        [InlineData(true, "NoMatter")]
        [InlineData(true, "Start")]
        [InlineData(true, "Settings")]
        [InlineData(false, "NoMatter")]
        [InlineData(false, "Start")]
        [InlineData(false, "Settings")]
        public async Task GetInformationSet_WithAddDaysNavigationTarget_ShouldReturnExpectedIInformationSet(bool hasAlreadyExistDomain, string queryFromStr)
        {
            // Arrange
            QueryFrom queryFrom = Enum.Parse<QueryFrom>(queryFromStr);
            MessageNavigationTarget messageNavigationTarget = MessageNavigationTarget.AddDays;

            builder.WithCycle();

            if (hasAlreadyExistDomain)
            {
                builder.WithDay("newTestDay");
            }

            UserContext userContext = commandHandlerTools.HandlerResult.CurrentUserContext;

            userContext.Navigation.SetMessageNavigationTarget(messageNavigationTarget);
            userContext.Navigation.SetQueryFrom(queryFrom);

            userContext.DataManager.SetCurrentDomain(builder.TestCycle.ToDTOCycle());

            string data = "newTestDay";
            MessageTextBuilder messageTextBuilder = new MessageTextBuilder(data);

            TextMessageCHTools textMessageCHTools = new TextMessageCHTools()
            {
                HandlerResult = commandHandlerTools.HandlerResult,
                MessageTextBuilder = messageTextBuilder
            };

            // Assert
            if (hasAlreadyExistDomain)
            {
                if (queryFrom == QueryFrom.NoMatter)
                {
                    // Act
                    Func<Task> func = async () => await textMessageCH.Process(textMessageCHTools, TestContext.Current.CancellationToken);

                    ExceptionAssertions<NotImplementedException> exceptionAssertions = await func.Should().ThrowAsync<NotImplementedException>();
                    exceptionAssertions.WithMessage($"Неожиданный CurrentUserContext.Navigation.QueryFrom: {queryFrom}");
                }
                else
                {
                    // Act
                    await textMessageCH.Process(textMessageCHTools, TestContext.Current.CancellationToken);

                    IInformationSet? informationSet = commandHandlerTools.HandlerResult.InformationSet;
                    informationSet.Should().NotBeNull();

                    informationSet.Message.Should().Be(@$"Ошибка при сохранении!
======================
В этом цикле уже существует день с названием {data.AddBoldAndQuotes()}
======================

Ввведите другое название дня для цикла {builder.TestCycle.Name.AddBoldAndQuotes()}
");
                    if (queryFrom == QueryFrom.Start)
                        informationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.None));
                    else if (queryFrom == QueryFrom.Settings)
                        informationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.SettingDays));

                    userContext.Navigation.QueryFrom.Should().Be(queryFrom);
                    userContext.Navigation.MessageNavigationTarget.Should().Be(messageNavigationTarget);

                    commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

                    informationSet.ParseMode.Should().Be(ParseMode.Html);
                    informationSet.AdditionalParameters.Should().BeNull();
                }
            }
            else
            {
                if (queryFrom == QueryFrom.NoMatter)
                {
                    // Act
                    Func<Task> func = async () => await textMessageCH.Process(textMessageCHTools, TestContext.Current.CancellationToken);

                    ExceptionAssertions<NotImplementedException> exceptionAssertions = await func.Should().ThrowAsync<NotImplementedException>();
                    exceptionAssertions.WithMessage($"Неожиданный CurrentUserContext.Navigation.QueryFrom: {queryFrom}");
                }
                else
                {
                    entityContext.Days.FirstOrDefault(x => x.Name == data && x.CycleId == builder.TestCycle.Id).Should().BeNull();

                    // Act
                    await textMessageCH.Process(textMessageCHTools, TestContext.Current.CancellationToken);

                    IInformationSet? informationSet = commandHandlerTools.HandlerResult.InformationSet;
                    informationSet.Should().NotBeNull();

                    if (queryFrom == QueryFrom.Start)
                    {
                        userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.AddExercises);

                        informationSet.Message.Should().Be(@$"День {data.AddBoldAndQuotes()} сохранён в цикле {builder.TestCycle.Name.AddBold()}
======================
Введите название упражения для этого дня.
Доступные типы упражений:
<b>0</b> - только кол-во повторений (например, подтягивания)
<b>1</b> - вес и кол-во повторений (например, жим лёжа)
<b>2</b> - таймер (например, бег)
<b>3</b> - свободный формат результата (например, отработка на груше)

(Тип упражнения всегда можно поменять в <b>настройках</b>)
======================

Формат общего ввода: [название]-[тип]. 
Пример единичного ввода: Жим лёжа-0
Пример множественного ввода: Жим лёжа-0;Становая тяга-0;Прыжки на скакалке-2;...
");
                        informationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.None));
                    }
                    else
                    {
                        userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

                        informationSet.Message.Should().Be(@$"День {data.AddBoldAndQuotes()} сохранён в цикле {builder.TestCycle.Name.AddBold()}");
                        informationSet.ButtonsSets.Should().Be((ButtonsSet.AddExercises, ButtonsSet.SettingDays));
                    }

                    commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

                    entityContext.Days.FirstOrDefault(x => x.Name == data && x.CycleId == builder.TestCycle.Id).Should().NotBeNull();

                    informationSet.ParseMode.Should().Be(ParseMode.Html);
                    informationSet.AdditionalParameters.Should().BeNull();
                }
            }
        }

        [Theory]
        [InlineData("-", "NoMatter")]
        [InlineData("-", "Start")]
        [InlineData("-", "Settings")]
        [InlineData("-1", "NoMatter")]
        [InlineData("-1", "Start")]
        [InlineData("-1", "Settings")]
        [InlineData("Abc-", "NoMatter")]
        [InlineData("Abc-", "Start")]
        [InlineData("Abc-", "Settings")]
        [InlineData("Abc-100", "NoMatter")]
        [InlineData("Abc-100", "Start")]
        [InlineData("Abc-100", "Settings")]
        public async Task GetInformationSet_WithBadDataAddExercisesNavigationTarget_ShouldReturnExpectedIInformationSet(string data, string queryFromStr)
        {
            // Arrange
            QueryFrom queryFrom = Enum.Parse<QueryFrom>(queryFromStr);
            MessageNavigationTarget messageNavigationTarget = MessageNavigationTarget.AddExercises;

            builder.WithCycle();
            builder.WithDay();

            UserContext userContext = commandHandlerTools.HandlerResult.CurrentUserContext;

            userContext.Navigation.SetMessageNavigationTarget(messageNavigationTarget);
            userContext.Navigation.SetQueryFrom(queryFrom);

            userContext.DataManager.SetCurrentDomain(builder.TestCycle.ToDTOCycle());
            userContext.DataManager.SetCurrentDomain(builder.TestDay.ToDTODay());

            MessageTextBuilder messageTextBuilder = new MessageTextBuilder(data);

            TextMessageCHTools textMessageCHTools = new TextMessageCHTools()
            {
                HandlerResult = commandHandlerTools.HandlerResult,
                MessageTextBuilder = messageTextBuilder
            };

            // Assert
            if (queryFrom == QueryFrom.NoMatter)
            {
                // Act
                Func<Task> func = async () => await textMessageCH.Process(textMessageCHTools, TestContext.Current.CancellationToken);

                ExceptionAssertions<NotImplementedException> exceptionAssertions = await func.Should().ThrowAsync<NotImplementedException>();
                exceptionAssertions.WithMessage($"Неожиданный CurrentUserContext.Navigation.QueryFrom: {queryFrom}");
            }
            else
            {
                // Act
                await textMessageCH.Process(textMessageCHTools, TestContext.Current.CancellationToken);

                IInformationSet? informationSet = commandHandlerTools.HandlerResult.InformationSet;
                informationSet.Should().NotBeNull();

                if (queryFrom == QueryFrom.Start)
                {
                    if (data == "-")
                    {
                        informationSet.Message.Should().Be(@$"Упражнение(я) не зафиксировано(ы)!
======================
Не удалось получилось название упражнения.
======================

Введите другое(ие) упражнение(й) для дня {builder.TestDay.Name.AddBoldAndQuotes()}

Формат общего ввода: [название]-[тип]. 
Пример единичного ввода: Жим лёжа-0
Пример множественного ввода: Жим лёжа-0;Становая тяга-0;Прыжки на скакалке-2;...
");
                    }
                    else if (data == "-1")
                    {
                        informationSet.Message.Should().Be(@$"Упражнение(я) не зафиксировано(ы)!
======================
Не удалось получить тип упражнения '1'
======================

Введите другое(ие) упражнение(й) для дня {builder.TestDay.Name.AddBoldAndQuotes()}

Формат общего ввода: [название]-[тип]. 
Пример единичного ввода: Жим лёжа-0
Пример множественного ввода: Жим лёжа-0;Становая тяга-0;Прыжки на скакалке-2;...
");
                    }
                    else if (data == "Abc-")
                    {
                        informationSet.Message.Should().Be(@$"Упражнение(я) не зафиксировано(ы)!
======================
Не удалось получить тип упражнения 'Abc'
======================

Введите другое(ие) упражнение(й) для дня {builder.TestDay.Name.AddBoldAndQuotes()}

Формат общего ввода: [название]-[тип]. 
Пример единичного ввода: Жим лёжа-0
Пример множественного ввода: Жим лёжа-0;Становая тяга-0;Прыжки на скакалке-2;...
");
                    }
                    else if (data == "Abc-100")
                    {
                        informationSet.Message.Should().Be(@$"Упражнение(я) не зафиксировано(ы)!
======================
Указанный тип (100) упражнения 'Abc' не относится к допустимым
======================

Введите другое(ие) упражнение(й) для дня {builder.TestDay.Name.AddBoldAndQuotes()}

Формат общего ввода: [название]-[тип]. 
Пример единичного ввода: Жим лёжа-0
Пример множественного ввода: Жим лёжа-0;Становая тяга-0;Прыжки на скакалке-2;...
");
                    }

                    informationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.None));

                    informationSet.AdditionalParameters.Should().BeNullOrEmpty();
                }
                else if (queryFrom == QueryFrom.Settings)
                {
                    if (data == "-")
                    {
                        informationSet.Message.Should().Be(@$"Упражнение(я) не зафиксировано(ы)!
======================
Не удалось получилось название упражнения.
======================

Сбросьте текущие упражнения, чтобы вернуться обратно или введите другое(ие) упражнение(й) для дня {builder.TestDay.Name.AddBoldAndQuotes()}

Формат общего ввода: [название]-[тип]. 
Пример единичного ввода: Жим лёжа-0
Пример множественного ввода: Жим лёжа-0;Становая тяга-0;Прыжки на скакалке-2;...
");
                    }
                    else if (data == "-1")
                    {
                        informationSet.Message.Should().Be(@$"Упражнение(я) не зафиксировано(ы)!
======================
Не удалось получить тип упражнения '1'
======================

Сбросьте текущие упражнения, чтобы вернуться обратно или введите другое(ие) упражнение(й) для дня {builder.TestDay.Name.AddBoldAndQuotes()}

Формат общего ввода: [название]-[тип]. 
Пример единичного ввода: Жим лёжа-0
Пример множественного ввода: Жим лёжа-0;Становая тяга-0;Прыжки на скакалке-2;...
");
                    }
                    else if (data == "Abc-")
                    {
                        informationSet.Message.Should().Be(@$"Упражнение(я) не зафиксировано(ы)!
======================
Не удалось получить тип упражнения 'Abc'
======================

Сбросьте текущие упражнения, чтобы вернуться обратно или введите другое(ие) упражнение(й) для дня {builder.TestDay.Name.AddBoldAndQuotes()}

Формат общего ввода: [название]-[тип]. 
Пример единичного ввода: Жим лёжа-0
Пример множественного ввода: Жим лёжа-0;Становая тяга-0;Прыжки на скакалке-2;...
");
                    }
                    else if (data == "Abc-100")
                    {
                        informationSet.Message.Should().Be(@$"Упражнение(я) не зафиксировано(ы)!
======================
Указанный тип (100) упражнения 'Abc' не относится к допустимым
======================

Сбросьте текущие упражнения, чтобы вернуться обратно или введите другое(ие) упражнение(й) для дня {builder.TestDay.Name.AddBoldAndQuotes()}

Формат общего ввода: [название]-[тип]. 
Пример единичного ввода: Жим лёжа-0
Пример множественного ввода: Жим лёжа-0;Становая тяга-0;Прыжки на скакалке-2;...
");
                    }

                    informationSet.ButtonsSets.Should().Be((ButtonsSet.ResetTempDomains, ButtonsSet.None));

                    informationSet.AdditionalParameters.Should().NotBeNull();
                    KeyValuePair<string, string> item = informationSet.AdditionalParameters.First();
                    item.Should().NotBeNull();
                    item.Key.Should().Be("type");
                    item.Value.Should().Be("Exercise");
                }

                userContext.Navigation.QueryFrom.Should().Be(queryFrom);
                userContext.Navigation.MessageNavigationTarget.Should().Be(messageNavigationTarget);

                commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

                informationSet.ParseMode.Should().Be(ParseMode.Html);
            }
        }

        [Theory]
        [InlineData(false, false, "NoMatter")]
        [InlineData(false, false, "Start")]
        [InlineData(false, false, "Settings")]
        [InlineData(true, false, "NoMatter")]
        [InlineData(true, false, "Start")]
        [InlineData(true, false, "Settings")]
        [InlineData(false, true, "NoMatter")]
        [InlineData(false, true, "Start")]
        [InlineData(false, true, "Settings")]
        [InlineData(true, true, "NoMatter")]
        [InlineData(true, true, "Start")]
        [InlineData(true, true, "Settings")]
        public async Task GetInformationSet_WithAddExercisesNavigationTarget_ShouldReturnExpectedIInformationSet(bool hasAlreadyExistDomain, bool hasAlreadyExistTempDomain, string queryFromStr)
        {
            // Arrange
            QueryFrom queryFrom = Enum.Parse<QueryFrom>(queryFromStr);
            MessageNavigationTarget messageNavigationTarget = MessageNavigationTarget.AddExercises;

            builder.WithCycle();
            builder.WithDay();

            if (hasAlreadyExistDomain)
                builder.WithExercise("newTestExercise");
            else
                builder.WithExercise();

            UserContext userContext = commandHandlerTools.HandlerResult.CurrentUserContext;

            userContext.Navigation.SetMessageNavigationTarget(messageNavigationTarget);
            userContext.Navigation.SetQueryFrom(queryFrom);

            userContext.DataManager.SetCurrentDomain(builder.TestCycle.ToDTOCycle());
            userContext.DataManager.SetCurrentDomain(builder.TestDay.ToDTODay());

            string newExerciseName = "newTestExercise";

            if (hasAlreadyExistTempDomain)
            {
                userContext.DataManager.TryAddTempExercises([new DTOExercise() { Name = newExerciseName, Mode = 0, DayId = builder.TestDay.Id }], out string? errMess);
                errMess.Should().BeNullOrWhiteSpace();
            }

            string data = $"{newExerciseName}-0";
            MessageTextBuilder messageTextBuilder = new MessageTextBuilder(data);

            TextMessageCHTools textMessageCHTools = new TextMessageCHTools()
            {
                HandlerResult = commandHandlerTools.HandlerResult,
                MessageTextBuilder = messageTextBuilder
            };

            // Assert
            if ((hasAlreadyExistDomain || hasAlreadyExistTempDomain) && queryFrom == QueryFrom.NoMatter)
            {
                // Act
                Func<Task> func = async () => await textMessageCH.Process(textMessageCHTools, TestContext.Current.CancellationToken);

                ExceptionAssertions<NotImplementedException> exceptionAssertions = await func.Should().ThrowAsync<NotImplementedException>();
                exceptionAssertions.WithMessage($"Неожиданный CurrentUserContext.Navigation.QueryFrom: {queryFrom}");
            }
            else
            {
                // Act
                await textMessageCH.Process(textMessageCHTools, TestContext.Current.CancellationToken);

                IInformationSet? informationSet = commandHandlerTools.HandlerResult.InformationSet;
                informationSet.Should().NotBeNull();

                if (hasAlreadyExistDomain)
                {
                    if (queryFrom == QueryFrom.Start)
                    {
                        informationSet.Message.Should().Be(@$"Упражнение(я) не зафиксировано(ы)!
======================
В этом дне уже существует упражнение с названием {builder.TestExercise.Name.AddBoldAndQuotes()}
======================

Введите другое(ие) упражнение(й) для дня {builder.TestDay.Name.AddBoldAndQuotes()}

Формат общего ввода: [название]-[тип]. 
Пример единичного ввода: Жим лёжа-0
Пример множественного ввода: Жим лёжа-0;Становая тяга-0;Прыжки на скакалке-2;...
");
                        informationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.None));

                        informationSet.AdditionalParameters.Should().BeNull();
                    }
                    else if (queryFrom == QueryFrom.Settings)
                    {
                        informationSet.Message.Should().Be(@$"Упражнение(я) не зафиксировано(ы)!
======================
В этом дне уже существует упражнение с названием {builder.TestExercise.Name.AddBoldAndQuotes()}
======================

Сбросьте текущие упражнения, чтобы вернуться обратно или введите другое(ие) упражнение(й) для дня {builder.TestDay.Name.AddBoldAndQuotes()}

Формат общего ввода: [название]-[тип]. 
Пример единичного ввода: Жим лёжа-0
Пример множественного ввода: Жим лёжа-0;Становая тяга-0;Прыжки на скакалке-2;...
");
                        informationSet.ButtonsSets.Should().Be((ButtonsSet.ResetTempDomains, ButtonsSet.None));

                        informationSet.AdditionalParameters.Should().NotBeNull();
                        KeyValuePair<string, string> item = informationSet.AdditionalParameters.First();
                        item.Should().NotBeNull();
                        item.Key.Should().Be("type");
                        item.Value.Should().Be("Exercise");
                    }
                }
                else if (hasAlreadyExistTempDomain)
                {
                    if (queryFrom == QueryFrom.Start)
                    {
                        informationSet.Message.Should().Be(@$"Упражнение(я) не зафиксировано(ы)!
======================
В списке фиксаций уже существует упражнение с названием {newExerciseName.AddBoldAndQuotes()}
======================

Введите другое(ие) упражнение(й) для дня {builder.TestDay.Name.AddBoldAndQuotes()}

Формат общего ввода: [название]-[тип]. 
Пример единичного ввода: Жим лёжа-0
Пример множественного ввода: Жим лёжа-0;Становая тяга-0;Прыжки на скакалке-2;...
");
                        informationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.None));

                        informationSet.AdditionalParameters.Should().BeNull();
                    }
                    else if (queryFrom == QueryFrom.Settings)
                    {
                        informationSet.Message.Should().Be(@$"Упражнение(я) не зафиксировано(ы)!
======================
В списке фиксаций уже существует упражнение с названием {newExerciseName.AddBoldAndQuotes()}
======================

Сбросьте текущие упражнения, чтобы вернуться обратно или введите другое(ие) упражнение(й) для дня {builder.TestDay.Name.AddBoldAndQuotes()}

Формат общего ввода: [название]-[тип]. 
Пример единичного ввода: Жим лёжа-0
Пример множественного ввода: Жим лёжа-0;Становая тяга-0;Прыжки на скакалке-2;...
");
                        informationSet.ButtonsSets.Should().Be((ButtonsSet.ResetTempDomains, ButtonsSet.None));

                        informationSet.AdditionalParameters.Should().NotBeNull();
                        KeyValuePair<string, string> item = informationSet.AdditionalParameters.First();
                        item.Should().NotBeNull();
                        item.Key.Should().Be("type");
                        item.Value.Should().Be("Exercise");
                    }
                }
                else
                {
                    informationSet.Message.Should().Be(@$"Упражнение(я) зафиксировано(ы)
======================

Введите след. упражнение(я) для дня {builder.TestDay.Name.AddBoldAndQuotes()} либо нажмите ""Сохранить"" для сохранения зафиксированных упражнений
");
                    informationSet.ButtonsSets.Should().Be((ButtonsSet.SaveExercises, ButtonsSet.None));

                    informationSet.AdditionalParameters.Should().BeNull();
                }

                userContext.Navigation.QueryFrom.Should().Be(queryFrom);
                userContext.Navigation.MessageNavigationTarget.Should().Be(messageNavigationTarget);

                commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

                informationSet.ParseMode.Should().Be(ParseMode.Html);
            }
        }

        //FreeResult сломать в принципе невозможно в AddResultForExercise, поэтому в неудачных кейсах его нет
        //Timer удачно обработать в принципе невозможно в AddResultForExercise, поэтому в удачных кейсах его нет
        [Theory]
        [InlineData("Other", ExercisesMods.Count)]
        [InlineData("Other", ExercisesMods.WeightCount)]
        [InlineData("Other", ExercisesMods.Timer)]
        [InlineData("10 20", ExercisesMods.Count)]
        [InlineData("10 20; 30 40", ExercisesMods.WeightCount)]
        [InlineData("123", ExercisesMods.FreeResult)]
        public async Task GetInformationSet_WithAddResultForExerciseNavigationTarget_ShouldReturnExpectedIInformationSet(string data, ExercisesMods exercisesMods)
        {
            // Arrange
            MessageNavigationTarget messageNavigationTarget = MessageNavigationTarget.AddResultForExercise;

            builder.WithCycle();
            builder.WithDay();
            builder.WithExercise(mode: exercisesMods);

            UserContext userContext = commandHandlerTools.HandlerResult.CurrentUserContext;

            userContext.Navigation.SetMessageNavigationTarget(messageNavigationTarget);
            userContext.Navigation.SetQueryFrom(QueryFrom.NoMatter);

            userContext.DataManager.SetCurrentDomain(builder.TestCycle.ToDTOCycle());
            userContext.DataManager.SetCurrentDomain(builder.TestDay.ToDTODay());
            userContext.DataManager.SetCurrentDomain(builder.TestExercise.ToDTOExercise());

            MessageTextBuilder messageTextBuilder = new MessageTextBuilder(data);

            TextMessageCHTools textMessageCHTools = new TextMessageCHTools()
            {
                HandlerResult = commandHandlerTools.HandlerResult,
                MessageTextBuilder = messageTextBuilder
            };

            // Act
            await textMessageCH.Process(textMessageCHTools, TestContext.Current.CancellationToken);

            IInformationSet? informationSet = commandHandlerTools.HandlerResult.InformationSet;
            informationSet.Should().NotBeNull();

            // Assert
            if (data != "Other")
            {
                informationSet.Message.Should().Be(@$"Подход(ы) зафиксирован(ы)
======================

Введите результат след. подхода для упражения {builder.TestExercise.Name.AddBoldAndQuotes()}
либо нажмите ""Сохранить"" для сохранения указанных подходов
");

                informationSet.ButtonsSets.Should().Be((ButtonsSet.SaveResultsExercise, ButtonsSet.None));
            }
            else
            {
                string title, content;

                if (exercisesMods == ExercisesMods.Count)
                {
                    title = "Указанное количество повторений не является цифрой";
                    content = CommonConsts.ResultExercise.InputFormatExerciseResultCount;
                }
                else if (exercisesMods == ExercisesMods.WeightCount)
                {
                    title = "Некорректный ввод. Ожидаемое кол-во аргументов больше 2 для упражнения с типом \"WeightCount\"";
                    content = CommonConsts.ResultExercise.InputFormatExerciseResultWeightCount;
                }
                else
                {
                    title = "Неподдерживаемый тип упражнения: \"Timer\"";
                    content = CommonConsts.ResultExercise.InputFormatExerciseResultTimer;
                }

                informationSet.Message.Should().Be(@$"{title}
======================
{content}
======================

Сбросьте текущие результаты, чтобы вернуться обратно или введите результат заново для упражения {builder.TestExercise.Name.AddBoldAndQuotes()}
");

                informationSet.ButtonsSets.Should().Be((ButtonsSet.ResetResultsExercise, ButtonsSet.None));
            }

            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
            userContext.Navigation.MessageNavigationTarget.Should().Be(messageNavigationTarget);

            commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            informationSet.ParseMode.Should().Be(ParseMode.Html);
            informationSet.AdditionalParameters.Should().BeNull();
        }

        [Fact]
        public async Task GetInformationSet_WithAddCommentForExerciseTimerNavigationTarget_ShouldReturnExpectedIInformationSet()
        {
            // Arrange
            string freeResult = "Abc";
            string data = "123";
            
            MessageNavigationTarget messageNavigationTarget = MessageNavigationTarget.AddCommentForExerciseTimer;

            builder.WithCycle();
            builder.WithDay();
            builder.WithExercise();

            UserContext userContext = commandHandlerTools.HandlerResult.CurrentUserContext;

            userContext.Navigation.SetMessageNavigationTarget(messageNavigationTarget);
            userContext.Navigation.SetQueryFrom(QueryFrom.NoMatter);

            userContext.DataManager.SetCurrentDomain(builder.TestCycle.ToDTOCycle());
            userContext.DataManager.SetCurrentDomain(builder.TestDay.ToDTODay());
            userContext.DataManager.SetCurrentDomain(builder.TestExercise.ToDTOExercise());

            userContext.DataManager.AddTempResultsExercise([new DTOResultExercise() { ExerciseId = builder.TestExercise .Id, FreeResult = freeResult }]);

            MessageTextBuilder messageTextBuilder = new MessageTextBuilder(data);

            TextMessageCHTools textMessageCHTools = new TextMessageCHTools()
            {
                HandlerResult = commandHandlerTools.HandlerResult,
                MessageTextBuilder = messageTextBuilder
            };

            userContext.DataManager.CurrentExercise.ThrowIfNull().ResultsExercise.Should().BeEmpty();

            // Act
            await textMessageCH.Process(textMessageCHTools, TestContext.Current.CancellationToken);

            IInformationSet? informationSet = commandHandlerTools.HandlerResult.InformationSet;
            informationSet.Should().NotBeNull();

            // Assert
            userContext.DataManager.CurrentExercise.ThrowIfNull().ResultsExercise.Should().HaveCount(1);

            userContext.DataManager.CurrentExercise.ThrowIfNull().ResultsExercise.First().ExerciseId.Should().Be(builder.TestExercise.Id);

            userContext.DataManager.TempResultsExercise.Should().BeNull();

            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

            informationSet.Message.Should().Be(@$"<b>{freeResult} / {data}</b>
======================
Введённые данные сохранены
======================

Выберите упражнение или посмотрите предыдущие результаты дня {userContext.DataManager.CurrentDay.ThrowIfNull().Name.AddBoldAndQuotes()}
");

            informationSet.ButtonsSets.Should().Be((ButtonsSet.ExercisesListWithLastWorkoutForDay, ButtonsSet.DaysListWithLastWorkout));

            userContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);

            commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            informationSet.ParseMode.Should().Be(ParseMode.Html);
            informationSet.AdditionalParameters.Should().BeNull();
        }

        [Theory]
        [InlineData(false, "ChangeNameCycle", "NoMatter")]
        [InlineData(false, "ChangeNameCycle", "Start")]
        [InlineData(false, "ChangeNameCycle", "Settings")]
        [InlineData(false, "ChangeNameDay", "NoMatter")]
        [InlineData(false, "ChangeNameDay", "Start")]
        [InlineData(false, "ChangeNameDay", "Settings")]
        [InlineData(false, "ChangeNameExercise", "NoMatter")]
        [InlineData(false, "ChangeNameExercise", "Start")]
        [InlineData(false, "ChangeNameExercise", "Settings")]
        [InlineData(true, "ChangeNameCycle", "NoMatter")]
        [InlineData(true, "ChangeNameCycle", "Start")]
        [InlineData(true, "ChangeNameCycle", "Settings")]
        [InlineData(true, "ChangeNameDay", "NoMatter")]
        [InlineData(true, "ChangeNameDay", "Start")]
        [InlineData(true, "ChangeNameDay", "Settings")]
        [InlineData(true, "ChangeNameExercise", "NoMatter")]
        [InlineData(true, "ChangeNameExercise", "Start")]
        [InlineData(true, "ChangeNameExercise", "Settings")]
        public async Task GetInformationSet_WithChangeNameDomainNavigationTarget_ShouldReturnExpectedIInformationSet(bool hasAlreadyExistDomain, string messageNavigationTargetStr, string queryFromStr)
        {
            // Поднимаем зависимости локально, чтобы можно было регулировать наполнение билдера

            // Arrange
            MessageNavigationTarget messageNavigationTarget = Enum.Parse<MessageNavigationTarget>(messageNavigationTargetStr);
            QueryFrom queryFrom = Enum.Parse<QueryFrom>(queryFromStr);
            string data = "NewName";

            if (hasAlreadyExistDomain)
            {
                if (messageNavigationTarget == MessageNavigationTarget.ChangeNameCycle)
                {
                    builder.WithCycle(name: "NewName");
                    builder.WithDay();
                    builder.WithExercise();

                    builder.TestCycle.Name.Should().Be(data);
                }
                else if (messageNavigationTarget == MessageNavigationTarget.ChangeNameDay)
                {
                    builder.WithCycle();
                    builder.WithDay(name: "NewName");
                    builder.WithExercise();

                    builder.TestDay.Name.Should().Be(data);
                }
                else if (messageNavigationTarget == MessageNavigationTarget.ChangeNameExercise)
                {
                    builder.WithCycle();
                    builder.WithDay();
                    builder.WithExercise(name: "NewName");

                    builder.TestExercise.Name.Should().Be(data);
                }
            }
            else
            {
                builder.WithCycle();
                builder.WithDay();
                builder.WithExercise();

                builder.TestCycle.Name.Should().NotBe(data);
                builder.TestDay.Name.Should().NotBe(data);
                builder.TestExercise.Name.Should().NotBe(data);
            }

            CommandHandlerTools localCommandHandlerTools = GetLocalCommandHandlerTools();
            UserContext localUserContext = localCommandHandlerTools.HandlerResult.CurrentUserContext;

            localUserContext.Navigation.SetMessageNavigationTarget(messageNavigationTarget);
            localUserContext.Navigation.SetQueryFrom(queryFrom);

            localUserContext.DataManager.SetCurrentDomain(builder.TestCycle.ToDTOCycle());
            localUserContext.DataManager.SetCurrentDomain(builder.TestDay.ToDTODay());
            localUserContext.DataManager.SetCurrentDomain(builder.TestExercise.ToDTOExercise());

            MessageTextBuilder messageTextBuilder = new MessageTextBuilder(data);

            TextMessageCHTools textMessageCHTools = new TextMessageCHTools()
            {
                HandlerResult = localCommandHandlerTools.HandlerResult,
                MessageTextBuilder = messageTextBuilder
            };

            if (!hasAlreadyExistDomain)
            {
                localUserContext.DataManager.CurrentCycle.ThrowIfNull().Name.Should().NotBe(data);
                localUserContext.DataManager.CurrentDay.ThrowIfNull().Name.Should().NotBe(data);
                localUserContext.DataManager.CurrentExercise.ThrowIfNull().Name.Should().NotBe(data);
            }

            if (queryFrom == QueryFrom.NoMatter && hasAlreadyExistDomain)
            {
                // Act
                Func<Task> func = async () => await textMessageCH.Process(textMessageCHTools, TestContext.Current.CancellationToken);

                // Assert
                ExceptionAssertions<NotImplementedException> exceptionAssertions = await func.Should().ThrowAsync<NotImplementedException>();
                exceptionAssertions.WithMessage($"Неожиданный CurrentUserContext.Navigation.QueryFrom: {queryFrom}");
            }
            else
            {
                // Act
                await textMessageCH.Process(textMessageCHTools, TestContext.Current.CancellationToken);

                IInformationSet? informationSet = localCommandHandlerTools.HandlerResult.InformationSet;
                informationSet.Should().NotBeNull();

                // Assert
                if (hasAlreadyExistDomain)
                {
                    if (messageNavigationTarget == MessageNavigationTarget.ChangeNameCycle)
                    {
                        informationSet.Message.Should().Be(@$"Ошибка при добавлении названия!
======================
Цикл с названием {data.AddBoldAndQuotes()} уже существует
======================

Ввведите другое название тренировочного цикла
");

                        if (queryFrom == QueryFrom.Start)
                        {
                            informationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.None));
                        }
                        else if (queryFrom == QueryFrom.Settings)
                        {
                            informationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.SettingCycles));
                        }
                    }
                    else if (messageNavigationTarget == MessageNavigationTarget.ChangeNameDay)
                    {
                        informationSet.Message.Should().Be(@$"Ошибка при сохранении!
======================
В этом цикле уже существует день с названием {data.AddBoldAndQuotes()}
======================

Ввведите другое название дня для цикла {builder.TestCycle.Name.AddBoldAndQuotes()}
");

                        if (queryFrom == QueryFrom.Start)
                        {
                            informationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.None));
                        }
                        else if (queryFrom == QueryFrom.Settings)
                        {
                            informationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.SettingDays));
                        }
                    }
                    else if (messageNavigationTarget == MessageNavigationTarget.ChangeNameExercise)
                    {
                        informationSet.Message.Should().Be(@$"Ошибка при сохранении!
======================
В этом дне уже существует упражнение с названием {data.AddBoldAndQuotes()}
======================

Введите другое(ие) название(я) упражнение(ий) для дня {builder.TestDay.Name.AddBoldAndQuotes()}
");

                        if (queryFrom == QueryFrom.Start)
                        {
                            informationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.None));
                        }
                        else if (queryFrom == QueryFrom.Settings)
                        {
                            informationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.SettingExercises));
                        }
                    }

                    localUserContext.Navigation.MessageNavigationTarget.Should().Be(messageNavigationTarget);
                }
                else
                {
                    if (messageNavigationTarget == MessageNavigationTarget.ChangeNameCycle)
                    {
                        localUserContext.DataManager.CurrentCycle.ThrowIfNull().Name.Should().Be(data);

                        informationSet.Message.Should().Be(@$"Название цикла сохранено!");

                        informationSet.ButtonsSets.Should().Be((ButtonsSet.SettingCycle, ButtonsSet.CyclesList));
                    }
                    else if (messageNavigationTarget == MessageNavigationTarget.ChangeNameDay)
                    {
                        localUserContext.DataManager.CurrentDay.ThrowIfNull().Name.Should().Be(data);

                        informationSet.Message.Should().Be(@$"Название дня сохранено!
======================

Выберите интересующую настройку для указанного дня
");

                        informationSet.ButtonsSets.Should().Be((ButtonsSet.SettingDay, ButtonsSet.DaysList));
                    }
                    else if (messageNavigationTarget == MessageNavigationTarget.ChangeNameExercise)
                    {
                        localUserContext.DataManager.CurrentExercise.ThrowIfNull().Name.Should().Be(data);

                        informationSet.Message.Should().Be(@$"Название упражнения сохранено!
======================

Выберите интересующую настройку для указанного упражнения
");

                        informationSet.ButtonsSets.Should().Be((ButtonsSet.SettingExercise, ButtonsSet.ExercisesList));
                    }

                    localUserContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);
                }

                localUserContext.Navigation.QueryFrom.Should().Be(queryFrom);

                localCommandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

                informationSet.ParseMode.Should().Be(ParseMode.Html);
                informationSet.AdditionalParameters.Should().BeNull();
            }
        }

        [Theory]
        [InlineData(false, "Other")]
        [InlineData(true, "Other")]
        [InlineData(false, "02.06.2020")]
        [InlineData(true, "02.06.2020")]
        public async Task GetInformationSet_WithFindResultsByDateNavigationTarget_ShouldReturnExpectedIInformationSet(bool isNeedFindByCurrentDay, string data)
        {
            // Поднимаем зависимости локально, чтобы можно было регулировать есть цикл активный или нет

            // Arrange
            if (isNeedFindByCurrentDay)
                builder.WithCycle();
            else
                builder.WithCycle(isActive: true);

            builder.WithDay();
            builder.WithExercise();

            if (data != "Other")
            {
                ResultExercise resultExercise1 = new ResultExercise()
                {
                    DateTime = new DateTime(2020, 6, 2),
                    ExerciseId = builder.TestExercise.Id,
                    Count = 10
                };

                entityContext.Add(resultExercise1);
                entityContext.SaveChanges();
            }

            QueryFrom queryFrom = QueryFrom.NoMatter;

            MessageNavigationTarget messageNavigationTarget = isNeedFindByCurrentDay 
                ? MessageNavigationTarget.FindResultsByDateInDay
                : MessageNavigationTarget.FindResultsByDate;

            CommandHandlerTools localCommandHandlerTools = GetLocalCommandHandlerTools();
            UserContext localUserContext = localCommandHandlerTools.HandlerResult.CurrentUserContext;

            localUserContext.Navigation.SetMessageNavigationTarget(messageNavigationTarget);
            localUserContext.Navigation.SetQueryFrom(queryFrom);

            localUserContext.DataManager.SetCurrentDomain(builder.TestCycle.ToDTOCycle());
            localUserContext.DataManager.SetCurrentDomain(builder.TestDay.ToDTODay());
            localUserContext.DataManager.SetCurrentDomain(builder.TestExercise.ToDTOExercise());

            MessageTextBuilder messageTextBuilder = new MessageTextBuilder(data);

            TextMessageCHTools textMessageCHTools = new TextMessageCHTools()
            {
                HandlerResult = localCommandHandlerTools.HandlerResult,
                MessageTextBuilder = messageTextBuilder
            };

            // Act
            await textMessageCH.Process(textMessageCHTools, TestContext.Current.CancellationToken);

            IInformationSet? informationSet = localCommandHandlerTools.HandlerResult.InformationSet;
            informationSet.Should().NotBeNull();

            // Assert
            if (data == "Other")
            {
                informationSet.Message.Should().Be(@$"Не удалось получить дату из сообщения 'Other', для корректного поиска придерживайтесь допустимого формата
======================
{CommonConsts.Exercise.FindResultsByDateFormat}
======================

Введите дату искомой тренировки
");
                if (isNeedFindByCurrentDay)
                    informationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.ExercisesListWithLastWorkoutForDay));
                else
                    informationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.DaysListWithLastWorkout));

                localUserContext.Navigation.MessageNavigationTarget.Should().Be(messageNavigationTarget);
            }
            else
            {
                if (isNeedFindByCurrentDay)
                {
                    informationSet.Message.Should().Be(@$"Найденная тренировка:
======================
Дата: {data}
Упражнение: {builder.TestExercise.Name.AddBoldAndQuotes()}
Повторения: (10)
======================

Выберите упражнение или посмотрите предыдущие результаты дня {builder.TestDay.Name.AddBoldAndQuotes()} ({builder.TestCycle.Name.AddBold()})
");

                    informationSet.ButtonsSets.Should().Be((ButtonsSet.ExercisesListWithLastWorkoutForDay, ButtonsSet.DaysListWithLastWorkout));
                }
                else
                {
                    informationSet.Message.Should().Be(@$"Найденная тренировка:
======================
Дата: {data}
Упражнение: {builder.TestExercise.Name.AddBoldAndQuotes()}
Повторения: (10)
======================

Выберите тренировочный день или посмотрите предыдущие результаты из цикла {builder.TestCycle.Name.AddBoldAndQuotes()}
");

                    informationSet.ButtonsSets.Should().Be((ButtonsSet.DaysListWithLastWorkout, ButtonsSet.Main));
                }

                localUserContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);
            }

            localUserContext.Navigation.QueryFrom.Should().Be(queryFrom);

            localCommandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            informationSet.ParseMode.Should().Be(ParseMode.Html);
            informationSet.AdditionalParameters.Should().BeNull();
        }

        [Theory]
        [InlineData(false, "Other")]
        [InlineData(true, "Other")]
        [InlineData(false, "9999")]
        [InlineData(true, "9999")]
        [InlineData(false, "1")]
        [InlineData(true, "1")]
        public async Task GetInformationSet_WithFindLogByIDNavigationTarget_ShouldReturnExpectedIInformationSet(bool byEventID, string data)
        {
            // Arrange
            if (data == "1")
            {
                Log log;

                if (byEventID)
                    log = new Log() { LogLevel = LogLevel.Information.ToString(), Message = "12", SourceContext = "Tests", EventID = int.Parse(data) };
                else
                    log = new Log() { LogLevel = LogLevel.Information.ToString(), Message = "123", SourceContext = "Tests" };

                entityContext.Logs.Add(log);
                entityContext.SaveChanges();
            }

            QueryFrom queryFrom = QueryFrom.NoMatter;

            MessageNavigationTarget messageNavigationTarget = byEventID
                ? MessageNavigationTarget.FindLogByEventID
                : MessageNavigationTarget.FindLogByID;

            UserContext userContext = commandHandlerTools.HandlerResult.CurrentUserContext;

            userContext.Navigation.SetMessageNavigationTarget(messageNavigationTarget);
            userContext.Navigation.SetQueryFrom(queryFrom);

            MessageTextBuilder messageTextBuilder = new MessageTextBuilder(data);

            TextMessageCHTools textMessageCHTools = new TextMessageCHTools()
            {
                HandlerResult = commandHandlerTools.HandlerResult,
                MessageTextBuilder = messageTextBuilder
            };

            string identifierType = byEventID
                             ? "eventId"
                             : "Id";

            // Act
            await textMessageCH.Process(textMessageCHTools, TestContext.Current.CancellationToken);

            IInformationSet? informationSet = commandHandlerTools.HandlerResult.InformationSet;
            informationSet.Should().NotBeNull();

            // Assert
            if (data == "Other")
            {
                informationSet.Message.Should().Be(@$"Передан некорректный {identifierType}: ""<b>Other</b>""
======================

Выберите интересующее действие
");
                informationSet.ParseMode.Should().Be(ParseMode.Html);
            }
            else if (data == "15")
            {
                informationSet.Message.Should().Be(@$"Не удалось найти лог с {identifierType}: {data.ToString().AddBoldAndQuotes()}
======================

Выберите интересующее действие
");
                informationSet.ParseMode.Should().Be(ParseMode.Html);
            }
            else if (data == "1")
            {
                if (byEventID)
                {
                    informationSet.Message.Should().Be(@$"Найденный лог:
======================
[1] [Information] [1] [01.01.0001 03:00:00] [Null] [Tests]:
12
======================

Выберите интересующее действие
");
                }
                else
                {
                    informationSet.Message.Should().Be(@$"Найденный лог:
======================
[1] [Information] [] [01.01.0001 03:00:00] [Null] [Tests]:
123
======================

Выберите интересующее действие
");
                }

                informationSet.ParseMode.Should().Be(ParseMode.None);
            }

            userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);
            userContext.Navigation.QueryFrom.Should().Be(queryFrom);

            commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            informationSet.ButtonsSets.Should().Be((ButtonsSet.AdminLogs, ButtonsSet.Admin));

            informationSet.AdditionalParameters.Should().BeNull();
        }

        [Theory]
        [InlineData("Other-Bad-Arguments")]
        [InlineData("22-NotFoundUser")]
        [InlineData("@NotFoundUser-text")]
        [InlineData("1-text")]
        [InlineData("@TestUsername-text")]
        public async Task GetInformationSet_WithSendMessageToUserNavigationTarget_ShouldReturnExpectedIInformationSet(string data)
        {
            // Arrange
            string[] parameters = data.Split("-", StringSplitOptions.RemoveEmptyEntries);

            string userIdentity = parameters[0];
            string text = parameters[1];

            QueryFrom queryFrom = QueryFrom.NoMatter;
            MessageNavigationTarget messageNavigationTarget = MessageNavigationTarget.SendMessageToUser;

            UserContext userContext = commandHandlerTools.HandlerResult.CurrentUserContext;

            userContext.Navigation.SetMessageNavigationTarget(messageNavigationTarget);
            userContext.Navigation.SetQueryFrom(queryFrom);

            MessageTextBuilder messageTextBuilder = new MessageTextBuilder(data);

            TextMessageCHTools textMessageCHTools = new TextMessageCHTools()
            {
                HandlerResult = commandHandlerTools.HandlerResult,
                MessageTextBuilder = messageTextBuilder
            };

            // Act
            await textMessageCH.Process(textMessageCHTools, TestContext.Current.CancellationToken);

            IInformationSet? informationSet = commandHandlerTools.HandlerResult.InformationSet;
            informationSet.Should().NotBeNull();

            // Assert
            if (data == "Other-Bad-Arguments")
            {
                informationSet.Message.Should().Be(@$"Некорректные параметры для отправки сообщения пользователю
======================
Пример: @TestUser-Тест
======================

Введите параметры повторно
");
                informationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.AdminUsers));

                botResponseSenderMock.Verify(x => x.SendSimpleNotification(It.IsAny<long>(), It.IsAny<string>(), TestContext.Current.CancellationToken), Times.Never);
            }
            else if (data.Contains("NotFoundUser"))
            {
                informationSet.Message.Should().Be(@$"Пользователь {userIdentity.AddBoldAndQuotes()} не найден!
======================

Введите параметры для поиска другого пользователя
");

                informationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.AdminUsers));

                botResponseSenderMock.Verify(x => x.SendSimpleNotification(It.IsAny<long>(), It.IsAny<string>(), TestContext.Current.CancellationToken), Times.Never);
            }
            else
            {
                informationSet.Message.Should().Be(@$"Сообщение отправлено пользователю {userIdentity.AddBoldAndQuotes()}
======================

Выберите интересующее действие
");
                informationSet.ButtonsSets.Should().Be((ButtonsSet.AdminUsers, ButtonsSet.Admin));

                botResponseSenderMock.Verify(x => x.SendSimpleNotification(It.IsAny<long>(), It.IsAny<string>(), TestContext.Current.CancellationToken), Times.Once);
            }

            userContext.Navigation.MessageNavigationTarget.Should().Be(messageNavigationTarget);
            userContext.Navigation.QueryFrom.Should().Be(queryFrom);

            commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            informationSet.ParseMode.Should().Be(ParseMode.Html);
            informationSet.AdditionalParameters.Should().BeNull();
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task GetInformationSet_WithMassiveSendMessagesToUsersNavigationTarget_ShouldReturnExpectedIInformationSet(bool isNeedFromDB)
        {
            // Arrange
            string data = "SomeText";

            if (isNeedFromDB)
            {
                UserInformation newUserInformation = new UserInformation() { FirstName = "NewUserInfo", Username = "@NewUserInfo", TimeZoneId = "Europe/Moscow" };
                await entityContext.UsersInformation.AddAsync(newUserInformation, TestContext.Current.CancellationToken);
                await entityContext.SaveChangesAsync(TestContext.Current.CancellationToken);
            }
            else
                this.contextKeeperMock.Setup(x => x.GetUserIdsFromUserContexts(It.IsAny<CancellationToken>())).ReturnsAsync([1, 2]);

            QueryFrom queryFrom = QueryFrom.NoMatter;

            MessageNavigationTarget messageNavigationTarget = isNeedFromDB 
                ? MessageNavigationTarget.SendMessagesToAllUsers
                : MessageNavigationTarget.SendMessagesToActiveUsers;

            UserContext userContext = commandHandlerTools.HandlerResult.CurrentUserContext;

            userContext.Navigation.SetMessageNavigationTarget(messageNavigationTarget);
            userContext.Navigation.SetQueryFrom(queryFrom);

            MessageTextBuilder messageTextBuilder = new MessageTextBuilder(data);

            TextMessageCHTools textMessageCHTools = new TextMessageCHTools()
            {
                HandlerResult = commandHandlerTools.HandlerResult,
                MessageTextBuilder = messageTextBuilder
            };

            // Act
            await textMessageCH.Process(textMessageCHTools, TestContext.Current.CancellationToken);

            IInformationSet? informationSet = commandHandlerTools.HandlerResult.InformationSet;
            informationSet.Should().NotBeNull();

            // Assert
            informationSet.Message.Should().Be(@$"Сообщение отправлено {2} пользователям
======================

Выберите интересующее действие
");
            informationSet.ButtonsSets.Should().Be((ButtonsSet.AdminUsers, ButtonsSet.Admin));

            botResponseSenderMock.Verify(x => x.SendSimpleNotification(It.IsAny<long>(), It.IsAny<string>(), TestContext.Current.CancellationToken), Times.Exactly(2));

            userContext.Navigation.MessageNavigationTarget.Should().Be(messageNavigationTarget);
            userContext.Navigation.QueryFrom.Should().Be(queryFrom);

            commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            informationSet.ParseMode.Should().Be(ParseMode.Html);
            informationSet.AdditionalParameters.Should().BeNull();
        }

        [Theory]
        [InlineData("Other-Bad-Arguments")]
        [InlineData("22-wl")]
        [InlineData("22-bl")]
        [InlineData("@NotFoundUser-wl")]
        [InlineData("@NotFoundUser-bl")]
        [InlineData("1-wl")]
        [InlineData("1-bl")]
        [InlineData("@TestUsername-wl")]
        [InlineData("@TestUsername-bl")]
        public async Task GetInformationSet_WithChangeUserStateNavigationTarget_ShouldReturnExpectedIInformationSet(string data)
        {
            // Arrange
            string[] parameters = data.Split("-", StringSplitOptions.RemoveEmptyEntries);

            string userIdentity = parameters[0];
            string text = parameters[1];

            QueryFrom queryFrom = QueryFrom.NoMatter;
            MessageNavigationTarget messageNavigationTarget = MessageNavigationTarget.ChangeUserState;

            UserContext userContext = commandHandlerTools.HandlerResult.CurrentUserContext;

            userContext.Navigation.SetMessageNavigationTarget(messageNavigationTarget);
            userContext.Navigation.SetQueryFrom(queryFrom);

            MessageTextBuilder messageTextBuilder = new MessageTextBuilder(data);

            contextKeeperMock.Setup(x => x.GetUserContext(builder.TestUserInformation.UserId, It.IsAny<CancellationToken>())).ReturnsAsync(userContext);

            userContext.UserInformation.WhiteList.Should().BeFalse();
            userContext.UserInformation.BlackList.Should().BeFalse();

            builder.TestUserInformation.WhiteList.Should().BeFalse();
            builder.TestUserInformation.BlackList.Should().BeFalse();

            TextMessageCHTools textMessageCHTools = new TextMessageCHTools()
            {
                HandlerResult = commandHandlerTools.HandlerResult,
                MessageTextBuilder = messageTextBuilder
            };

            // Act
            await textMessageCH.Process(textMessageCHTools, TestContext.Current.CancellationToken);

            IInformationSet? informationSet = commandHandlerTools.HandlerResult.InformationSet;
            informationSet.Should().NotBeNull();

            // Assert
            if (data == "Other-Bad-Arguments")
            {
                informationSet.Message.Should().Be(@$"Некорректные параметры для изменения состояния пользователя
======================
Пример: @TestUser-bl
======================

Введите параметры повторно
");
                informationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.AdminUsers));

                userContext.UserInformation.WhiteList.Should().BeFalse();
                userContext.UserInformation.BlackList.Should().BeFalse();

                builder.TestUserInformation.WhiteList.Should().BeFalse();
                builder.TestUserInformation.BlackList.Should().BeFalse();
            }
            else if (data.Contains("22") || data.Contains("NotFoundUser"))
            {
                informationSet.Message.Should().Be(@$"Пользователь {userIdentity.AddBoldAndQuotes()} не найден!
======================

Введите параметры для поиска другого пользователя
");

                informationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.AdminUsers));

                userContext.UserInformation.WhiteList.Should().BeFalse();
                userContext.UserInformation.BlackList.Should().BeFalse();

                builder.TestUserInformation.WhiteList.Should().BeFalse();
                builder.TestUserInformation.BlackList.Should().BeFalse();
            }
            else if (data.Contains("1") || data.Contains("TestUsername"))
            {
                if (text == "bl")
                {
                    informationSet.Message.Should().Be(@$"BlackList для {builder.TestUserInformation.Username.AddBoldAndQuotes()} ({builder.TestUserInformation.UserId}) установлен в: {builder.TestUserInformation.BlackList.ToString().AddBold()}
======================

Выберите интересующее действие
");
                    userContext.UserInformation.WhiteList.Should().BeFalse();
                    userContext.UserInformation.BlackList.Should().BeTrue();

                    builder.TestUserInformation.WhiteList.Should().BeFalse();
                    builder.TestUserInformation.BlackList.Should().BeTrue();
                }
                else if (text == "wl")
                {
                    informationSet.Message.Should().Be(@$"WhiteList для {builder.TestUserInformation.Username.AddBoldAndQuotes()} ({builder.TestUserInformation.UserId}) установлен в: {builder.TestUserInformation.WhiteList.ToString().AddBold()}
======================

Выберите интересующее действие
");
                    userContext.UserInformation.WhiteList.Should().BeTrue();
                    userContext.UserInformation.BlackList.Should().BeFalse();

                    builder.TestUserInformation.WhiteList.Should().BeTrue();
                    builder.TestUserInformation.BlackList.Should().BeFalse();
                }

                informationSet.ButtonsSets.Should().Be((ButtonsSet.AdminUsers, ButtonsSet.Admin));
            }

            userContext.Navigation.MessageNavigationTarget.Should().Be(messageNavigationTarget);
            userContext.Navigation.QueryFrom.Should().Be(queryFrom);

            commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            informationSet.ParseMode.Should().Be(ParseMode.Html);
            informationSet.AdditionalParameters.Should().BeNull();
        }

        [Theory]
        [InlineData("Other-Bad-Arguments")]
        [InlineData("22-true")]
        [InlineData("22-false")]
        [InlineData("@NotFoundUser-true")]
        [InlineData("@NotFoundUser-false")]
        [InlineData("1-true")]
        [InlineData("1-false")]
        [InlineData("@TestUsername-true")]
        [InlineData("@TestUsername-false")]
        public async Task GetInformationSet_WithChangeUserLimitsModsNavigationTarget_ShouldReturnExpectedIInformationSet(string data)
        {
            // Arrange
            string[] parameters = data.Split("-", StringSplitOptions.RemoveEmptyEntries);

            string userIdentity = parameters[0];
            string text = parameters[1];

            QueryFrom queryFrom = QueryFrom.NoMatter;
            MessageNavigationTarget messageNavigationTarget = MessageNavigationTarget.ChangeUserLimitsMods;

            UserContext userContext = commandHandlerTools.HandlerResult.CurrentUserContext;

            userContext.Navigation.SetMessageNavigationTarget(messageNavigationTarget);
            userContext.Navigation.SetQueryFrom(queryFrom);

            MessageTextBuilder messageTextBuilder = new MessageTextBuilder(data);

            contextKeeperMock.Setup(x => x.GetUserContext(builder.TestUserInformation.UserId, It.IsAny<CancellationToken>())).ReturnsAsync(userContext);

            TextMessageCHTools textMessageCHTools = new TextMessageCHTools()
            {
                HandlerResult = commandHandlerTools.HandlerResult,
                MessageTextBuilder = messageTextBuilder
            };

            // Act
            await textMessageCH.Process(textMessageCHTools, TestContext.Current.CancellationToken);

            IInformationSet? informationSet = commandHandlerTools.HandlerResult.InformationSet;
            informationSet.Should().NotBeNull();

            // Assert
            if (data == "Other-Bad-Arguments")
            {
                informationSet.Message.Should().Be(@$"Некорректные параметры для изменения режима лимитов пользователя
======================
Пример: @TestUser-true
======================

Введите параметры повторно
");
                informationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.AdminUsers));

                userContext.UserInformation.WhiteList.Should().BeFalse();
                userContext.UserInformation.BlackList.Should().BeFalse();

                builder.TestUserInformation.WhiteList.Should().BeFalse();
                builder.TestUserInformation.BlackList.Should().BeFalse();
            }
            else if (data.Contains("22") || data.Contains("NotFoundUser"))
            {
                informationSet.Message.Should().Be(@$"Пользователь {userIdentity.AddBoldAndQuotes()} не найден!
======================

Введите параметры для поиска другого пользователя
");

                informationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.AdminUsers));

                userContext.UserInformation.WhiteList.Should().BeFalse();
                userContext.UserInformation.BlackList.Should().BeFalse();

                builder.TestUserInformation.WhiteList.Should().BeFalse();
                builder.TestUserInformation.BlackList.Should().BeFalse();
            }
            else if (data.Contains("1") || data.Contains("TestUsername"))
            {
                if (text == "true")
                {
                    informationSet.Message.Should().Be(@$"Лимиты для пользователя {userContext.UserInformation.Username.AddBoldAndQuotes()} ({userContext.UserInformation.UserId}) отключены: {"True".AddBold()}
======================

Выберите интересующее действие
");
                    limitsKeeperMock.Verify(x => x.SetUserTimeLimitsDisabled(1, true, TestContext.Current.CancellationToken), Times.Once);
                }
                else if (text == "false")
                {
                    informationSet.Message.Should().Be(@$"Лимиты для пользователя {userContext.UserInformation.Username.AddBoldAndQuotes()} ({userContext.UserInformation.UserId}) отключены: {"False".AddBold()}
======================

Выберите интересующее действие
");
                    limitsKeeperMock.Verify(x => x.SetUserTimeLimitsDisabled(1, false, TestContext.Current.CancellationToken), Times.Once);
                }

                informationSet.ButtonsSets.Should().Be((ButtonsSet.AdminUsers, ButtonsSet.Admin));
            }

            userContext.Navigation.MessageNavigationTarget.Should().Be(messageNavigationTarget);
            userContext.Navigation.QueryFrom.Should().Be(queryFrom);

            commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            informationSet.ParseMode.Should().Be(ParseMode.Html);
            informationSet.AdditionalParameters.Should().BeNull();
        }

        [Theory]
        //[InlineData("")] // Невозможно затестить, т.к. MessageTextBuilder не допускает пустой строки
        [InlineData("22")]
        [InlineData("@NotFoundUser")]
        [InlineData("1")]
        [InlineData("@TestUsername")]
        [InlineData("@TestUsername2")]
        public async Task GetInformationSet_WithDeleteUserNavigationTarget_ShouldReturnExpectedIInformationSet(string data)
        {
            // Arrange
            QueryFrom queryFrom = QueryFrom.NoMatter;
            MessageNavigationTarget messageNavigationTarget = MessageNavigationTarget.DeleteUser;

            if (data == "@TestUsername2")
            {
                builder.WithUserInformation(username: data, userId: 2);
            }

            UserContext userContext = commandHandlerTools.HandlerResult.CurrentUserContext;

            userContext.Navigation.SetMessageNavigationTarget(messageNavigationTarget);
            userContext.Navigation.SetQueryFrom(queryFrom);

            UserInformation? userInformationForDelete = await entityContext.UsersInformation.FirstOrDefaultAsync(TestContext.Current.CancellationToken);
            userInformationForDelete.Should().NotBeNull();

            MessageTextBuilder messageTextBuilder = new MessageTextBuilder(data);

            TextMessageCHTools textMessageCHTools = new TextMessageCHTools()
            {
                HandlerResult = commandHandlerTools.HandlerResult,
                MessageTextBuilder = messageTextBuilder
            };

            // Act
            await textMessageCH.Process(textMessageCHTools, TestContext.Current.CancellationToken);

            IInformationSet? informationSet = commandHandlerTools.HandlerResult.InformationSet;
            informationSet.Should().NotBeNull();

            // Assert
            if (string.IsNullOrEmpty(data)) // Невозможно затестить, т.к. MessageTextBuilder не допускает пустой строки
            {
                informationSet.Message.Should().Be(@$"Некорректные параметры для изменения состояния пользователя
======================
Пример: @TestUser-bl
======================

Введите параметры повторно
");
                informationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.AdminUsers));

                userInformationForDelete = await entityContext.UsersInformation.FirstOrDefaultAsync(TestContext.Current.CancellationToken);
                userInformationForDelete.Should().NotBeNull();

            }
            else if (data == "22" || data == "NotFoundUser")
            {
                informationSet.Message.Should().Be(@$"Пользователь {data.AddBoldAndQuotes()} не найден!
======================

Введите параметры для поиска другого пользователя
");

                informationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.AdminUsers));

                userInformationForDelete = await entityContext.UsersInformation.FirstOrDefaultAsync(TestContext.Current.CancellationToken);
                userInformationForDelete.Should().NotBeNull();
            }
            else if (data == "1" || data == "TestUsername")
            {
                informationSet.Message.Should().Be(@$"Пользователь {builder.TestUserInformation.Username.AddBoldAndQuotes()} ({builder.TestUserInformation.Id}) был успешно удалён
======================

Выберите интересующее действие
");

                informationSet.ButtonsSets.Should().Be((ButtonsSet.AdminUsers, ButtonsSet.Admin));

                userInformationForDelete = await entityContext.UsersInformation.FirstOrDefaultAsync(TestContext.Current.CancellationToken);
                userInformationForDelete.Should().BeNull();

                commandHandlerTools.HandlerResult.IsContextRemoved.Should().BeTrue();
            }
            else if (data == "@TestUsername2")
            {
                informationSet.Message.Should().Be(@$"Пользователь {data.AddBoldAndQuotes()} ({2}) был успешно удалён
======================

Выберите интересующее действие
");

                informationSet.ButtonsSets.Should().Be((ButtonsSet.AdminUsers, ButtonsSet.Admin));

                userInformationForDelete = await entityContext.UsersInformation.Skip(1).FirstOrDefaultAsync(TestContext.Current.CancellationToken);
                userInformationForDelete.Should().BeNull();

                commandHandlerTools.HandlerResult.IsContextRemoved.Should().BeFalse();
            }

            userContext.Navigation.MessageNavigationTarget.Should().Be(messageNavigationTarget);
            userContext.Navigation.QueryFrom.Should().Be(queryFrom);

            commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            informationSet.ParseMode.Should().Be(ParseMode.Html);
            informationSet.AdditionalParameters.Should().BeNull();
        }

        [Theory]
        [InlineData("Other")]
        [InlineData("0")]
        [InlineData("1")]
        [InlineData("2")]
        [InlineData("5")]
        public async Task GetInformationSet_WithDeleteResultsExerciseNavigationTarget_ShouldReturnExpectedIInformationSet(string data)
        {
            // Arrange
            builder.WithCycle();
            builder.WithDay();
            builder.WithExercise();
            builder.WithResultExercises();

            QueryFrom queryFrom = QueryFrom.NoMatter;
            MessageNavigationTarget messageNavigationTarget = MessageNavigationTarget.DeleteResultsExercise;

            UserContext userContext = commandHandlerTools.HandlerResult.CurrentUserContext;

            userContext.Navigation.SetMessageNavigationTarget(messageNavigationTarget);
            userContext.Navigation.SetQueryFrom(queryFrom);

            userContext.DataManager.SetCurrentDomain(builder.TestCycle.ToDTOCycle());
            userContext.DataManager.SetCurrentDomain(builder.TestDay.ToDTODay());
            userContext.DataManager.SetCurrentDomain(builder.TestExercise.ToDTOExercise());

            int allResultsCount = 3;

            int resultCount = await entityContext.ResultsExercises.CountAsync(TestContext.Current.CancellationToken);
            resultCount.Should().Be(allResultsCount);

            MessageTextBuilder messageTextBuilder = new MessageTextBuilder(data);

            TextMessageCHTools textMessageCHTools = new TextMessageCHTools()
            {
                HandlerResult = commandHandlerTools.HandlerResult,
                MessageTextBuilder = messageTextBuilder
            };

            // Act
            await textMessageCH.Process(textMessageCHTools, TestContext.Current.CancellationToken);

            IInformationSet? informationSet = commandHandlerTools.HandlerResult.InformationSet;
            informationSet.Should().NotBeNull();

            // Assert
            if (data == "Other")
            {
                informationSet.Message.Should().Be(@$"Не удалось получить кол-во записей для удаления из текста '{data}'
======================

Для удаления введите кол-во последних записей, которые требуется удалить
");
                informationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.SettingExercise));

                userContext.Navigation.MessageNavigationTarget.Should().Be(messageNavigationTarget);

                resultCount = await entityContext.ResultsExercises.CountAsync(TestContext.Current.CancellationToken);
                resultCount.Should().Be(allResultsCount);
            }
            else if (data == "0")
            {
                informationSet.Message.Should().Be(@$"Нельзя удалить меньше одной записи
======================

Для удаления введите кол-во последних записей, которые требуется удалить
");

                informationSet.ButtonsSets.Should().Be((ButtonsSet.None, ButtonsSet.SettingExercise));


                userContext.Navigation.MessageNavigationTarget.Should().Be(messageNavigationTarget);

                resultCount = await entityContext.ResultsExercises.CountAsync(TestContext.Current.CancellationToken);
                resultCount.Should().Be(allResultsCount);
            }
            else
            {
                int dataInt = int.Parse(data);
                int remainingResultExercisesCount = allResultsCount - dataInt > 0
                    ? allResultsCount - dataInt
                    : 0;

                int resultExercisesCountToDelete = allResultsCount - remainingResultExercisesCount;

                informationSet.Message.Should().Be(@$"Записей удалено: {resultExercisesCountToDelete}
======================

Выберите интересуюущую настройку для упражения {userContext.DataManager.CurrentExercise.ThrowIfNull().Name.AddBoldAndQuotes()}
");

                informationSet.ButtonsSets.Should().Be((ButtonsSet.SettingExercise, ButtonsSet.ExercisesList));

                userContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);

                resultCount = await entityContext.ResultsExercises.CountAsync(TestContext.Current.CancellationToken);
                resultCount.Should().Be(remainingResultExercisesCount);
            }

            userContext.Navigation.QueryFrom.Should().Be(queryFrom);

            commandHandlerTools.HandlerResult.IsNeedSendResponse.Should().BeTrue();

            informationSet.ParseMode.Should().Be(ParseMode.Html);
            informationSet.AdditionalParameters.Should().BeNull();
        }

        private CommandHandlerTools GetLocalCommandHandlerTools()
        {
            DTOUserInformation localDTOCurrentUser = entityContext.UsersInformation.First().ToDTOUserInformation();
            UserContext localUserContext = new UserContext(localDTOCurrentUser, Roles.User | Roles.Admin);

            Update update = new Update();

            CommandHandlerTools localCommandHandlerTools = new CommandHandlerTools()
            {
                HandlerResult = new MainRouterHandlerResult()
                {
                    CurrentUserContext = localUserContext,
                    Update = update,
                    ShortUpdateInfo = new ShortUpdateInfo(update, new User(), 1, "...", UpdateType.Message, true)
                },
            };

            return localCommandHandlerTools;
        }

        public void Dispose()
        {
            builder.Dispose();
        }
    }
}