using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Microsoft.IO;
using System.Drawing;
using WorkoutStorageBot.BusinessLogic.Extensions;
using WorkoutStorageBot.BusinessLogic.Helpers.Stream;
using WorkoutStorageBot.Consts;
using WorkoutStorageBot.Core.Helpers;
using WorkoutStorageBot.Model.DTO.BusinessLogic;
using WorkoutStorageModels.Entities.BusinessLogic;

namespace WorkoutStorageBot.BusinessLogic.Helpers.Export
{
    internal static class ExcelExportHelper
    {
        internal static async Task<RecyclableMemoryStream> GetExcelFile(List<DTOCycle> allUserCycles,
                                                                        IQueryable<ResultExercise> allUserResultsExercises,
                                                                        int monthFilterPeriod,
                                                                        TimeZoneInfo timeZone,
                                                                        CancellationToken cancellationToken)
        {
            DateTime filterDateTime = await CommonExportHelper.GetFilterDateTime(monthFilterPeriod, allUserResultsExercises, timeZone, cancellationToken);
            IQueryable<ResultExercise> resultExercisesByFilterData = CommonExportHelper.GetResultExercisesByFilterDate(allUserResultsExercises, filterDateTime);

            var allFilteredEntities = await resultExercisesByFilterData.ToListAsync(cancellationToken);

            var resultsLookup = allFilteredEntities.Select(y => y.ToDTOResultExercise())
                                                   .ToLookup(r => r.ExerciseId);

            RecyclableMemoryStream recyclableMemoryStream = StreamHelper.RecyclableMSManager.GetStream();

            using (XLWorkbook workbook = new XLWorkbook())
            {
                IXLWorksheet mainSheet = workbook.AddWorksheet("Workout");

                int startPosition = 1;

                // init start positions
                Point informationAboutSelectedPeriodPoint = new Point(startPosition, 2);

                Point startCyclePoint = new Point(startPosition, 4);
                Point endCyclePoint = new Point(startPosition, 4);
                Point startDayPoint = new Point(startPosition, startCyclePoint.Y + 1);
                Point endDayPoint = new Point(startPosition, startCyclePoint.Y + 1);
                Point exercisePoint = new Point(startPosition, startDayPoint.Y + 1);
                Point resultTitlePoint = new Point(startPosition, exercisePoint.Y + 1);
                Point resultExercisePoint = new Point(startPosition, resultTitlePoint.Y + 1);

                int maxResultExercisePointY = resultExercisePoint.Y;

                int newCyclePointY = 0;

                string informationAboutSelectedPeriod = filterDateTime > DateTime.MinValue
                                ? $"Временной промежуток формирования данных {TimeHelper.FormatUtcAsUserLocalDateTime(filterDateTime, timeZone, CommonConsts.Common.DateFormat)} - {TimeHelper.FormatUtcAsUserLocalDateTime(filterDateTime.AddMonths(monthFilterPeriod), timeZone, CommonConsts.Common.DateFormat)}"
                                : "Тренировки, зафиксированные за всё время";

                // informationAboutSelectedPeriod
                SetStyle(mainSheet.Range(informationAboutSelectedPeriodPoint.Y, informationAboutSelectedPeriodPoint.X,
                        informationAboutSelectedPeriodPoint.Y, informationAboutSelectedPeriodPoint.X + 7),
                        needMerge: true,
                        needBorder: true,
                        backgroundCellColor: Color.Azure);
                mainSheet.Cell(informationAboutSelectedPeriodPoint.Y, informationAboutSelectedPeriodPoint.X).Value = informationAboutSelectedPeriod;

                int resultExerciseRowNumber = 0;

                foreach (DTOCycle cycle in allUserCycles)
                {
                    foreach (DTODay day in cycle.Days)
                    {
                        foreach (DTOExercise exercise in day.Exercises)
                        {
                            SetExerciseName(mainSheet, exercise.Name, exercisePoint);

                            SetResultTitle(mainSheet, resultTitlePoint);

                            DateTime tempDate = DateTime.MinValue;

                            exercise.ResultsExercise = resultsLookup[exercise.Id].ToList();

                            foreach (DTOResultExercise resultExercise in exercise.ResultsExercise)
                            {
                                bool isNeedWriteDate = false;

                                DateTime resultLocalDate = TimeHelper.ConvertUtcToUserLocalDateTime(resultExercise.DateTime, timeZone).Date;

                                if (tempDate != resultLocalDate)
                                {
                                    tempDate = resultLocalDate;
                                    isNeedWriteDate = true;
                                }

                                SetResultExercise(mainSheet, ++resultExerciseRowNumber, resultExercise, resultLocalDate, resultExercisePoint, isNeedWriteDate);

                                // shift to next (row) resultExercisePoint
                                resultExercisePoint.X = exercisePoint.X;
                                resultExercisePoint.Y += 1;
                            }

                            resultExerciseRowNumber = 0;

                            if (resultExercisePoint.Y > maxResultExercisePointY)
                                maxResultExercisePointY = resultExercisePoint.Y;

                            // shift to next exercisePoint,
                            exercisePoint.X += 4;

                            // shift to next resultTitlePoint
                            resultTitlePoint.X = exercisePoint.X;

                            // shift to next resultExercisePoint
                            resultExercisePoint.X = resultTitlePoint.X;
                            resultExercisePoint.Y = resultTitlePoint.Y + 1;
                        }

                        // calculate endDayPoint
                        if (day.Exercises.Count == 0)
                            endDayPoint = new Point(startDayPoint.X + 1, startDayPoint.Y);
                        else
                            endDayPoint = new Point(exercisePoint.X - 1, startDayPoint.Y);

                        SetDayName(mainSheet, day.Name, startDayPoint, endDayPoint);

                        // shift to next day
                        startDayPoint.X = endDayPoint.X + 1;
                    }

                    // calculate endCyclePoint
                    endCyclePoint = new Point(endDayPoint.X, startCyclePoint.Y);
                    SetCycleName(mainSheet, cycle.Name, startCyclePoint, endCyclePoint);

                    // shift to next cycle
                    newCyclePointY = maxResultExercisePointY + 3;
                    if (newCyclePointY <= endCyclePoint.Y) // case ResultExercise hasnt elements 
                        newCyclePointY = endCyclePoint.Y + 3;

                    startCyclePoint = new Point(startPosition, newCyclePointY);
                    startDayPoint = new Point(startPosition, startCyclePoint.Y + 1);
                    exercisePoint = new Point(startPosition, startDayPoint.Y + 1);
                    resultTitlePoint = new Point(startPosition, exercisePoint.Y + 1);
                    resultExercisePoint = new Point(startPosition, resultTitlePoint.Y + 1);
                }

                mainSheet.ColumnsUsed().AdjustToContents();

                cancellationToken.ThrowIfCancellationRequested();
                workbook.SaveAs(recyclableMemoryStream);

                if (recyclableMemoryStream.CanSeek && recyclableMemoryStream.Position != 0)
                    recyclableMemoryStream.Position = 0;

                return recyclableMemoryStream;
            }
        }

