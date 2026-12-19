using FluentAssertions;
using WorkoutStorageBot.Core.Helpers;

namespace WorkoutStorageBot.UnitTests.Core.Helpers
{
    public class TimeHelperTests
    {
        private const string MoscowTimeZoneId = "Europe/Moscow";
        private const string UtcTimeZoneId = "UTC";

        [Fact]
        public void GetTimeZoneInfo_ValidTimeZone_ReturnsTimeZoneInfo()
        {
            TimeZoneInfo result = TimeHelper.GetTimeZoneInfo(MoscowTimeZoneId);

            result.Should().NotBeNull();
            result.Id.Should().Be(MoscowTimeZoneId);
        }

        [Fact]
        public void GetTimeZoneInfo_UtcTimeZone_ReturnsUtcTimeZone()
        {
            TimeZoneInfo result = TimeHelper.GetTimeZoneInfo(UtcTimeZoneId);

            result.Should().NotBeNull();
            result.BaseUtcOffset.Should().Be(TimeSpan.Zero);
        }

        [Fact]
        public void GetTimeZoneInfo_EmptyString_ThrowsException()
        {
            Action act = () => TimeHelper.GetTimeZoneInfo(string.Empty);

            act.Should().Throw<ArgumentNullException>();
        }

        [Fact]
        public void GetTimeZoneInfo_NullString_ThrowsException()
        {
            Action act = () => TimeHelper.GetTimeZoneInfo(null!);

            act.Should().Throw<ArgumentNullException>();
        }

        [Fact]
        public void GetTimeZoneInfo_InvalidTimeZone_ThrowsException()
        {
            Action act = () => TimeHelper.GetTimeZoneInfo("Invalid/TimeZone");

            act.Should().Throw<InvalidOperationException>()
                .WithMessage("*не найден*");
        }

        [Fact]
        public void ConvertUtcToUserLocalDateTime_UtcKind_ConvertsCorrectly()
        {
            DateTime utcDateTime = new DateTime(2024, 1, 15, 12, 0, 0, DateTimeKind.Utc);
            TimeZoneInfo moscowTz = TimeZoneInfo.FindSystemTimeZoneById(MoscowTimeZoneId);

            DateTime result = TimeHelper.ConvertUtcToUserLocalDateTime(utcDateTime, moscowTz);

            result.Hour.Should().Be(15); // Moscow is UTC+3
            result.Kind.Should().Be(DateTimeKind.Unspecified);
        }

        [Fact]
        public void ConvertUtcToUserLocalDateTime_UnspecifiedKind_TreatsAsUtc()
        {
            DateTime dateTime = new DateTime(2024, 1, 15, 12, 0, 0, DateTimeKind.Unspecified);
            TimeZoneInfo moscowTz = TimeZoneInfo.FindSystemTimeZoneById(MoscowTimeZoneId);

            DateTime result = TimeHelper.ConvertUtcToUserLocalDateTime(dateTime, moscowTz);

            result.Hour.Should().Be(15);
        }

        [Fact]
        public void ConvertUtcToUserLocalDateTime_LocalKind_ThrowsException()
        {
            DateTime localDateTime = new DateTime(2024, 1, 15, 12, 0, 0, DateTimeKind.Local);
            TimeZoneInfo moscowTz = TimeZoneInfo.FindSystemTimeZoneById(MoscowTimeZoneId);

            Action act = () => TimeHelper.ConvertUtcToUserLocalDateTime(localDateTime, moscowTz);

            act.Should().Throw<InvalidOperationException>()
                .WithMessage("*Kind=Local*");
        }

        [Fact]
        public void ConvertUtcToUserLocalDateTime_NullTimeZone_ThrowsException()
        {
            DateTime utcDateTime = new DateTime(2024, 1, 15, 12, 0, 0, DateTimeKind.Utc);

            Action act = () => TimeHelper.ConvertUtcToUserLocalDateTime(utcDateTime, null!);

            act.Should().Throw<ArgumentNullException>();
        }

        [Fact]
        public void ConvertUserLocalDateTimeToUtc_UnspecifiedKind_ConvertsCorrectly()
        {
            DateTime localDateTime = new DateTime(2024, 1, 15, 15, 0, 0, DateTimeKind.Unspecified);
            TimeZoneInfo moscowTz = TimeZoneInfo.FindSystemTimeZoneById(MoscowTimeZoneId);

            DateTime result = TimeHelper.ConvertUserLocalDateTimeToUtc(localDateTime, moscowTz);

            result.Hour.Should().Be(12); // 15:00 Moscow = 12:00 UTC
            result.Kind.Should().Be(DateTimeKind.Utc);
        }

        [Fact]
        public void ConvertUserLocalDateTimeToUtc_UtcKind_ReturnsSameValue()
        {
            DateTime utcDateTime = new DateTime(2024, 1, 15, 12, 0, 0, DateTimeKind.Utc);
            TimeZoneInfo moscowTz = TimeZoneInfo.FindSystemTimeZoneById(MoscowTimeZoneId);

            DateTime result = TimeHelper.ConvertUserLocalDateTimeToUtc(utcDateTime, moscowTz);

            result.Should().Be(utcDateTime);
            result.Kind.Should().Be(DateTimeKind.Utc);
        }

