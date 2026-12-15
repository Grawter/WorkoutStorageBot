using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WorkoutStorageImport;
using WorkoutStorageImport.Models;
using WorkoutStorageModels.Entities.BusinessLogic;

namespace WorkoutStorageImportUnitTests
{
    public class ImportManagerTests : IDisposable
    {
        private readonly SqliteConnection dbConnection;
        private readonly EntityContext entityContext;

        private readonly string json;

        public ImportManagerTests()
        {
            dbConnection = new SqliteConnection("Data Source=:memory:");
            dbConnection.Open();

            DbContextOptions<EntityContext> options = new DbContextOptionsBuilder<EntityContext>()
                //.EnableSensitiveDataLogging()
                //.LogTo(message => Debug.WriteLine(message), LogLevel.Information)
                .UseSqlite(dbConnection)
                .Options;

            entityContext = new EntityContext(options);
            entityContext.Database.OpenConnection();
            entityContext.Database.EnsureCreated();

            json = """
                                {
                  "Id": 1,
                  "Cycles": [
                    {
                      "Id": 1,
                      "Name": "Cycle1",
                      "Days": [
                        {
                          "Id": 1,
                          "Name": "Day11",
                          "Exercises": [
                            {
                              "Id": 1,
                              "Name": "Exercise111",
                              "Mode": 0,
                              "ResultsExercise": [
                                {
                                  "Id": 1,
                                  "Count": 10,
                                  "DateTime": "2024-01-15T00:00:00",
                                  "ExerciseId": 1
                                },
                                {
                                  "Id": 2,
                                  "Count": 20,
                                  "DateTime": "2024-01-15T00:00:00",
                                  "ExerciseId": 1
                                }
                              ],
                              "DayId": 1,
                              "IsArchive": false
                            },
                            {
                              "Id": 2,
                              "Name": "Exercise112",
                              "Mode": 0,
                              "ResultsExercise": [
                                {
                                  "Id": 3,
                                  "Count": 30,
                                  "DateTime": "2024-01-16T00:00:00",
                                  "ExerciseId": 2
                                },
                                {
                                  "Id": 4,
                                  "Count": 40,
                                  "DateTime": "2024-01-16T00:00:00",
                                  "ExerciseId": 2
                                }
                              ],
                              "DayId": 1,
                              "IsArchive": false
                            }
                          ],
                          "CycleId": 1,
                          "IsArchive": false
                        },
                        {
                          "Id": 2,
                          "Name": "Day12",
                          "Exercises": [
                            {
                              "Id": 3,
                              "Name": "Exercise121",
                              "Mode": 1,
                              "ResultsExercise": [
                                {
                                  "Id": 5,
                                  "Count": 10,
                                  "Weight": 20,
                                  "DateTime": "2024-01-17T00:00:00",
                                  "ExerciseId": 3
                                },
                                {
                                  "Id": 6,
                                  "Count": 20,
                                  "Weight": 30,
                                  "DateTime": "2024-01-17T00:00:00",
                                  "ExerciseId": 3
                                }
                              ],
                              "DayId": 2,
                              "IsArchive": false
                            },
                            {
                              "Id": 4,
                              "Name": "Exercise122",
                              "Mode": 1,
                              "ResultsExercise": [
                                {
                                  "Id": 7,
                                  "Count": 30,
                                  "Weight": 40,
                                  "DateTime": "2024-01-18T00:00:00",
                                  "ExerciseId": 4
                                },
                                {
                                  "Id": 8,
                                  "Count": 40,
                                  "Weight": 50,
                                  "DateTime": "2024-01-18T00:00:00",
                                  "ExerciseId": 4
                                }
                              ],
                              "DayId": 2,
                              "IsArchive": false
                            }
                          ],
                          "CycleId": 1,
                          "IsArchive": false
                        }
                      ],
                      "UserInformationId": 1,
                      "IsActive": true,
                      "IsArchive": false
                    },
                    {
                      "Id": 2,
                      "Name": "Cycle2",
                      "Days": [
                        {
                          "Id": 3,
                          "Name": "Day21",
                          "Exercises": [
                            {
                              "Id": 5,
                              "Name": "Exercise211",
                              "Mode": 2,
                              "ResultsExercise": [
                                {
                                  "Id": 9,
                                  "FreeResult": "Timer: 123",
                                  "DateTime": "2024-01-19T00:00:00",
                                  "ExerciseId": 5
                                },
                                {
                                  "Id": 10,
                                  "FreeResult": "Timer: 456",
                                  "DateTime": "2024-01-19T00:00:00",
                                  "ExerciseId": 5
                                }
                              ],
                              "DayId": 3,
                              "IsArchive": false
                            },
                            {
                              "Id": 6,
                              "Name": "Exercise212",
                              "Mode": 2,
                              "ResultsExercise": [
                                {
                                  "Id": 11,
                                  "FreeResult": "Timer: 789",
                                  "DateTime": "2024-01-20T00:00:00",
                                  "ExerciseId": 6
                                },
                                {
                                  "Id": 12,
                                  "FreeResult": "Timer: 101",
                                  "DateTime": "2024-01-20T00:00:00",
                                  "ExerciseId": 6
                                }
                              ],
                              "DayId": 3,
                              "IsArchive": false
                            }
                          ],
                          "CycleId": 2,
                          "IsArchive": false
                        },
                        {
                          "Id": 4,
                          "Name": "Day22",
                          "Exercises": [
                            {
                              "Id": 7,
                              "Name": "Exercise221",
                              "Mode": 3,
                              "ResultsExercise": [
                                {
                                  "Id": 13,
                                  "FreeResult": "SomeText1",
                                  "DateTime": "2024-01-21T00:00:00",
                                  "ExerciseId": 7
                                },
                                {
                                  "Id": 14,
                                  "FreeResult": "SomeText2",
                                  "DateTime": "2024-01-21T00:00:00",
                                  "ExerciseId": 7
                                }
                              ],
                              "DayId": 4,
                              "IsArchive": false
                            },
                            {
                              "Id": 8,
                              "Name": "Exercise222",
                              "Mode": 3,
                              "ResultsExercise": [
                                {
                                  "Id": 15,
                                  "FreeResult": "SomeText3",
                                  "DateTime": "2024-01-22T00:00:00",
                                  "ExerciseId": 8
                                },
                                {
                                  "Id": 16,
                                  "FreeResult": "SomeText4",
                                  "DateTime": "2024-01-22T00:00:00",
                                  "ExerciseId": 8
                                }
                              ],
                              "DayId": 4,
                              "IsArchive": false
                            }
                          ],
                          "CycleId": 2,
                          "IsArchive": false
                        }
                      ],
                      "UserInformationId": 1,
                      "IsActive": false,
                      "IsArchive": true
                    }
                  ]
                }
                """;
        }

