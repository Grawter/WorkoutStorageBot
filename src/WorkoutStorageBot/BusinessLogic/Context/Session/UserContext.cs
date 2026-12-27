using WorkoutStorageBot.BusinessLogic.Enums;
using WorkoutStorageBot.BusinessLogic.Helpers.Crypto;
using WorkoutStorageBot.Model.DTO.BusinessLogic;
using WorkoutStorageBot.Model.DTO.Context;

namespace WorkoutStorageBot.BusinessLogic.Context.Session
{
    internal class UserContext
    {
        internal DTOUserInformation UserInformation { get; }
        
        internal Roles Roles { get; }
        
        internal DTOCycle? ActiveCycle { get; private set; }

        internal DataManager DataManager { get; }

        internal Navigation Navigation { get; }

        internal string CallBackId { get; private set; } = string.Empty;

        internal UserContext(DTOUserInformation userInformation, Roles currentRoles = Roles.User)
        {
            UserInformation = userInformation;

            Roles = currentRoles;

            ActiveCycle = UserInformation.Cycles.SingleOrDefault(c => c.IsActive);

            DataManager = new();

            Navigation = new();
        }

        internal void SetNewActiveCycleForce(DTOCycle cycle)
        {
            ActiveCycle = cycle;
            ActiveCycle.IsActive = true;
        }

        internal void GenerateNewCallBackId()
        {
            CallBackId = CryptographyHelper.CreateRandomCallBackQueryId();
        }

        internal UserContextSnapshot ToSnapshot()
        {
            return new UserContextSnapshot()
            {
                UserInformation = UserInformation,
                Roles = Roles,
                ActiveCycle = ActiveCycle,
                CallBackId = CallBackId,
                CurrentCycle = DataManager.CurrentCycle,
                CurrentDay = DataManager.CurrentDay,
                CurrentExercise = DataManager.CurrentExercise,
                TempExercises = DataManager.TempExercises,
                TempResultsExercise = DataManager.TempResultsExercise,
                ExerciseTimer = DataManager.ExerciseTimer,
                MessageNavigationTarget = Navigation.MessageNavigationTarget,
                QueryFrom = Navigation.QueryFrom,
            };
        }

        internal static UserContext FromSnapshot(UserContextSnapshot snapshot)
        {
            ArgumentNullException.ThrowIfNull(snapshot);

            UserContext userContext = new UserContext(snapshot.UserInformation, snapshot.Roles);

            // ActiveCycle берём из снимка, а не вычисленный в конструкторе:
            // нужно сохранить тот же экземпляр, что лежит в UserInformation.Cycles
            userContext.ActiveCycle = snapshot.ActiveCycle;
            userContext.CallBackId = snapshot.CallBackId;

            userContext.DataManager.RestoreState(snapshot.CurrentCycle,
                                                 snapshot.CurrentDay,
                                                 snapshot.CurrentExercise,
                                                 snapshot.TempExercises,
                                                 snapshot.TempResultsExercise,
                                                 snapshot.ExerciseTimer);

            userContext.Navigation.RestoreState(snapshot.MessageNavigationTarget, snapshot.QueryFrom);

            return userContext;
        }
    }
}