        private static void SetExerciseName(IXLWorksheet worksheet, string exerciseName, Point exercisePoint)
        {
            Point endExercisePoint = new Point(exercisePoint.X + 3, exercisePoint.Y);

            SetStyle(worksheet.Range(exercisePoint.Y, exercisePoint.X, endExercisePoint.Y, endExercisePoint.X), needMerge: true, needBorder: true, backgroundCellColor: Color.NavajoWhite);
            worksheet.Cell(exercisePoint.Y, exercisePoint.X).Value = exerciseName;
        }

        private static void SetResultTitle(IXLWorksheet worksheet, Point resultTitlePoint)
        {
            SetStyle(worksheet.Range(resultTitlePoint.Y, resultTitlePoint.X, resultTitlePoint.Y, resultTitlePoint.X), needBorder: true, backgroundCellColor: Color.Salmon);
            worksheet.Cell(resultTitlePoint.Y, resultTitlePoint.X).Value = "Дата";

            resultTitlePoint.X += 1;
            SetStyle(worksheet.Range(resultTitlePoint.Y, resultTitlePoint.X, resultTitlePoint.Y, resultTitlePoint.X), needBorder: true, backgroundCellColor: Color.SkyBlue);
            worksheet.Cell(resultTitlePoint.Y, resultTitlePoint.X).Value = "Кол-во";

            resultTitlePoint.X += 1;
            SetStyle(worksheet.Range(resultTitlePoint.Y, resultTitlePoint.X, resultTitlePoint.Y, resultTitlePoint.X), needBorder: true, backgroundCellColor: Color.DarkSeaGreen);
            worksheet.Cell(resultTitlePoint.Y, resultTitlePoint.X).Value = "Вес";

            resultTitlePoint.X += 1;
            SetStyle(worksheet.Range(resultTitlePoint.Y, resultTitlePoint.X, resultTitlePoint.Y, resultTitlePoint.X), needBorder: true, backgroundCellColor: Color.LightCyan);
            worksheet.Cell(resultTitlePoint.Y, resultTitlePoint.X).Value = "Свободный рез.";
        }

