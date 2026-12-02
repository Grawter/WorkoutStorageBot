using WorkoutStorageBot.BusinessLogic.Helpers.CallbackQueryParser;
using WorkoutStorageBot.Core.Handlers.Abstraction;
using WorkoutStorageBot.Model.DTO.HandlerData.Command;
using WorkoutStorageBot.Model.DTO.HandlerData.Results;
using WorkoutStorageBot.Model.DTO.InformationSetForSend;

namespace WorkoutStorageBot.BusinessLogic.Handlers.CommandHandlers.CallBackCommandHandler
{
    internal abstract class CallBackCH : CommandHandler
    {
        internal CallBackCH() 
            : base()
        { }

        internal override async Task Process(AuthorizedHandlerResult handlerResult, CancellationToken cancellationToken)
        {
            CallbackQueryParser callbackQueryParser = new CallbackQueryParser(handlerResult.ShortUpdateInfo.Data);

            CallBackCHTools callBackCHTools = new CallBackCHTools()
            {
                CallbackQueryParser = callbackQueryParser,
                HandlerResult = handlerResult,
            };

            await Process(callBackCHTools, cancellationToken);
        }

        internal override async Task Process(CommandHandlerTools commandHandlerTools, CancellationToken cancellationToken)
        {
            commandHandlerTools.HandlerResult.IsNeedSendResponse = true;
            commandHandlerTools.HandlerResult.InformationSet = await GetInformationSet(commandHandlerTools, cancellationToken);
        }

        protected void CheckInformationSet(IInformationSet informationSet, int direction, string subDirection)
        {
            if (informationSet == null)
                throw new InvalidOperationException($"Операция '{direction}|{subDirection}' вернула пустой {nameof(informationSet)}");
        }
    }
}