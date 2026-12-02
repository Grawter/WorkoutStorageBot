using System.Text.RegularExpressions;

namespace WorkoutStorageBot.BusinessLogic.Extensions
{
    internal static class CommonExtensions
    {
        internal static string AddBold(this string text)
            => $"<b>{text}</b>";

        internal static string AddQuotes(this string text)
            => $"\"{text}\"";

        internal static string AddBoldAndQuotes(this string text)
            => text.AddBold().AddQuotes();

        internal static string GetValueWithCensor(this string text, int countShowLastSymbols)
        {
            if (string.IsNullOrWhiteSpace(text) || text.Length <= countShowLastSymbols)
                return "******";

            // Берём только последние countShowLastSymbols символов
            string lastThreeSymbols = text.Substring(text.Length - countShowLastSymbols);

            // Заменяем остальные символы на *
            string masked = $"{new string('*', text.Length - countShowLastSymbols)}{lastThreeSymbols}";

            return masked;
        }

        internal static string RemoveTags(this string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            // Удаляем любые теги вида <...>, включая переносы строк внутри тега
            return Regex.Replace(input, @"<[^>]*>", string.Empty, RegexOptions.Compiled);
        }
    }
}