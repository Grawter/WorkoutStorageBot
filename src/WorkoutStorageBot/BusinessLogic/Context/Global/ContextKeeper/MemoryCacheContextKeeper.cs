using Microsoft.Extensions.Caching.Memory;
using WorkoutStorageBot.BusinessLogic.Context.Session;

namespace WorkoutStorageBot.BusinessLogic.Context.Global.ContextKeeper
{
    internal class MemoryCacheContextKeeper : IContextKeeper, IDisposable
    {
        public MemoryCacheContextKeeper(int slidingExpirationHours)
        {
            memoryCacheContextStore = new MemoryCache(new MemoryCacheOptions());
            memoryCacheEntryOptions = new MemoryCacheEntryOptions();

            if (slidingExpirationHours > 0)
                memoryCacheEntryOptions.SetSlidingExpiration(TimeSpan.FromHours(slidingExpirationHours));
        }

        private readonly MemoryCacheEntryOptions memoryCacheEntryOptions;
        private readonly MemoryCache memoryCacheContextStore;
        private bool isDisposed = false;

        Task<bool> IContextKeeper.HasUserContext(long userID, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(memoryCacheContextStore.TryGetValue(userID, out UserContext? result));
        }

        Task<UserContext?> IContextKeeper.GetUserContext(long userID, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(memoryCacheContextStore.Get<UserContext?>(userID));
        }

        Task IContextKeeper.SetUserContext(long userID, UserContext userContext, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (userID < 1 || userContext == null)
                throw new InvalidOperationException($"Аномалия: Попытка добавления некорректных данных в глобальный контекст!");

            memoryCacheContextStore.Set(userID, userContext, memoryCacheEntryOptions);
            return Task.CompletedTask;
        }

        Task IContextKeeper.RemoveUserContext(long userID, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (Volatile.Read(ref isDisposed))
                return Task.CompletedTask;

            memoryCacheContextStore.Remove(userID);
            return Task.CompletedTask;
        }

        Task<int> IContextKeeper.GetUserContextsCount(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(memoryCacheContextStore.Count);
        }

        Task<IEnumerable<long>> IContextKeeper.GetUserIdsFromUserContexts(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<IEnumerable<long>>(memoryCacheContextStore.Keys.Cast<long>().ToList());
        }

        void IDisposable.Dispose()
        {
            if (Interlocked.Exchange(ref isDisposed, true))
                return;

            memoryCacheContextStore.Dispose();
        }
    }
}