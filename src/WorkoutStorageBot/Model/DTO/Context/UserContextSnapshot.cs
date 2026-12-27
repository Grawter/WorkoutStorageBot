using WorkoutStorageBot.BusinessLogic.Enums;
using WorkoutStorageBot.Model.DTO.BusinessLogic;

namespace WorkoutStorageBot.Model.DTO.Context
{
    /// <summary>
    /// Снимок UserContext для хранения во внешнем кэше (Redis).
    /// Только публичные get/set-свойства: у UserContext/DataManager/Navigation сеттеры приватные, напрямую они не сериализуются.
    /// Ссылочная идентичность графа (ActiveCycle и Current* — те же экземпляры, что лежат в Cycles/Days/Exercises)
    /// сохраняется за счёт ReferenceHandler.Preserve при сериализации/десериализации.
    /// </summary>
    internal class UserContextSnapshot
    {
        public required DTOUserInformation UserInformation { get; set; }
        public Roles Roles { get; set; }
        public DTOCycle? ActiveCycle { get; set; }
        public string CallBackId { get; set; } = string.Empty;
        public DTOCycle? CurrentCycle { get; set; }
        public DTODay? CurrentDay { get; set; }
        public DTOExercise? CurrentExercise { get; set; }
        public List<DTOExercise>? TempExercises { get; set; }
        public List<DTOResultExercise>? TempResultsExercise { get; set; }
        public DateTime ExerciseTimer { get; set; }
        public MessageNavigationTarget MessageNavigationTarget { get; set; }
        public QueryFrom QueryFrom { get; set; }
    }
}