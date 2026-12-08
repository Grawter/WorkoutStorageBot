using WorkoutStorageBot.Model.DTO.HandlerData.Results;

namespace WorkoutStorageBot.Core.Handlers.Abstraction
{
    internal abstract class UpdateHandler
    {
        internal abstract Task<HandlerResult> Process(HandlerResult handlerResult, CancellationToken cancellationToken);
    }
}