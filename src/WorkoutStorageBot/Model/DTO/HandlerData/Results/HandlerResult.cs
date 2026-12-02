using Telegram.Bot.Types;

namespace WorkoutStorageBot.Model.DTO.HandlerData.Results
{
    internal class HandlerResult
    {
        public required Update Update { get; init; }

        internal bool IsNeedStopBot { get; set; }

        internal bool IsNeedStopFurtherProcessing { get; set; }
    }
}