        [Fact]
        public async Task ExecuteImport_WithUserInformationAndJson_ShouldAddAllEntities()
        {
            // Arrange
            UserInformation userInformation = new UserInformation()
            { 
                Id = 1,
                FirstName = "TestUser",
                Username = "@TestUser"
            };

            await entityContext.UsersInformation.AddAsync(userInformation, TestContext.Current.CancellationToken);
            await entityContext.SaveChangesAsync(TestContext.Current.CancellationToken);

            // Act
            ImportManager importManager = new ImportManager(entityContext);

            importManager.ImportResult.Should().Be("Результат будет сформирован после вызова метода 'ExecuteImport'");

            importManager.ExecuteImport(userInformation, json);

            // Assert
            entityContext.Cycles.Count().Should().Be(2);
            entityContext.Days.Count().Should().Be(4);
            entityContext.Exercises.Count().Should().Be(8);
            entityContext.ResultsExercises.Count().Should().Be(16);
            entityContext.ImportInfo.Count().Should().Be(2 + 4 + 8 + 16);

            importManager.ImportResult.Should().Be(@"Для пользователя с userInformationID = '1'/telegramID = '0'/username = '@TestUser' было импортированно: 
2 циклов,
4 дней,
8 упражнений,
16 результатов упражнений.
-----------------------
Всего импортированно записей: 30
");
        }

        [Fact]
        public async Task ExecuteImport_RepeatedWithSameJson_ShouldBeIdempotent()
        {
            // Arrange
            UserInformation userInformation = new UserInformation()
            {
                Id = 1,
                FirstName = "TestUser",
                Username = "@TestUser"
            };

            await entityContext.UsersInformation.AddAsync(userInformation, TestContext.Current.CancellationToken);
            await entityContext.SaveChangesAsync(TestContext.Current.CancellationToken);

            ImportManager importManager = new ImportManager(entityContext);

            // Act
            importManager.ExecuteImport(userInformation, json);

            int cyclesAfterFirst = entityContext.Cycles.Count();
            int daysAfterFirst = entityContext.Days.Count();
            int exercisesAfterFirst = entityContext.Exercises.Count();
            int resultsAfterFirst = entityContext.ResultsExercises.Count();
            int importInfoAfterFirst = entityContext.ImportInfo.Count();

            importManager.ExecuteImport(userInformation, json);

            // Assert
            entityContext.Cycles.Count().Should().Be(cyclesAfterFirst);
            entityContext.Days.Count().Should().Be(daysAfterFirst);
            entityContext.Exercises.Count().Should().Be(exercisesAfterFirst);
            entityContext.ResultsExercises.Count().Should().Be(resultsAfterFirst);
            entityContext.ImportInfo.Count().Should().Be(importInfoAfterFirst);

            importManager.ImportResult.Should().Be(@"Для пользователя с userInformationID = '1'/telegramID = '0'/username = '@TestUser' было импортированно: 
0 циклов,
0 дней,
0 упражнений,
0 результатов упражнений.
-----------------------
Всего импортированно записей: 0
");
        }

        [Fact]
        public async Task ExecuteImport_WithUserInformationAndJsonAndWrongUserInformationId_ShouldAddAllEntities()
        {
            // Arrange
            UserInformation userInformation = new UserInformation()
            {
                Id = 1,
                FirstName = "TestUser",
                Username = "@TestUser"
            };

            await entityContext.UsersInformation.AddAsync(userInformation, TestContext.Current.CancellationToken);
            await entityContext.SaveChangesAsync(TestContext.Current.CancellationToken);

            string jsonWithWrongUserId = json.Replace(
                "\"UserInformationId\": 1",
                "\"UserInformationId\": 2");

            jsonWithWrongUserId.Should().NotBe(json); // защита от опечатки в Replace

            ImportManager importManager = new ImportManager(entityContext);

            // Act
            Action act = () => importManager.ExecuteImport(userInformation, jsonWithWrongUserId);

            // Assert
            act.Should().Throw<InvalidOperationException>()
                        .WithMessage($"Не соответствие! Cycle.Id={1}: Cycle.UserInformationId={2} != UserInformation.Id={userInformation.Id}");

            entityContext.Cycles.Count().Should().Be(0);
            entityContext.ImportInfo.Count().Should().Be(0);
        }

        public void Dispose()
        {
            dbConnection.Dispose();
            entityContext.Dispose();
        }
    }
}