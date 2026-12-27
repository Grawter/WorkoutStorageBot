using FluentAssertions;
using Moq;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.ReplyMarkups;
using WorkoutStorageBot.BusinessLogic.Buttons.Provider;
using WorkoutStorageBot.BusinessLogic.Context.Global.ContextKeeper;
using WorkoutStorageBot.BusinessLogic.Context.Session;
using WorkoutStorageBot.BusinessLogic.Enums;
using WorkoutStorageBot.Core.Handlers.Abstraction;
using WorkoutStorageBot.Core.Sender;
using WorkoutStorageBot.Model.DTO.HandlerData.Results;

namespace WorkoutStorageBot.E2ETests.Scenarios
{
    internal class CommonTestsHelper
    {
        private readonly Mock<ITelegramBotClient> telegramBotClientMock;
        private readonly IBotResponseSender botResponseSender;
        private readonly List<UpdateHandler> handlers;
        private readonly IContextKeeper contextKeeper;
        private readonly string userName;
        private readonly long userID;
        private readonly string firstName;

        internal CommonTestsHelper(Mock<ITelegramBotClient> telegramBotClientMock,
                                   IBotResponseSender botResponseSender,
                                   List<UpdateHandler> handlers,
                                   IContextKeeper contextKeeper,
                                   string userName, 
                                   long userID, 
                                   string firstName,

                                   string firstCycleName = "1",
                                   string secondCycleName = "2",

                                   string firstDayNameInFirstCycle = "11",
                                   string secondDayNameInFirstCycle = "12",
                                   string firstDayNameInSecondCycle = "21",
                                   string secondDayNameInSecondCycle = "22",

                                   string firstExerciseNameOnFirstDayInFirstCycle = "111",
                                   string secondExerciseNameOnFirstDayInFirstCycle = "112",
                                   string firstExerciseNameOnSecondDayInFirstCycle = "121",
                                   string secondExerciseNameOnSecondDayInFirstCycle = "122",
                                   string firstExerciseNameOnFirstDayInSecondCycle = "211",
                                   string secondExerciseNameOnFirstDayInSecondCycle = "212",
                                   string firstExerciseNameOnSecondDayInSecondycle = "221",
                                   string secondExerciseNameOnSecondDayInSecondCycle = "222")
        {
            this.telegramBotClientMock = telegramBotClientMock;
            this.botResponseSender = botResponseSender;
            this.handlers = handlers;
            this.contextKeeper = contextKeeper;
            this.userName = userName;
            this.userID = userID;
            this.firstName = firstName;
        }

        internal Update GetMessageUpdate(string text)
        {
            return new Update()
            {
                Message = new Message()
                {
                    Text = text,
                    From = new User()
                    {
                        Username = userName.Replace("@", string.Empty),
                        Id = userID,
                        FirstName = firstName,
                    },
                    Chat = new Chat()
                    {
                        Id = 1,
                    },
                }
            };
        }

        internal Update GetCallBackUpdate(string data)
        {
            return new Update()
            {
                CallbackQuery = new CallbackQuery()
                {
                    Id = Guid.NewGuid().ToString(),
                    Data = data,
                    From = new User()
                    {
                        Username = userName.Replace("@", string.Empty),
                        Id = userID,
                        FirstName = firstName,
                    },
                    Message = new Message()
                    {
                        Chat = new Chat()
                        {
                            Id = 1,
                        },
                    }
                }
            };
        }

        internal async Task<List<HandlerResult>> StartProcess(Update update, CancellationToken cancellationToken)
        {
            HandlerResult handlerResult = new HandlerResult()
            {
                Update = update,
            };

            List<HandlerResult> handlerResults = new List<HandlerResult>();

            // Зеркалим UpdateManager.StartProcess: в Distributed контекст в кэше — копия снимка,
            // поэтому правки хендлеров (навигация, DataManager, новый CallBackId) нужно зафиксировать явно.
            // try/finally обязателен: внутри цикла есть ранний return по IsNeedStopFurtherProcessing.
            AuthorizedHandlerResult? lastAuthorizedResult = null;
            bool isProcessingCompleted = false;

            try
            {
                foreach (UpdateHandler handler in handlers)
                {
                    HandlerResult newHandlerResult = await handler.Process(handlerResult, cancellationToken);
                    handlerResults.Add(newHandlerResult);
                    handlerResult = newHandlerResult;

                    if (handlerResult is AuthorizedHandlerResult currentAuthorizedResult)
                        lastAuthorizedResult = currentAuthorizedResult;

                    if (handlerResult is AuthorizedHandlerResult authorizedHandlerResult && authorizedHandlerResult.IsNeedSendResponse)
                    {
                        authorizedHandlerResult.InformationSet.Should().NotBeNull();

                        await botResponseSender.SendResponse(authorizedHandlerResult.ShortUpdateInfo.ChatId, authorizedHandlerResult.InformationSet, authorizedHandlerResult.CurrentUserContext, cancellationToken);
                    }

                    if (handlerResult.IsNeedStopBot)
                        true.Should().BeFalse("Нереализуемо в тестах");

                    if (handlerResult.IsNeedStopFurtherProcessing)
                    {
                        isProcessingCompleted = true;
                        return handlerResults;
                    }
                }

                isProcessingCompleted = true;
                return handlerResults;
            }
            finally
            {
                if (isProcessingCompleted && lastAuthorizedResult != null && !lastAuthorizedResult.IsContextRemoved)
                {
                    await contextKeeper.SetUserContext(lastAuthorizedResult.CurrentUserContext.UserInformation.UserId,
                                                       lastAuthorizedResult.CurrentUserContext,
                                                       cancellationToken);
                }
            }
        }

        internal IEnumerable<InlineKeyboardButton> GetLastSentButtons()
        {
            InlineKeyboardMarkup? buttonsMarkup = telegramBotClientMock.Invocations.Where(i => i.Method.Name == "SendRequest")
                                                                                   .Select(i => i.Arguments[0])
                                                                                   .OfType<object>()
                                                                                   .Select(request => request.GetType().GetProperty("ReplyMarkup")?.GetValue(request))
                                                                                   .OfType<InlineKeyboardMarkup>()
                                                                                   .LastOrDefault();

            buttonsMarkup.Should().NotBeNull("кнопки берутся из реально отправленной разметки, а не перегенерируются");

            IEnumerable<InlineKeyboardButton> buttons = buttonsMarkup!.InlineKeyboard.SelectMany(x => x);
            buttons.Should().NotBeNull();

            return buttons;
        }
    }
}