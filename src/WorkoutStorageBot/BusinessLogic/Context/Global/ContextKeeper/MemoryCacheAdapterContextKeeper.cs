using Microsoft.Extensions.Caching.Memory;
using WorkoutStorageBot.BusinessLogic.Context.Session;

namespace WorkoutStorageBot.BusinessLogic.Context.Global.ContextKeeper
{
    internal class MemoryCacheAdapterContextKeeper : IContextKeeper, IDisposable
    {
        public MemoryCacheAdapterContextKeeper()
        {
            memoryCacheContextStore = new MemoryCache(new MemoryCacheOptions());
            memoryCacheEntryOptions = new MemoryCacheEntryOptions()
                                            .SetSlidingExpiration(TimeSpan.FromHours(6));
        }

        private readonly MemoryCacheEntryOptions memoryCacheEntryOptions;
        private readonly MemoryCache memoryCacheContextStore;

        bool IContextKeeper.HasUserContext(long userID)
            => memoryCacheContextStore.TryGetValue(userID, out UserContext? result);

        UserContext? IContextKeeper.GetUserContext(long userID)
            => memoryCacheContextStore.Get<UserContext?>(userID);

        void IContextKeeper.SetUserContext(long userID, UserContext userContext)
        {
            if (userID < 1 || userContext == null)
                throw new InvalidOperationException($"Аномалия: Попытка добавления некорректных данных в глобальный контекст!");

            memoryCacheContextStore.Set(userID, userContext, memoryCacheEntryOptions);
        }

        void IContextKeeper.RemoveUserContext(long userID)
            => memoryCacheContextStore.Remove(userID);

        int IContextKeeper.UserContextsCount => memoryCacheContextStore.Count;

        IEnumerable<long> IContextKeeper.GetUserIdsFromUserContexts()
            => memoryCacheContextStore.Keys.Cast<long>();

        internal void Dispose()
        {
            memoryCacheContextStore.Dispose();
        }

        void IDisposable.Dispose() 
            => Dispose();
    }
}