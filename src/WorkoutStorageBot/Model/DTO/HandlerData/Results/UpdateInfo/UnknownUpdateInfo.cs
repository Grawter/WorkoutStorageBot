using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace WorkoutStorageBot.Model.DTO.HandlerData.Results.UpdateInfo
{
    internal class UnknownUpdateInfo : IUpdateInfo
    {
        internal UnknownUpdateInfo(Update update, UpdateType updateType)
        {
            Update = update;
            UpdateType = updateType;
            IsExpectedType = false;
        }

        internal UpdateType UpdateType { get; }

        internal bool IsExpectedType { get; }

        internal Update Update { get; }

        UpdateType IUpdateInfo.UpdateType => UpdateType;

        bool IUpdateInfo.IsExpectedType => IsExpectedType;

        Update IUpdateInfo.Update => Update;
    }
}