using Microsoft.Extensions.Caching.Memory;
using WorkoutStorageBot.Application.Configuration;

namespace WorkoutStorageBot.BusinessLogic.Context.Global.LimitsKeeper
{
    internal class MemoryCacheLimitsKeeper : ILimitsKeeper, IDisposable
    {
        private readonly ConfigurationManager configurationManager;
        private readonly TimeProvider timeProvider;
        private readonly MemoryCache limitsStore;

        public MemoryCacheLimitsKeeper(ConfigurationManager configurationManager, TimeProvider timeProvider)
        {
            this.configurationManager = configurationManager;
            this.timeProvider = timeProvider;

            this.limitsStore = new MemoryCache(new MemoryCacheOptions());
        }

        Task<bool> ILimitsKeeper.GetIsNeedLimits(CancellationToken cancellationToken)
            => configurationManager.GetIsNeedLimits(cancellationToken);

        Task ILimitsKeeper.SetIsNeedLimits(bool value, CancellationToken cancellationToken)
            => configurationManager.SetIsNeedLimits(value, cancellationToken);

        private async Task<bool> IsTimeLimitsEnabledForUser(long userId, CancellationToken cancellationToken)
            => await configurationManager.GetIsNeedLimits(cancellationToken) && !limitsStore.TryGetValue(userId, out _);

        Task<bool> ILimitsKeeper.IsUserTimeLimitsDisabled(long userId, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(limitsStore.TryGetValue(userId, out _));
        }

        Task ILimitsKeeper.SetUserTimeLimitsDisabled(long userId, bool isDisabled, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (isDisabled)
                limitsStore.Set(userId, byte.MinValue);
            else
                limitsStore.Remove(userId);

            return Task.CompletedTask;
        }

        async Task<bool> ILimitsKeeper.HasSomeTimeLimitsByUser(long userId, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!await IsTimeLimitsEnabledForUser(userId, cancellationToken))
                return false;

            DateTime currentDateTime = this.timeProvider.GetUtcNow().UtcDateTime;
            foreach ((long UserId, string LimitName) key in GetUserLimitKeys(userId))
            {
                if (!limitsStore.TryGetValue(key, out DateTime endLimitDateTime))
                    continue;

                if (endLimitDateTime > currentDateTime)
                    return true;
            }

            return false;
        }

        async Task<bool> ILimitsKeeper.HasBlockByTimeLimit(long userId, string limitName, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ArgumentException.ThrowIfNullOrWhiteSpace(limitName);

            return await IsTimeLimitsEnabledForUser(userId, cancellationToken)
                ? await GetUserTimeLimit(userId, limitName, cancellationToken) != null
                : false;
        }

        internal async Task<DateTime?> GetUserTimeLimit(long userId, string limitName, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ArgumentException.ThrowIfNullOrWhiteSpace(limitName);

            if (!await IsTimeLimitsEnabledForUser(userId, cancellationToken))
                return null;

            (long, string) key = (userId, limitName);
            if (!limitsStore.TryGetValue(key, out DateTime endLimitDateTime))
                return null;

            if (endLimitDateTime <= this.timeProvider.GetUtcNow().UtcDateTime)
                return null;

            return endLimitDateTime;
        }

        async Task ILimitsKeeper.SetUserTimeLimit(long userId, string limitName, TimeSpan duration, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ArgumentException.ThrowIfNullOrWhiteSpace(limitName);
            if (duration <= TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(duration));

            if (!await IsTimeLimitsEnabledForUser(userId, cancellationToken))
                return;

            DateTime endUtc = this.timeProvider.GetUtcNow().UtcDateTime.Add(duration);

            limitsStore.Set((userId, limitName), endUtc, new MemoryCacheEntryOptions()
            {
                AbsoluteExpirationRelativeToNow = duration
            });
        }

        Task ILimitsKeeper.RemoveAllUserLimits(long userId, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            foreach ((long UserId, string LimitName) key in GetUserLimitKeys(userId))
                limitsStore.Remove(key);

            limitsStore.Remove(userId);

            return Task.CompletedTask;
        }

        Task<DateTime?> ILimitsKeeper.GetUserTimeLimit(long userId, string limitName, CancellationToken cancellationToken)
            => GetUserTimeLimit(userId, limitName, cancellationToken);

        private List<(long UserId, string LimitName)> GetUserLimitKeys(long userId)
            => limitsStore.Keys.OfType<(long UserId, string LimitName)>()
                               .Where(key => key.UserId == userId)
                               .ToList();

        void IDisposable.Dispose()
        {
            limitsStore.Dispose();
        }
    }
}