        private static void SetResultExercise(IXLWorksheet worksheet, int rowNumber, DTOResultExercise resultExercise, DateTime resultLocalDate, Point resultExercisePoint, bool isNeedWriteDate = true)
        {
            Color backgroundCellColor = GetColorForRow(rowNumber);

            SetStyle(worksheet.Range(resultExercisePoint.Y, resultExercisePoint.X, resultExercisePoint.Y, resultExercisePoint.X), needBorder: true, needBold: true, backgroundCellColor: Color.Yellow);
            if (isNeedWriteDate)
                worksheet.Cell(resultExercisePoint.Y, resultExercisePoint.X).Value = resultLocalDate.ToString(CommonConsts.Common.DateFormat);

            resultExercisePoint.X += 1;
            SetStyle(worksheet.Range(resultExercisePoint.Y, resultExercisePoint.X, resultExercisePoint.Y, resultExercisePoint.X), needBorder: true, backgroundCellColor: backgroundCellColor);
            SetCellValue(worksheet.Cell(resultExercisePoint.Y, resultExercisePoint.X), resultExercise.Count);

            resultExercisePoint.X += 1;
            SetStyle(worksheet.Range(resultExercisePoint.Y, resultExercisePoint.X, resultExercisePoint.Y, resultExercisePoint.X), needBorder: true, backgroundCellColor: backgroundCellColor);
            SetCellValue(worksheet.Cell(resultExercisePoint.Y, resultExercisePoint.X), resultExercise.Weight);

            resultExercisePoint.X += 1;
            SetStyle(worksheet.Range(resultExercisePoint.Y, resultExercisePoint.X, resultExercisePoint.Y, resultExercisePoint.X), needBorder: true, needWrapText: true, backgroundCellColor: backgroundCellColor);
            worksheet.Cell(resultExercisePoint.Y, resultExercisePoint.X).Value = resultExercise.FreeResult;
        }

        private static void SetDayName(IXLWorksheet worksheet, string dayName, Point startDayPoint, Point endDayPoint)
        {
            SetStyle(worksheet.Range(startDayPoint.Y, startDayPoint.X, endDayPoint.Y, endDayPoint.X), needMerge: true, needBorder: true, backgroundCellColor: Color.Gold);
            worksheet.Cell(startDayPoint.Y, startDayPoint.X).Value = dayName;
        }

        private static void SetCycleName(IXLWorksheet worksheet, string cycleName, Point startCyclePoint, Point endCyclePoint)
        {
            SetStyle(worksheet.Range(startCyclePoint.Y, startCyclePoint.X, endCyclePoint.Y, endCyclePoint.X), needMerge: true, needBorder: true, backgroundCellColor: Color.PaleGreen);
            worksheet.Cell(startCyclePoint.Y, startCyclePoint.X).Value = cycleName;
        }

        private static void SetStyle(IXLRange range,
                                     bool needMerge = false,
                                     bool needBorder = false,
                                     bool needWrapText = false,
                                     bool needBold = false,
                                     Color backgroundCellColor = default,
                                     XLAlignmentHorizontalValues horizontalAlignment = XLAlignmentHorizontalValues.Center,
                                     XLAlignmentVerticalValues verticalAlignment = XLAlignmentVerticalValues.Center)
        {
            if (backgroundCellColor == default)
                backgroundCellColor = Color.White;

            if (needMerge && (range.RowCount() > 1 || range.ColumnCount() > 1))
                range.Merge();

            if (needBorder)
                range.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

            range.Style.Alignment.Vertical = verticalAlignment;
            range.Style.Alignment.Horizontal = horizontalAlignment;
            range.Style.Fill.PatternType = XLFillPatternValues.Solid;
            range.Style.Fill.BackgroundColor = XLColor.FromColor(backgroundCellColor);
            range.Style.Alignment.WrapText = needWrapText;
            range.Style.Font.Bold = needBold;
        }

        private static void SetCellValue(IXLCell cell, int? value)
        {
            if (value.HasValue)
                cell.Value = value.Value;
            else
                cell.Value = Blank.Value;
        }

        private static void SetCellValue(IXLCell cell, float? value)
        {
            if (value.HasValue)
                cell.Value = value.Value;
            else
                cell.Value = Blank.Value;
        }

        private static Color GetColorForRow(int rowNumber)
        {
            if (rowNumber % 2 == 0)
                return Color.Gainsboro;
            else
                return Color.White;
        }
    }
}