using System.Collections.Concurrent;
using WorkoutStorageBot.BusinessLogic.Context.Session;

namespace WorkoutStorageBot.BusinessLogic.Context.Global.ContextKeeper
{
    internal class DictionaryAdapterContextKeeper : IContextKeeper
    {
        public DictionaryAdapterContextKeeper()
        {
            contextStore = new ConcurrentDictionary<long, UserContext>();
        }

        private readonly ConcurrentDictionary<long, UserContext> contextStore;

        bool IContextKeeper.HasUserContext(long userID)
            => contextStore.ContainsKey(userID);

        UserContext? IContextKeeper.GetUserContext(long userID)
            => contextStore.GetValueOrDefault(userID);

        void IContextKeeper.SetUserContext(long userID, UserContext userContext)
        {
            if (userID < 1 || userContext == null)
                throw new InvalidOperationException($"Аномалия: Попытка добавления некорректных данных в глобальный контекст!");

            contextStore.AddOrUpdate(userID, userContext, (_, _) => userContext);
        }

        void IContextKeeper.RemoveUserContext(long userID)
            => contextStore.Remove(userID, out UserContext? removedContext);

        int IContextKeeper.UserContextsCount => contextStore.Count;

        IEnumerable<long> IContextKeeper.GetUserIdsFromUserContexts()
            => contextStore.Keys;
    }
}