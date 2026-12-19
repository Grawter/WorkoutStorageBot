using System.Collections.Concurrent;
using WorkoutStorageBot.Application.Configuration;

namespace WorkoutStorageBot.BusinessLogic.Context.Global.LimitsKeeper
{
    internal sealed class DictionaryLimitsKeeper : ILimitsKeeper
    {
        private readonly ConfigurationManager configurationManager;
        private readonly TimeProvider timeProvider;

        internal bool IsNeedLimits
        {
            get => configurationManager.IsNeedLimits;
            set => configurationManager.IsNeedLimits = value;
        }
        bool ILimitsKeeper.IsNeedLimits { get => IsNeedLimits; set => IsNeedLimits = value; }

        public DictionaryLimitsKeeper(ConfigurationManager configurationManager, TimeProvider timeProvider)
        {
            this.configurationManager = configurationManager;
            this.timeProvider = timeProvider;
        }

        private readonly ConcurrentDictionary<(long UserId, string LimitName), DateTime> limits = new();

        private readonly ConcurrentDictionary<long, byte> usersWithDisabledTimeLimits = new();

        private bool IsTimeLimitsEnabledForUser(long userId)
            => configurationManager.IsNeedLimits && !usersWithDisabledTimeLimits.ContainsKey(userId);

        Task<bool> ILimitsKeeper.IsUserTimeLimitsDisabled(long userId, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(usersWithDisabledTimeLimits.ContainsKey(userId));
        }

        Task ILimitsKeeper.SetUserTimeLimitsDisabled(long userId, bool isDisabled, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (isDisabled)
                usersWithDisabledTimeLimits.TryAdd(userId, 0);
            else
                usersWithDisabledTimeLimits.TryRemove(userId, out _);

            return Task.CompletedTask;
        }

        Task<bool> ILimitsKeeper.HasSomeTimeLimitsByUser(long userId, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!IsTimeLimitsEnabledForUser(userId))
                return Task.FromResult(false);

            DateTime currentDateTime = this.timeProvider.GetUtcNow().UtcDateTime;

            foreach (KeyValuePair<(long UserId, string LimitName), DateTime> limit in limits)
            {
                if (limit.Key.UserId != userId)
                    continue;

                if (limit.Value > currentDateTime)
                    return Task.FromResult(true);

                // Просроченную запись убираем так же, как в GetUserTimeLimit
                ((ICollection<KeyValuePair<(long UserId, string LimitName), DateTime>>)limits)
                    .Remove(new KeyValuePair<(long UserId, string LimitName), DateTime>(limit.Key, limit.Value));
            }

            return Task.FromResult(false);
        }

        async Task<bool> ILimitsKeeper.HasBlockByTimeLimit(long userId, string limitName, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ArgumentException.ThrowIfNullOrWhiteSpace(limitName);

            return IsTimeLimitsEnabledForUser(userId)
                ? await GetUserTimeLimit(userId, limitName, cancellationToken) != null
                : false;
        }

        internal Task<DateTime?> GetUserTimeLimit(long userId, string limitName, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ArgumentException.ThrowIfNullOrWhiteSpace(limitName);

            if (!IsTimeLimitsEnabledForUser(userId))
                return Task.FromResult<DateTime?>(null);

            (long, string) key = (userId, limitName);

            if (!limits.TryGetValue(key, out DateTime endLimitDateTime))
                return Task.FromResult<DateTime?>(null);

            if (endLimitDateTime <= this.timeProvider.GetUtcNow().UtcDateTime)
            {
                ((ICollection<KeyValuePair<(long UserId, string LimitName), DateTime>>)limits)
                    .Remove(new KeyValuePair<(long UserId, string LimitName), DateTime>(key, endLimitDateTime));

                return Task.FromResult<DateTime?>(null);
            }

            return Task.FromResult<DateTime?>(endLimitDateTime);
        }

        Task ILimitsKeeper.SetUserTimeLimit(long userId, string limitName, TimeSpan duration, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ArgumentException.ThrowIfNullOrWhiteSpace(limitName);

            if (duration <= TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(duration));

            if (!IsTimeLimitsEnabledForUser(userId))
                return Task.CompletedTask;

            limits[(userId, limitName)] = this.timeProvider.GetUtcNow().UtcDateTime.Add(duration);

            return Task.CompletedTask;
        }

        Task ILimitsKeeper.RemoveAllUserLimits(long userId, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            foreach ((long UserId, string LimitName) key in limits.Keys)
            {
                if (key.UserId == userId)
                    limits.TryRemove(key, out _);
            }

            usersWithDisabledTimeLimits.TryRemove(userId, out _);

            return Task.CompletedTask;
        }

        Task<DateTime?> ILimitsKeeper.GetUserTimeLimit(long userId, string limitName, CancellationToken cancellationToken)
            => GetUserTimeLimit(userId, limitName, cancellationToken);
    }
}