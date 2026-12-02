using Telegram.Bot.Types.Enums;
using WorkoutStorageBot.BusinessLogic.Context.Session;
using WorkoutStorageBot.BusinessLogic.Enums;
using WorkoutStorageBot.BusinessLogic.Handlers.CommandHandlers.CallBackCommandHandler;
using WorkoutStorageBot.BusinessLogic.Handlers.CommandHandlers.CallBackCommandHandler.Context;
using WorkoutStorageBot.BusinessLogic.Handlers.CommandHandlers.MessageCommandHandler.Context;
using WorkoutStorageBot.BusinessLogic.Helpers.CallbackQueryParser;
using WorkoutStorageBot.BusinessLogic.Helpers.Converters;
using WorkoutStorageBot.Core.Handlers.Abstraction;
using WorkoutStorageBot.Model.DTO.HandlerData.Command;
using WorkoutStorageBot.Model.DTO.HandlerData.Results;
using WorkoutStorageBot.Model.DTO.InformationSetForSend;

namespace WorkoutStorageBot.BusinessLogic.Handlers.MainHandlers
{
    internal class UpdateHandler : CoreHandler
    {
        private readonly CommonCH commonCH;
        private readonly WorkoutCH workoutCH;
        private readonly SettingsCH settingsCH;
        private readonly AdminCH adminCH;
        private readonly TextMessageCH textMessageCH;

        public UpdateHandler(CommonCH commonCH, 
                             WorkoutCH workoutCH,
                             SettingsCH settingsCH,
                             AdminCH adminCH,
                             TextMessageCH textMessageCH
                             ) 
            : base()
        {
            this.commonCH = commonCH;
            this.workoutCH = workoutCH;
            this.settingsCH = settingsCH;
            this.adminCH = adminCH;
            this.textMessageCH = textMessageCH;
        }

        internal override async Task<HandlerResult> Process(HandlerResult handlerResult, CancellationToken cancellationToken)
        {
            UpdateHandlerResult updateHandlerResult = CreateUpdateHandlerResult((AuthorizedHandlerResult)handlerResult);

            switch (updateHandlerResult.ShortUpdateInfo.UpdateType)
            {
                case UpdateType.Message:
                    await ProcessMessage(updateHandlerResult, cancellationToken);
                    break;
                case UpdateType.CallbackQuery:
                    await ProcessCallbackQuery(updateHandlerResult, cancellationToken);
                    break;
                default:
                    throw new NotImplementedException($"Неожиданный UpdateType: {updateHandlerResult.ShortUpdateInfo.UpdateType}");
            }

            return updateHandlerResult;
        }

        private UpdateHandlerResult CreateUpdateHandlerResult(AuthorizedHandlerResult authorizedHandlerResult)
        {
            return new UpdateHandlerResult()
            {
                Update = authorizedHandlerResult.Update,
                CurrentUserContext = authorizedHandlerResult.CurrentUserContext,
                ShortUpdateInfo = authorizedHandlerResult.ShortUpdateInfo,
            };
        }

        private async Task ProcessMessage(UpdateHandlerResult handlerResult, CancellationToken cancellationToken)
        {
            TextMessageCH commandHandler = textMessageCH;

            await commandHandler.Process(handlerResult, cancellationToken);
        }

        private async Task ProcessCallbackQuery(UpdateHandlerResult handlerResult, CancellationToken cancellationToken)
        {
            CallbackQueryParser callbackQueryParser = new CallbackQueryParser(handlerResult.ShortUpdateInfo.Data);

            CallBackCHTools callBackCHTools = new CallBackCHTools()
            {
                CallbackQueryParser = callbackQueryParser,
                HandlerResult = handlerResult,
            };

            if (CheckingComplianceCallBackId(handlerResult.CurrentUserContext, callbackQueryParser))
            {
                CallBackCH commandHandler = GetCallBackCH(callbackQueryParser.Direction);

                await commandHandler.Process(callBackCHTools, cancellationToken);
            }
            else
                SetupInformationSetForNonCheckingComplianceCallBackId(handlerResult);
        }

        private CallBackCH GetCallBackCH(int direction)
        {
            var target = (CallBackNavigationTarget)direction;

            return target switch
            {
                CallBackNavigationTarget.None => commonCH,
                CallBackNavigationTarget.Workout => workoutCH,
                CallBackNavigationTarget.Settings => settingsCH,
                CallBackNavigationTarget.Admin => adminCH,
                _ => throw new NotImplementedException(
                         $"Неожиданный CallBackNavigationTarget: {target}")
            };
        }

        private bool CheckingComplianceCallBackId(UserContext userContext, CallbackQueryParser callbackQueryParser)
            => userContext.CallBackId == callbackQueryParser.CallBackId;

        private void SetupInformationSetForNonCheckingComplianceCallBackId(AuthorizedHandlerResult handlerResult)
        {
            ResponseTextBuilder responseTextBuilder;
            (ButtonsSet, ButtonsSet) buttonsSets;

            if (handlerResult.CurrentUserContext.ActiveCycle == null)
            {
                responseTextBuilder = new ResponseTextBuilder("Начнём");
                buttonsSets = (ButtonsSet.AddCycle, ButtonsSet.None);
            }
            else
            {
                responseTextBuilder = new ResponseTextBuilder("Действие не может быть выполнено, т.к. информация устарела",
                        "Для продолжения работы используйте действия, предложенные ниже");
                buttonsSets = (ButtonsSet.Main, ButtonsSet.None);

                handlerResult.CurrentUserContext.Navigation.ResetNavigation();
            }

            handlerResult.IsNeedSendResponse = true;
            handlerResult.InformationSet = new MessageInformationSet(responseTextBuilder.Build(), buttonsSets);

            handlerResult.CurrentUserContext.DataManager.ResetAll();
        }
    }
}