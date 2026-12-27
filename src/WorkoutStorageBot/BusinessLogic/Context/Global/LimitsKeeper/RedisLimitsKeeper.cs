using StackExchange.Redis;
using System.Globalization;
using WorkoutStorageBot.Application.Configuration;

namespace WorkoutStorageBot.BusinessLogic.Context.Global.LimitsKeeper
{
    /// <summary>
    /// Лимиты в удалённом Redis (распределённый режим).
    /// На пользователя — один hash: поле = имя лимита, значение = момент окончания в UTC (формат "O").
    /// Hash выбран вместо ключа на каждый лимит, чтобы HasSomeTimeLimitsByUser читался одним HGETALL,
    /// а не перебором всего keyspace через SCAN.
    /// Маркер отключённых лимитов — отдельный ключ: имя лимита не может с ним столкнуться.
    /// TTL у отдельных полей hash нет, поэтому просроченные записи убираем лениво при чтении —
    /// ровно как в MemoryCacheLimitsKeeper.
    /// </summary>
    internal class RedisLimitsKeeper : ILimitsKeeper
    {
        private const string LimitsKeySegment = "limits";
        private const string DisabledKeySuffix = "disabled";

        // Страховка от мусора: ключ заброшенного пользователя должен когда-то исчезнуть.
        // Реальные лимиты — часы, поэтому TTL на их срок не влияет; если лимит длиннее — берём его срок.
        private static readonly TimeSpan LimitsKeyTtl = TimeSpan.FromDays(30);

        private readonly ConfigurationManager configurationManager;
        private readonly TimeProvider timeProvider;
        private readonly IDatabase database;
        private readonly string keyPrefix;

        public RedisLimitsKeeper(ConfigurationManager configurationManager,
                                 TimeProvider timeProvider,
                                 IConnectionMultiplexer connectionMultiplexer,
                                 string keyPrefix)
        {
            ArgumentNullException.ThrowIfNull(configurationManager);
            ArgumentNullException.ThrowIfNull(timeProvider);
            ArgumentNullException.ThrowIfNull(connectionMultiplexer);
            ArgumentException.ThrowIfNullOrWhiteSpace(keyPrefix);

            this.configurationManager = configurationManager;
            this.timeProvider = timeProvider;
            this.database = connectionMultiplexer.GetDatabase();
            this.keyPrefix = keyPrefix;
        }

        Task<bool> ILimitsKeeper.GetIsNeedLimits(CancellationToken cancellationToken)
            => configurationManager.GetIsNeedLimits(cancellationToken);

        Task ILimitsKeeper.SetIsNeedLimits(bool value, CancellationToken cancellationToken)
            => configurationManager.SetIsNeedLimits(value, cancellationToken);

        async Task<bool> ILimitsKeeper.IsUserTimeLimitsDisabled(long userId, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return await database.KeyExistsAsync(GetDisabledKey(userId));
        }

        async Task ILimitsKeeper.SetUserTimeLimitsDisabled(long userId, bool isDisabled, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Маркер живёт до RemoveAllUserLimits (удаление аккаунта) — TTL не ставим,
            // иначе лимиты молча включатся обратно
            RedisKey key = GetDisabledKey(userId);
            if (isDisabled)
                await database.StringSetAsync(key, "1");
            else
                await database.KeyDeleteAsync(key);
        }

        async Task<bool> ILimitsKeeper.HasSomeTimeLimitsByUser(long userId, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!await IsTimeLimitsEnabledForUser(userId, cancellationToken))
                return false;

            RedisKey key = GetLimitsKey(userId);
            HashEntry[] entries = await database.HashGetAllAsync(key);
            DateTime currentDateTime = this.timeProvider.GetUtcNow().UtcDateTime;

            bool hasActiveLimit = false;
            List<RedisValue> expiredFields = new List<RedisValue>();
            foreach (HashEntry entry in entries)
            {
                if (TryParseEndUtc(entry.Value, out DateTime endUtc) && endUtc > currentDateTime)
                    hasActiveLimit = true;
                else
                    expiredFields.Add(entry.Name);
            }

            if (expiredFields.Count > 0)
                await database.HashDeleteAsync(key, expiredFields.ToArray());

            return hasActiveLimit;
        }

        async Task<bool> ILimitsKeeper.HasBlockByTimeLimit(long userId, string limitName, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ArgumentException.ThrowIfNullOrWhiteSpace(limitName);

            if (!await IsTimeLimitsEnabledForUser(userId, cancellationToken))
                return false;

            return await GetActiveLimitEndUtc(userId, limitName, cancellationToken) != null;
        }

        async Task<DateTime?> ILimitsKeeper.GetUserTimeLimit(long userId, string limitName, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ArgumentException.ThrowIfNullOrWhiteSpace(limitName);

            if (!await IsTimeLimitsEnabledForUser(userId, cancellationToken))
                return null;

            return await GetActiveLimitEndUtc(userId, limitName, cancellationToken);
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
            RedisKey key = GetLimitsKey(userId);
            await database.HashSetAsync(key, limitName, endUtc.ToString("O", CultureInfo.InvariantCulture));

            TimeSpan ttl = duration > LimitsKeyTtl ? duration : LimitsKeyTtl;
            await database.KeyExpireAsync(key, ttl);
        }

        async Task ILimitsKeeper.RemoveAllUserLimits(long userId, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Снимаем и лимиты, и маркер — независимо от глобального флага, как в MemoryCacheLimitsKeeper
            await database.KeyDeleteAsync(new RedisKey[] { GetLimitsKey(userId), GetDisabledKey(userId) });
        }

        private async Task<DateTime?> GetActiveLimitEndUtc(long userId, string limitName, CancellationToken cancellationToken)
        {
            RedisKey key = GetLimitsKey(userId);
            RedisValue value = await database.HashGetAsync(key, limitName);
            if (value.IsNullOrEmpty)
                return null;

            if (!TryParseEndUtc(value, out DateTime endUtc) || endUtc <= this.timeProvider.GetUtcNow().UtcDateTime)
            {
                // Просроченную (или битую) запись убираем так же, как в MemoryCacheLimitsKeeper
                await database.HashDeleteAsync(key, limitName);
                return null;
            }

            return endUtc;
        }

        private async Task<bool> IsTimeLimitsEnabledForUser(long userId, CancellationToken cancellationToken)
            => await configurationManager.GetIsNeedLimits(cancellationToken) && !await database.KeyExistsAsync(GetDisabledKey(userId));

        private static bool TryParseEndUtc(RedisValue value, out DateTime endUtc)
        {
            endUtc = default;
            if (value.IsNullOrEmpty)
                return false;

            if (!DateTime.TryParseExact(value.ToString(), "O", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime parsed))
                return false;

            // Контракт хранения времени: только UTC, молчаливых дефолтов нет
            if (parsed.Kind != DateTimeKind.Utc)
                return false;

            endUtc = parsed;
            return true;
        }

        private string GetLimitsKey(long userId) => $"{keyPrefix}:{LimitsKeySegment}:{userId}";

        private string GetDisabledKey(long userId) => $"{keyPrefix}:{LimitsKeySegment}:{userId}:{DisabledKeySuffix}";
    }
}