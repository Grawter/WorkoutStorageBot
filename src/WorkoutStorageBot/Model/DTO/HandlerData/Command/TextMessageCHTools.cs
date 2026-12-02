using WorkoutStorageBot.BusinessLogic.Helpers.Converters;

namespace WorkoutStorageBot.Model.DTO.HandlerData.Command
{
    internal class TextMessageCHTools : CommandHandlerTools
    {
        internal required MessageTextBuilder MessageTextBuilder { get; init; }
    }
}