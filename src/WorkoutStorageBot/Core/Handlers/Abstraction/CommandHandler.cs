using WorkoutStorageBot.Model.DTO.HandlerData.Command;
using WorkoutStorageBot.Model.DTO.HandlerData.Results;
using WorkoutStorageBot.Model.DTO.InformationSetForSend;

namespace WorkoutStorageBot.Core.Handlers.Abstraction
{
    internal abstract class CommandHandler
    {
        internal CommandHandler()
        { }

        internal abstract Task Process(AuthorizedHandlerResult handlerResult, CancellationToken cancellationToken);

        internal abstract Task Process(CommandHandlerTools commandHandlerTools, CancellationToken cancellationToken);

        protected abstract Task<IInformationSet> GetInformationSet(CommandHandlerTools commandHandlerTools, CancellationToken cancellationToken);
    }
}