        [Fact]
        public void ConvertUserLocalDateTimeToUtc_LocalKind_ThrowsException()
        {
            DateTime localDateTime = new DateTime(2024, 1, 15, 15, 0, 0, DateTimeKind.Local);
            TimeZoneInfo moscowTz = TimeZoneInfo.FindSystemTimeZoneById(MoscowTimeZoneId);

            Action act = () => TimeHelper.ConvertUserLocalDateTimeToUtc(localDateTime, moscowTz);

            act.Should().Throw<InvalidOperationException>()
                .WithMessage("*Kind=Local*");
        }

        [Fact]
        public void ConvertUserLocalDateTimeToUtc_NullTimeZone_ThrowsException()
        {
            DateTime localDateTime = new DateTime(2024, 1, 15, 15, 0, 0, DateTimeKind.Unspecified);

            Action act = () => TimeHelper.ConvertUserLocalDateTimeToUtc(localDateTime, null!);

            act.Should().Throw<ArgumentNullException>();
        }

        [Fact]
        public void GetUserDayUtcRange_ValidDate_ReturnsCorrectRange()
        {
            DateTime localDate = new DateTime(2024, 1, 15, 0, 0, 0);
            TimeZoneInfo moscowTz = TimeZoneInfo.FindSystemTimeZoneById(MoscowTimeZoneId);

            var (startUtc, endUtcExclusive) = TimeHelper.GetUserDayUtcRange(localDate, moscowTz);

            startUtc.Should().Be(new DateTime(2024, 1, 14, 21, 0, 0, DateTimeKind.Utc));
            endUtcExclusive.Should().Be(new DateTime(2024, 1, 15, 21, 0, 0, DateTimeKind.Utc));
        }

        [Fact]
        public void GetUserDayUtcRange_Midnight_ReturnsCorrectRange()
        {
            DateTime localDate = new DateTime(2024, 1, 15, 23, 59, 59);
            TimeZoneInfo moscowTz = TimeZoneInfo.FindSystemTimeZoneById(MoscowTimeZoneId);

            var (startUtc, endUtcExclusive) = TimeHelper.GetUserDayUtcRange(localDate, moscowTz);

            // Date part should be 15.01.2024
            startUtc.Should().Be(new DateTime(2024, 1, 14, 21, 0, 0, DateTimeKind.Utc));
        }

        [Fact]
        public void GetUserDayUtcRange_NullTimeZone_ThrowsException()
        {
            DateTime localDate = new DateTime(2024, 1, 15, 0, 0, 0);

            Action act = () => TimeHelper.GetUserDayUtcRange(localDate, null!);

            act.Should().Throw<ArgumentNullException>();
        }

        [Fact]
        public void TryParseUserDate_FormatWithYear_ParsesCorrectly()
        {
            string text = "15.01.2024";
            DateTime currentUserDate = new DateTime(2024, 6, 1);

            bool result = TimeHelper.TryParseUserDate(text, currentUserDate, out DateTime parsedDate);

            result.Should().BeTrue();
            parsedDate.Should().Be(new DateTime(2024, 1, 15));
        }

        [Fact]
        public void TryParseUserDate_FormatWithoutYear_CurrentYear()
        {
            string text = "15.06";
            DateTime currentUserDate = new DateTime(2024, 6, 20);

            bool result = TimeHelper.TryParseUserDate(text, currentUserDate, out DateTime parsedDate);

            result.Should().BeTrue();
            parsedDate.Should().Be(new DateTime(2024, 6, 15));
        }

        [Fact]
        public void TryParseUserDate_FormatWithoutYear_FutureDate_ShiftsToPreviousYear()
        {
            string text = "15.12"; // December 15
            DateTime currentUserDate = new DateTime(2024, 1, 15); // Current date is January

            bool result = TimeHelper.TryParseUserDate(text, currentUserDate, out DateTime parsedDate);

            result.Should().BeTrue();
            parsedDate.Should().Be(new DateTime(2023, 12, 15)); // Should be previous year
        }

        [Fact]
        public void TryParseUserDate_FormatWithoutYear_SameDate_DoesNotShift()
        {
            string text = "15.01";
            DateTime currentUserDate = new DateTime(2024, 1, 15);

            bool result = TimeHelper.TryParseUserDate(text, currentUserDate, out DateTime parsedDate);

            result.Should().BeTrue();
            parsedDate.Should().Be(new DateTime(2024, 1, 15));
        }

        [Fact]
        public void TryParseUserDate_EmptyString_ReturnsFalse()
        {
            string text = "";
            DateTime currentUserDate = new DateTime(2024, 1, 15);

            bool result = TimeHelper.TryParseUserDate(text, currentUserDate, out DateTime parsedDate);

            result.Should().BeFalse();
            parsedDate.Should().Be(default);
        }

