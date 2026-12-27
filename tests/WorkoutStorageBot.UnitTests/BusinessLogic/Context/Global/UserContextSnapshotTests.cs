using FluentAssertions;
using System.Text.Json;
using System.Text.Json.Serialization;
using WorkoutStorageBot.BusinessLogic.Context.Session;
using WorkoutStorageBot.BusinessLogic.Enums;
using WorkoutStorageBot.Core.Extensions;
using WorkoutStorageBot.Model.DTO.BusinessLogic;
using WorkoutStorageBot.Model.DTO.Context;
using WorkoutStorageBot.UnitTests.Builders;
using WorkoutStorageModels.Entities.BusinessLogic;

namespace WorkoutStorageBot.UnitTests.BusinessLogic.Context.Session
{
    public class UserContextSnapshotTests
    {
        // Те же настройки, что в RedisContextKeeper: без Preserve граф DTO с обратными ссылками не сериализуется
        private static readonly JsonSerializerOptions jsonSerializerOptions = new JsonSerializerOptions
        {
            ReferenceHandler = ReferenceHandler.Preserve,
        };

        [Fact]
        public void RoundTrip_WithFullContext_ShouldPreserveStateAndReferenceIdentity()
        {
            // Arrange
            DateTime exerciseTimer = new DateTime(2026, 1, 15, 12, 30, 45, 123, DateTimeKind.Utc);
            DateTime resultDateTime = new DateTime(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc);

            UserContext userContext = CreateFullUserContext(exerciseTimer, resultDateTime);

            // Act
            string json = JsonSerializer.Serialize(userContext.ToSnapshot(), jsonSerializerOptions);
            UserContextSnapshot restoredSnapshot = JsonSerializer.Deserialize<UserContextSnapshot>(json, jsonSerializerOptions).ThrowIfNull();
            UserContext restoredUserContext = UserContext.FromSnapshot(restoredSnapshot);

            // Assert
            // Это копия, а не тот же экземпляр — на этом держится save-back в распределённом режиме
            restoredUserContext.Should().NotBeSameAs(userContext);

            restoredUserContext.UserInformation.UserId.Should().Be(userContext.UserInformation.UserId);
            restoredUserContext.UserInformation.Username.Should().Be(userContext.UserInformation.Username);
            restoredUserContext.UserInformation.TimeZoneId.Should().Be(userContext.UserInformation.TimeZoneId);
            restoredUserContext.Roles.Should().Be(Roles.Admin);
            restoredUserContext.CallBackId.Should().Be(userContext.CallBackId);

            // Ссылочная идентичность: ActiveCycle и Current* — те же экземпляры, что лежат в графе
            restoredUserContext.ActiveCycle.Should().NotBeNull();
            restoredUserContext.ActiveCycle.Should().BeSameAs(restoredUserContext.UserInformation.Cycles.Single());
            restoredUserContext.DataManager.CurrentCycle.Should().BeSameAs(restoredUserContext.ActiveCycle);
            restoredUserContext.DataManager.CurrentDay.Should().BeSameAs(restoredUserContext.ActiveCycle.Days.Single());
            restoredUserContext.DataManager.CurrentExercise.Should().BeSameAs(restoredUserContext.ActiveCycle.Days.Single().Exercises.Single());

            // Обратные ссылки не порвались и не размножили объекты
            restoredUserContext.ActiveCycle.UserInformation.Should().BeSameAs(restoredUserContext.UserInformation);
            restoredUserContext.DataManager.CurrentDay.Cycle.Should().BeSameAs(restoredUserContext.DataManager.CurrentCycle);
            restoredUserContext.DataManager.CurrentExercise.Day.Should().BeSameAs(restoredUserContext.DataManager.CurrentDay);

            // RestoreState не должен сбрасывать временные данные и навигацию (в отличие от SetCurrentDomain)
            restoredUserContext.DataManager.TempExercises.Should().NotBeNull();
            restoredUserContext.DataManager.TempExercises.Should().ContainSingle(e => e.Name == "TempExercise");
            restoredUserContext.DataManager.TempResultsExercise.Should().NotBeNull();
            restoredUserContext.DataManager.TempResultsExercise.Should().ContainSingle(r => r.Count == 10);
            restoredUserContext.DataManager.TempResultsExercise.Single().DateTime.Should().Be(resultDateTime);

            restoredUserContext.DataManager.ExerciseTimer.Should().Be(exerciseTimer);
            restoredUserContext.DataManager.ExerciseTimer.Kind.Should().Be(DateTimeKind.Utc);

            restoredUserContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.AddResultForExercise);
            restoredUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.Settings);
        }

        [Fact]
        public void RoundTrip_WithEmptyContext_ShouldPreserveDefaults()
        {
            // Arrange
            DTOModelBuilder DTOModelBuilder = new DTOModelBuilder().WithDTOUserInformation();
            UserContext userContext = new UserContext(DTOModelBuilder.DTOTestUserInformation);

            // Act
            string json = JsonSerializer.Serialize(userContext.ToSnapshot(), jsonSerializerOptions);
            UserContextSnapshot restoredSnapshot = JsonSerializer.Deserialize<UserContextSnapshot>(json, jsonSerializerOptions).ThrowIfNull();
            UserContext restoredUserContext = UserContext.FromSnapshot(restoredSnapshot);

            // Assert
            restoredUserContext.Roles.Should().Be(Roles.User);
            restoredUserContext.CallBackId.Should().BeEmpty();
            restoredUserContext.ActiveCycle.Should().BeNull();
            restoredUserContext.DataManager.CurrentCycle.Should().BeNull();
            restoredUserContext.DataManager.CurrentDay.Should().BeNull();
            restoredUserContext.DataManager.CurrentExercise.Should().BeNull();
            restoredUserContext.DataManager.TempExercises.Should().BeNull();
            restoredUserContext.DataManager.TempResultsExercise.Should().BeNull();
            restoredUserContext.DataManager.ExerciseTimer.Should().Be(DateTime.MinValue);
            restoredUserContext.Navigation.MessageNavigationTarget.Should().Be(MessageNavigationTarget.Default);
            restoredUserContext.Navigation.QueryFrom.Should().Be(QueryFrom.NoMatter);
        }

        [Fact]
        public void Serialize_WithFullContext_ShouldEmitReferenceMetadata()
        {
            // Arrange
            UserContext userContext = CreateFullUserContext(DateTime.UtcNow, DateTime.UtcNow);

            // Act
            string json = JsonSerializer.Serialize(userContext.ToSnapshot(), jsonSerializerOptions);

            // Assert
            // Страховка от случайного удаления ReferenceHandler.Preserve:
            // без него обратные ссылки либо порвут идентичность, либо упадут на цикле
            json.Should().Contain("\"$id\"");
            json.Should().Contain("\"$ref\"");
        }

        private static UserContext CreateFullUserContext(DateTime exerciseTimer, DateTime resultDateTime)
        {
            DTOModelBuilder DTOModelBuilder = new DTOModelBuilder().WithDTOUserInformation();
            DTOUserInformation DTOUserInformation = DTOModelBuilder.DTOTestUserInformation;

            UserContext userContext = new UserContext(DTOUserInformation, Roles.Admin);

            DTOCycle cycle = userContext.DataManager.CreateAndSetCurrentCycle("Cycle1", isActive: true, DTOUserInformation);
            DTOUserInformation.Cycles.Add(cycle);
            userContext.SetNewActiveCycleForce(cycle);

            DTODay day = userContext.DataManager.CreateAndSetCurrentDay("Day1");
            cycle.Days.Add(day);

            DTOExercise exercise = new DTOExercise() { Name = "Exercise1", Mode = ExercisesMods.WeightCount };
            exercise.Day = day;
            exercise.DayId = day.Id;
            day.Exercises.Add(exercise);

            // SetCurrentDomain сбрасывает дочерние домены и временные данные,
            // поэтому выставляем текущее упражнение ДО наполнения Temp*
            userContext.DataManager.SetCurrentDomain(exercise);

            List<DTOExercise> tempExercises =
            [
                new DTOExercise() { Name = "TempExercise", Mode = ExercisesMods.Count },
            ];
            userContext.DataManager.TryAddTempExercises(tempExercises, out string? error);
            error.Should().BeNull();

            List<DTOResultExercise> tempResultsExercise =
            [
                new DTOResultExercise() { Count = 10, DateTime = resultDateTime },
            ];
            userContext.DataManager.AddTempResultsExercise(tempResultsExercise);

            userContext.DataManager.SetStartDateTimeToExerciseTimer(exerciseTimer);

            userContext.Navigation.SetMessageNavigationTarget(MessageNavigationTarget.AddResultForExercise);
            userContext.Navigation.SetQueryFrom(QueryFrom.Settings);

            userContext.GenerateNewCallBackId();

            return userContext;
        }
    }
}