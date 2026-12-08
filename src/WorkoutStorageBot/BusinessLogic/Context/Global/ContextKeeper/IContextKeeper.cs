using WorkoutStorageBot.BusinessLogic.Context.Session;

namespace WorkoutStorageBot.BusinessLogic.Context.Global.ContextKeeper
{
    internal interface IContextKeeper
    {
        bool HasUserContext(long userID);

        UserContext? GetUserContext(long userID);

        void SetUserContext(long userID, UserContext userContext);

        void RemoveUserContext(long userID);

        int UserContextsCount { get; }

        IEnumerable<long> GetUserIdsFromUserContexts();
    }
}