        [Fact]
        public void TryParseUserDate_NullString_ReturnsFalse()
        {
            string? text = null;
            DateTime currentUserDate = new DateTime(2024, 1, 15);

            bool result = TimeHelper.TryParseUserDate(text!, currentUserDate, out DateTime parsedDate);

            result.Should().BeFalse();
        }

        [Fact]
        public void TryParseUserDate_InvalidFormat_ReturnsFalse()
        {
            string text = "invalid";
            DateTime currentUserDate = new DateTime(2024, 1, 15);

            bool result = TimeHelper.TryParseUserDate(text, currentUserDate, out DateTime parsedDate);

            result.Should().BeFalse();
        }

        [Fact]
        public void TryParseUserDate_SlashSeparator_ParsesCorrectly()
        {
            string text = "15/01/2024";
            DateTime currentUserDate = new DateTime(2024, 6, 1);

            bool result = TimeHelper.TryParseUserDate(text, currentUserDate, out DateTime parsedDate);

            result.Should().BeTrue();
            parsedDate.Should().Be(new DateTime(2024, 1, 15));
        }

        [Fact]
        public void TryParseUserDate_DashSeparator_ParsesCorrectly()
        {
            string text = "15-01-2024";
            DateTime currentUserDate = new DateTime(2024, 6, 1);

            bool result = TimeHelper.TryParseUserDate(text, currentUserDate, out DateTime parsedDate);

            result.Should().BeTrue();
            parsedDate.Should().Be(new DateTime(2024, 1, 15));
        }

        [Fact]
        public void FormatUtcAsUserLocalDateTime_ValidFormat_FormatsCorrectly()
        {
            DateTime utcDateTime = new DateTime(2024, 1, 15, 12, 0, 0, DateTimeKind.Utc);
            TimeZoneInfo moscowTz = TimeZoneInfo.FindSystemTimeZoneById(MoscowTimeZoneId);
            string format = "dd.MM.yyyy HH:mm";

            string result = TimeHelper.FormatUtcAsUserLocalDateTime(utcDateTime, moscowTz, format);

            result.Should().Be("15.01.2024 15:00");
        }

        [Fact]
        public void FormatUtcAsUserLocalDateTime_DateOnlyFormat_FormatsCorrectly()
        {
            DateTime utcDateTime = new DateTime(2024, 1, 15, 12, 0, 0, DateTimeKind.Utc);
            TimeZoneInfo moscowTz = TimeZoneInfo.FindSystemTimeZoneById(MoscowTimeZoneId);
            string format = "dd.MM.yyyy";

            string result = TimeHelper.FormatUtcAsUserLocalDateTime(utcDateTime, moscowTz, format);

            result.Should().Be("15.01.2024");
        }

        [Fact]
        public void GetCurrentUserLocalDateTime_ValidTimeProvider_ReturnsCorrectDate()
        {
            DateTime utcNow = new DateTime(2024, 1, 15, 23, 0, 0, DateTimeKind.Utc); // 23:00 UTC = 02:00 next day Moscow
            TimeProvider timeProvider = new FakeTimeProvider(utcNow);
            TimeZoneInfo moscowTz = TimeZoneInfo.FindSystemTimeZoneById(MoscowTimeZoneId);

            DateTime result = TimeHelper.GetCurrentUserLocalDateTime(timeProvider, moscowTz);

            result.Should().Be(new DateTime(2024, 1, 16)); // Should be January 16 in Moscow
            result.Kind.Should().Be(DateTimeKind.Unspecified);
        }

        [Fact]
        public void GetCurrentUserLocalDateTime_NullTimeProvider_ThrowsException()
        {
            TimeZoneInfo moscowTz = TimeZoneInfo.FindSystemTimeZoneById(MoscowTimeZoneId);

            Action act = () => TimeHelper.GetCurrentUserLocalDateTime(null!, moscowTz);

            act.Should().Throw<ArgumentNullException>();
        }

        [Fact]
        public void GetCurrentUserLocalDateTime_UtcTimeZone_ReturnsSameDate()
        {
            DateTime utcNow = new DateTime(2024, 1, 15, 12, 0, 0, DateTimeKind.Utc);
            TimeProvider timeProvider = new FakeTimeProvider(utcNow);
            TimeZoneInfo utcTz = TimeZoneInfo.FindSystemTimeZoneById(UtcTimeZoneId);

            DateTime result = TimeHelper.GetCurrentUserLocalDateTime(timeProvider, utcTz);

            result.Should().Be(new DateTime(2024, 1, 15));
        }

        private class FakeTimeProvider : TimeProvider
        {
            private readonly DateTimeOffset _utcNow;

            public FakeTimeProvider(DateTime utcNow)
            {
                _utcNow = new DateTimeOffset(utcNow, TimeSpan.Zero);
            }

            public override DateTimeOffset GetUtcNow() => _utcNow;
        }
    }
}