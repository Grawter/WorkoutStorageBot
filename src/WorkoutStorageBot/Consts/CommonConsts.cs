namespace WorkoutStorageBot.Consts
{
    internal class CommonConsts
    {
        internal class DomainsAndEntities
        {
            internal const string Account = "Account";
            internal const string Cycles = "Cycles";
            internal const string Cycle = "Cycle";
            internal const string Days = "Days";
            internal const string Day = "Day";
            internal const string Exercises = "Exercises";
            internal const string Exercise = "Exercise";
            internal const string ResultsExercise = "ResultsExercise";
        }

        internal class Buttons
        {
            internal const int MaxHorizontalButtonsCount = 3;
            internal const int MaxVerticalButtonsCount = 15;
        }

        internal class EventNames
        {
            internal const string StartingBot = "StartingBot";
            internal const string NotSupportedUpdateType = "NotSupportedUpdateType";
            internal const string ExpectedUpdateType = "ExpectedUpdateType";
            internal const string RuntimeError = "RuntimeError";
            internal const string Critical = "CRITICAL";
        }

        internal class Common
        {
            internal const string DateTimeFormatDateFirst = "dd.MM.yyyy HH:mm:ss";

            internal const string DateTimeFormatHoursFirst = "HH:mm:ss dd.MM.yyyy";

            internal const string DateFormat = "dd.MM.yyyy";

            internal const string TimeFormatTimeSpan = @"hh\:mm\:ss";
        }

        internal class Exercise
        {
            internal const string FindResultsByDateFormat = @"Допустимый формат:
<b>13.12</b>
<b>13.12.2000</b>
<b>2000.13.12</b>
<b>13/12</b>
<b>13/12/2000</b>
<b>2000/13/12</b>
<b>13-12</b>
<b>13-12-2000</b>
<b>2000-13-12</b>
<b>13 12</b>
<b>13 12 2000</b>
<b>2000 13 12</b>";

            internal static string[] ValidDateFormats = ["dd.MM", "dd.MM.yyyy", "yyyy.MM.dd", "dd/MM", "dd/MM/yyyy", "yyyy/MM/dd", "dd-MM", "dd-MM-yyyy", "yyyy-MM-dd", "dd MM", "dd MM yyyy", "yyyy MM dd"];

            internal const string ExamplesTypesExercise = @$"Доступные типы упражений:
<b>0</b> - только кол-во повторений (например, подтягивания)
<b>1</b> - вес и кол-во повторений (например, жим лёжа)
<b>2</b> - таймер (например, бег)
<b>3</b> - свободный формат результата (например, отработка на груше)

(Тип упражнения всегда можно поменять в <b>настройках</b>)";

            internal const string InputFormatExercise = @"Формат общего ввода: [название]-[тип]. 
Пример единичного ввода: Жим лёжа-0
Пример множественного ввода: Жим лёжа-0;Становая тяга-0;Прыжки на скакалке-2;...";

        }

        internal class ResultExercise
        {
            internal const string InputFormatExerciseResultCount = @"Формат общего ввода: [кол-во повторений].
Пример единичного ввода: 25
Пример множественного ввода: 25 10 5";

            internal const string InputFormatExerciseResultWeightCount = @"Формат общего ввода: [вес] [кол-во повторений].
Пример единичного ввода: 25 10
Пример множественного ввода: 25 10;35 10;45 10";

            internal const string InputFormatExerciseResultTimer = "Timer";

            internal const string InputFormatExerciseResultFreeResult = @"Формат общего ввода: [Свободная запись до 80 символов].
Пример ввода: Пробежка 10 км/1.25 ч.";
        }

        internal class Log
        {
            internal const int ShowLimit = 1500;
        }
    }
}