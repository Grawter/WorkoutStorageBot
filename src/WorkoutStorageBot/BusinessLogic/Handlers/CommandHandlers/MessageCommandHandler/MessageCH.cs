using WorkoutStorageBot.BusinessLogic.Enums;
using WorkoutStorageBot.BusinessLogic.Helpers.Converters;
using WorkoutStorageBot.Core.Handlers.Abstraction;
using WorkoutStorageBot.Model.DTO.HandlerData.Command;
using WorkoutStorageBot.Model.DTO.HandlerData.Results;
using WorkoutStorageBot.Model.DTO.InformationSetForSend;

namespace WorkoutStorageBot.BusinessLogic.Handlers.CommandHandlers.MessageCommandHandler
{
    internal abstract class MessageCH : CommandHandler
    {
        internal MessageCH() 
            : base()
        {}

        internal override async Task Process(AuthorizedHandlerResult handlerResult, CancellationToken cancellationToken)
        {
            MessageTextBuilder messageTextBuilder = new MessageTextBuilder(handlerResult.ShortUpdateInfo.Data);

            TextMessageCHTools textMessageCHTools = new TextMessageCHTools()
            {
                MessageTextBuilder = messageTextBuilder,
                HandlerResult = handlerResult,
            };

            await Process(textMessageCHTools, cancellationToken);
        }

        internal override async Task Process(CommandHandlerTools commandHandlerTools, CancellationToken cancellationToken)
        {
            commandHandlerTools.HandlerResult.IsNeedSendResponse = true;
            commandHandlerTools.HandlerResult.InformationSet = await GetInformationSet(commandHandlerTools, cancellationToken);
        }

        protected void CheckInformationSet(IInformationSet informationSet, MessageNavigationTarget messageNavigationTarget)
        {
            if (informationSet == null)
                throw new InvalidOperationException($"Операция '{messageNavigationTarget}' вернула пустой {nameof(informationSet)}");
        }
    }
}