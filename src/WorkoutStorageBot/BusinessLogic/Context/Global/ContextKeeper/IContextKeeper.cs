using WorkoutStorageBot.BusinessLogic.Context.Session;

namespace WorkoutStorageBot.BusinessLogic.Context.Global.ContextKeeper
{
    internal interface IContextKeeper
    {
        Task<bool> HasUserContext(long userID, CancellationToken cancellationToken);
        Task<UserContext?> GetUserContext(long userID, CancellationToken cancellationToken);
        Task SetUserContext(long userID, UserContext userContext, CancellationToken cancellationToken);
        Task RemoveUserContext(long userID, CancellationToken cancellationToken);
        Task<int> GetUserContextsCount(CancellationToken cancellationToken);
        Task<IEnumerable<long>> GetUserIdsFromUserContexts(CancellationToken cancellationToken);
    }
}