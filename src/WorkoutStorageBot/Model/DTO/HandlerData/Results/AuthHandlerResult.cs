namespace WorkoutStorageBot.Model.DTO.HandlerData.Results
{
    internal class AuthHandlerResult : AuthorizedHandlerResult
    {
        internal required bool IsNewContext { get; set; }
    }
}