using System.Globalization;
using WorkoutStorageBot.Consts;
using WorkoutStorageBot.Core.Extensions;

namespace WorkoutStorageBot.Core.Helpers
{
    /// <summary>
    /// Хелпер работы со временем.
    /// Контракт: все DateTime в БД хранятся в UTC.
    /// Конвертация в локальное время пользователя выполняется только на границах ввода/отображения
    /// через IANA-идентификатор часового пояса (UserInformation.TimeZoneId).
    /// Молчаливых дефолтов нет: пустой/невалидный часовой пояс — исключение.
    /// </summary>
    internal static class TimeHelper
    {
        /// <summary>
        /// Получает TimeZoneInfo по IANA-идентификатору (например, "Europe/Moscow").
        /// </summary>
        internal static TimeZoneInfo GetTimeZoneInfo(string timeZoneId)
        {
            timeZoneId.ThrowIfNullOrWhiteSpace();

            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
            }
            catch (TimeZoneNotFoundException ex)
            {
                throw new InvalidOperationException($"Часовой пояс '{timeZoneId}' не найден в системе", ex);
            }
            catch (InvalidTimeZoneException ex)
            {
                throw new InvalidOperationException($"Указан некорректный идентификатор часового пояса: '{timeZoneId}'", ex);
            }
        }

        /// <summary>
        /// Форматирует UTC-момент в локальном времени пользователя.
        /// </summary>
        internal static string FormatUtcAsUserLocalDateTime(DateTime utcDateTime, TimeZoneInfo timeZone, string format)
            => ConvertUtcToUserLocalDateTime(utcDateTime, timeZone).ToString(format);

        /// <summary>
        /// Возвращает текущую дату в часовом поясе пользователя.
        /// </summary>
        internal static DateTime GetCurrentUserLocalDateTime(TimeProvider timeProvider, TimeZoneInfo timeZone)
        {
            ArgumentNullException.ThrowIfNull(timeProvider);

            return ConvertUtcToUserLocalDateTime(timeProvider.GetUtcNow().UtcDateTime, timeZone).Date;
        }

        /// <summary>
        /// Конвертирует UTC-момент в локальное время пользователя (для отображения).
        /// </summary>
        internal static DateTime ConvertUtcToUserLocalDateTime(DateTime utcDateTime, TimeZoneInfo timeZone)
        {
            ArgumentNullException.ThrowIfNull(timeZone);

            if (utcDateTime.Kind == DateTimeKind.Local)
                throw new InvalidOperationException($"Ожидался DateTime в UTC, но получен Kind={utcDateTime.Kind}. Все даты в БД должны храниться в UTC.");

            if (utcDateTime.Kind == DateTimeKind.Unspecified)
                utcDateTime = DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc);

            return TimeZoneInfo.ConvertTimeFromUtc(utcDateTime, timeZone);
        }

        /// <summary>
        /// Конвертирует локальное время пользователя (например, распарсенную дату) в UTC (для записи/запросов).
        /// </summary>
        internal static DateTime ConvertUserLocalDateTimeToUtc(DateTime userLocalDateTime, TimeZoneInfo timeZone)
        {
            ArgumentNullException.ThrowIfNull(timeZone);

            if (userLocalDateTime.Kind == DateTimeKind.Utc)
                return userLocalDateTime;

            if (userLocalDateTime.Kind == DateTimeKind.Local)
                throw new InvalidOperationException($"Ожидался DateTime без Kind (локальное время пользователя), но получен Kind={userLocalDateTime.Kind}.");

            return TimeZoneInfo.ConvertTimeToUtc(userLocalDateTime, timeZone);
        }

        /// <summary>
        /// Возвращает UTC-границы дня пользователя: [начало дня, начало следующего дня).
        /// Используется в запросах к БД вместо сравнения по .Date.
        /// </summary>
        internal static (DateTime StartUtc, DateTime EndUtcExclusive) GetUserDayUtcRange(DateTime userLocalDate, TimeZoneInfo timeZone)
        {
            ArgumentNullException.ThrowIfNull(timeZone);

            DateTime dayStart = userLocalDate.Date;
            DateTime dayEnd = dayStart.AddDays(1);

            return (ConvertUserLocalDateTimeToUtc(dayStart, timeZone), ConvertUserLocalDateTimeToUtc(dayEnd, timeZone));
        }

        /// <summary>
        /// Парсит дату, введённую пользователем, в локальную дату пользователя (без времени).
        /// Форматы с годом парсятся как есть; в форматах без года год подставляется из "сегодня" в часовом поясе пользователя.
        /// </summary>
        internal static bool TryParseUserDate(string text, DateTime currentUserDateTime, out DateTime parsedUserLocalDate)
        {
            parsedUserLocalDate = default;

            if (string.IsNullOrWhiteSpace(text))
                return false;

            string[] formatsWithYear = CommonConsts.Exercise.ValidDateFormats.Where(f => f.Contains("yyyy")).ToArray();
            string[] formatsWithoutYear = CommonConsts.Exercise.ValidDateFormats.Where(f => !f.Contains("yyyy")).ToArray();

            if (DateTime.TryParseExact(text, formatsWithYear, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsed))
            {
                parsedUserLocalDate = parsed.Date;
                return true;
            }

            if (DateTime.TryParseExact(text, formatsWithoutYear, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
            {
                parsedUserLocalDate = parsed.Date.AddYears(currentUserDateTime.Year - parsed.Date.Year);

                // Если дата без года оказалась в будущем относительно "сегодня" в TZ пользователя,
                // значит пользователь имел в виду предыдущий год
                if (parsedUserLocalDate > currentUserDateTime)
                {
                    parsedUserLocalDate = parsedUserLocalDate.AddYears(-1);
                }    
                    
                return true;
            }

            return false;
        }
    }
}