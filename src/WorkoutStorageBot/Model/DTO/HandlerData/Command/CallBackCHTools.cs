using WorkoutStorageBot.BusinessLogic.Helpers.CallbackQueryParser;

namespace WorkoutStorageBot.Model.DTO.HandlerData.Command
{
    internal class CallBackCHTools : CommandHandlerTools
    {
        internal required CallbackQueryParser CallbackQueryParser { get; init; }
    }
}