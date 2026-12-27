using StackExchange.Redis;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using WorkoutStorageBot.BusinessLogic.Context.Session;
using WorkoutStorageBot.Model.DTO.Context;

namespace WorkoutStorageBot.BusinessLogic.Context.Global.ContextKeeper
{
    /// <summary>
    /// Кэш контекстов на удалённом Redis (распределённый режим).
    /// Контекст хранится как снимок (UserContextSnapshot) в JSON с ReferenceHandler.Preserve.
    /// TTL sliding: продлевается и на запись, и на чтение — как у MemoryCacheContextKeeper.
    /// </summary>
    internal class RedisContextKeeper : IContextKeeper
    {
        private const string ContextKeySegment = "ctx";

        private static readonly JsonSerializerOptions jsonSerializerOptions = new JsonSerializerOptions
        {
            // Preserve сохраняет ссылочную идентичность графа DTO и корректно обрабатывает обратные ссылки (Cycle.UserInformation и т.д.)
            ReferenceHandler = ReferenceHandler.Preserve,
        };

        private readonly IConnectionMultiplexer connectionMultiplexer;
        private readonly IDatabase database;
        private readonly string keyPrefix;
        private readonly TimeSpan? slidingExpiration;

        public RedisContextKeeper(IConnectionMultiplexer connectionMultiplexer, string keyPrefix, int? slidingExpirationHours)
        {
            ArgumentNullException.ThrowIfNull(connectionMultiplexer);
            ArgumentException.ThrowIfNullOrWhiteSpace(keyPrefix);

            this.connectionMultiplexer = connectionMultiplexer;
            this.database = connectionMultiplexer.GetDatabase();
            this.keyPrefix = keyPrefix;
            this.slidingExpiration = slidingExpirationHours.HasValue && slidingExpirationHours.Value > 0
                ? TimeSpan.FromHours(slidingExpirationHours.Value)
                : null;
        }

        async Task<bool> IContextKeeper.HasUserContext(long userID, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return await database.KeyExistsAsync(GetContextKey(userID));
        }

        async Task<UserContext?> IContextKeeper.GetUserContext(long userID, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            RedisKey key = GetContextKey(userID);
            RedisValue value = slidingExpiration.HasValue
                ? await database.StringGetSetExpiryAsync(key, slidingExpiration)
                : await database.StringGetAsync(key);

            if (value.IsNullOrEmpty)
                return null;

            UserContextSnapshot? snapshot = JsonSerializer.Deserialize<UserContextSnapshot>(value.ToString(), jsonSerializerOptions);
            if (snapshot == null)
                return null;

            return UserContext.FromSnapshot(snapshot);
        }

        async Task IContextKeeper.SetUserContext(long userID, UserContext userContext, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (userID < 1 || userContext == null)
                throw new InvalidOperationException($"Аномалия: Попытка добавления некорректных данных в глобальный контекст!");

            string json = JsonSerializer.Serialize(userContext.ToSnapshot(), jsonSerializerOptions);
            RedisKey key = GetContextKey(userID);
            Expiration expiration = slidingExpiration.HasValue
                ? (Expiration)slidingExpiration.Value
                : default;

            await database.StringSetAsync(key, json, expiration);
        }

        async Task IContextKeeper.RemoveUserContext(long userID, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await database.KeyDeleteAsync(GetContextKey(userID));
        }

        async Task<int> IContextKeeper.GetUserContextsCount(CancellationToken cancellationToken)
            => (await ((IContextKeeper)this).GetUserIdsFromUserContexts(cancellationToken)).Count();

        async Task<IEnumerable<long>> IContextKeeper.GetUserIdsFromUserContexts(CancellationToken cancellationToken)
        {
            // SCAN вместо KEYS: не блокирует Redis. Операция админская (счётчик сессий/рассылка), не горячий путь.
            HashSet<long> userIds = new HashSet<long>();
            string keyPattern = GetContextKeyPattern();
            int userIdStartIndex = keyPattern.Length - 1; // длина префикса без замыкающей '*'

            foreach (EndPoint endPoint in connectionMultiplexer.GetEndPoints())
            {
                cancellationToken.ThrowIfCancellationRequested();

                IServer server = connectionMultiplexer.GetServer(endPoint);
                if (!server.IsConnected)
                    continue;

                await foreach (RedisKey key in server.KeysAsync(database: database.Database, pattern: keyPattern).WithCancellation(cancellationToken))
                {
                    string keyStr = key.ToString();
                    if (keyStr.Length <= userIdStartIndex)
                        continue;

                    if (long.TryParse(keyStr.Substring(userIdStartIndex), out long userId))
                        userIds.Add(userId);
                }
            }

            return userIds;
        }

        private string GetContextKey(long userID) => $"{keyPrefix}:{ContextKeySegment}:{userID}";

        private string GetContextKeyPattern() => $"{keyPrefix}:{ContextKeySegment}:*";
    }
}