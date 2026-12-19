using WorkoutStorageBot.Consts;
using WorkoutStorageModels.Entities.Core.Logging;

namespace WorkoutStorageBot.Core.Helpers
{
    internal static class LogFormatter
    {
        internal static string ConvertLogToStr(Log log, TimeZoneInfo timeZone, int maxLength = 0)
        {
            string[] partsOfContext = log.SourceContext.Split(['.'], StringSplitOptions.RemoveEmptyEntries);
            string lastContext = string.Empty; 

            if (partsOfContext.Length > 0)
                lastContext = partsOfContext[partsOfContext.Length - 1];

            string from = "Null";

            if (log.TelegramUserId > 0)
                from = log.TelegramUserId.ToString()!;

            if (maxLength == 0)
                maxLength = CommonConsts.Log.ShowLimit;

            string logMessage = log.Message.Length > maxLength 
                ? $"{log.Message.Substring(0, maxLength)}..." 
                : log.Message;

            string userLocalDateTimeStr = TimeHelper.FormatUtcAsUserLocalDateTime(log.DateTime, timeZone, CommonConsts.Common.DateTimeFormatDateFirst);

            string logStr = 
                @$"[{log.Id}] [{log.LogLevel}] [{log.EventID}] [{userLocalDateTimeStr}] [{from}] [{lastContext}]:
{logMessage}";

            return logStr;
        }
    }
}