using Moq;
using StackExchange.Redis;
using System.Net;

namespace WorkoutStorageBot.TestCommon.Fakes
{
    /// <summary>
    /// In-memory фейк Redis на Moq: строки, hash'и, TTL и SCAN поверх обычных словарей.
    /// Реальный Redis не поднимаем — проверяем логику киперов (ключи, TTL, ленивую очистку), а не сам Redis.
    /// Сетапы должны совпадать с перегрузками, которые выбирает компилятор в киперах:
    /// StringSetAsync(RedisKey, RedisValue, Expiration, ValueCondition, CommandFlags),
    /// KeyExpireAsync(RedisKey, TimeSpan?, CommandFlags),
    /// HashSetAsync(RedisKey, RedisValue, RedisValue, When, CommandFlags).
    /// Иначе Moq молча не сматчится (неявные конверсии TimeSpan?→Expiration и When→ValueCondition
    /// превращают It.IsAny в константный матчер) и вернётся default.
    /// </summary>
    public class FakeRedis
    {
        private readonly Dictionary<string, string> strings = new();
        private readonly Dictionary<string, Dictionary<string, string>> hashes = new();

        // StringSetAsync отдаёт Expiration (TimeSpan из него не прочитать) — храним как есть
        private readonly Dictionary<string, object?> expirations = new();

        // KeyExpireAsync отдаёт TimeSpan? — храним отдельно, чтобы не смешивать с TTL от записи
        private readonly Dictionary<string, TimeSpan?> keyExpirations = new();
        private readonly List<string> expireCalls = new();

        private readonly Mock<IDatabase> databaseMock = new();
        private readonly Mock<IServer> serverMock = new();
        private readonly Mock<IConnectionMultiplexer> multiplexerMock = new();

        public FakeRedis(int endpointCount = 1)
        {
            SetupDatabase();
            SetupServer(endpointCount);
        }

        public IDatabase Db => databaseMock.Object;
        public IConnectionMultiplexer Multiplexer => multiplexerMock.Object;
        public Mock<IDatabase> DbMock => databaseMock;

        public IReadOnlyDictionary<string, object?> Expirations => expirations;
        public IReadOnlyDictionary<string, TimeSpan?> KeyExpirations => keyExpirations;
        public IReadOnlyList<string> ExpireCalls => expireCalls;
        public IReadOnlyDictionary<string, string> Strings => strings;
        public IReadOnlyDictionary<string, Dictionary<string, string>> Hashes => hashes;

        public void SeedString(string key, string value)
            => strings[key] = value;

        public void SeedHashField(string key, string field, string value)
        {
            if (!hashes.TryGetValue(key, out Dictionary<string, string>? hash))
            {
                hash = new Dictionary<string, string>();
                hashes[key] = hash;
            }

            hash[field] = value;
        }

        private void SetupDatabase()
        {
            databaseMock.SetupGet(x => x.Database).Returns(0);

            databaseMock.Setup(x => x.KeyExistsAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()))
                .Returns((RedisKey key, CommandFlags flags) => Task.FromResult(ContainsKey(key.ToString())));

            databaseMock.Setup(x => x.StringGetAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()))
                .Returns((RedisKey key, CommandFlags flags) => Task.FromResult(
                    strings.TryGetValue(key.ToString(), out string? value) ? (RedisValue)value : RedisValue.Null));

            databaseMock.Setup(x => x.StringGetSetExpiryAsync(It.IsAny<RedisKey>(), It.IsAny<TimeSpan?>(), It.IsAny<CommandFlags>()))
                .Returns((RedisKey key, TimeSpan? expiry, CommandFlags flags) =>
                {
                    if (strings.TryGetValue(key.ToString(), out string? value))
                    {
                        keyExpirations[key.ToString()] = expiry;
                        expireCalls.Add(key.ToString());
                        return Task.FromResult((RedisValue)value);
                    }
                    return Task.FromResult(RedisValue.Null);
                });

            databaseMock.Setup(x => x.StringSetAsync(It.IsAny<RedisKey>(), It.IsAny<RedisValue>(), It.IsAny<Expiration>(), It.IsAny<ValueCondition>(), It.IsAny<CommandFlags>()))
                .Returns((RedisKey key, RedisValue value, Expiration expiry, ValueCondition condition, CommandFlags flags) =>
                {
                    strings[key.ToString()] = value.ToString();
                    expirations[key.ToString()] = expiry;
                    return Task.FromResult(true);
                });

            databaseMock.Setup(x => x.KeyDeleteAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()))
                .Returns((RedisKey key, CommandFlags flags) => Task.FromResult(RemoveKey(key.ToString())));

            databaseMock.Setup(x => x.KeyDeleteAsync(It.IsAny<RedisKey[]>(), It.IsAny<CommandFlags>()))
                .Returns((RedisKey[] keys, CommandFlags flags) => Task.FromResult(keys.LongCount(key => RemoveKey(key.ToString()))));

            databaseMock.Setup(x => x.KeyExpireAsync(It.IsAny<RedisKey>(), It.IsAny<TimeSpan?>(), It.IsAny<CommandFlags>()))
                .Returns((RedisKey key, TimeSpan? expiry, CommandFlags flags) =>
                {
                    keyExpirations[key.ToString()] = expiry;
                    expireCalls.Add(key.ToString());
                    return Task.FromResult(true);
                });

            databaseMock.Setup(x => x.KeyExpireAsync(It.IsAny<RedisKey>(), It.IsAny<TimeSpan?>(), It.IsAny<ExpireWhen>(), It.IsAny<CommandFlags>()))
                .Returns((RedisKey key, TimeSpan? expiry, ExpireWhen when, CommandFlags flags) =>
                {
                    keyExpirations[key.ToString()] = expiry;
                    expireCalls.Add(key.ToString());
                    return Task.FromResult(true);
                });

            databaseMock.Setup(x => x.HashGetAllAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()))
                .Returns((RedisKey key, CommandFlags flags) => Task.FromResult(
                    hashes.TryGetValue(key.ToString(), out Dictionary<string, string>? hash)
                        ? hash.Select(pair => new HashEntry(pair.Key, pair.Value)).ToArray()
                        : Array.Empty<HashEntry>()));

            databaseMock.Setup(x => x.HashGetAsync(It.IsAny<RedisKey>(), It.IsAny<RedisValue>(), It.IsAny<CommandFlags>()))
                .Returns((RedisKey key, RedisValue field, CommandFlags flags) => Task.FromResult(
                    hashes.TryGetValue(key.ToString(), out Dictionary<string, string>? hash)
                    && hash.TryGetValue(field.ToString(), out string? value)
                        ? (RedisValue)value
                        : RedisValue.Null));

            databaseMock.Setup(x => x.HashSetAsync(It.IsAny<RedisKey>(), It.IsAny<RedisValue>(), It.IsAny<RedisValue>(), It.IsAny<When>(), It.IsAny<CommandFlags>()))
                .Returns((RedisKey key, RedisValue field, RedisValue value, When when, CommandFlags flags) =>
                {
                    SeedHashField(key.ToString(), field.ToString(), value.ToString());
                    return Task.FromResult(true);
                });

            databaseMock.Setup(x => x.HashDeleteAsync(It.IsAny<RedisKey>(), It.IsAny<RedisValue>(), It.IsAny<CommandFlags>()))
                .Returns((RedisKey key, RedisValue field, CommandFlags flags) => Task.FromResult(
                    hashes.TryGetValue(key.ToString(), out Dictionary<string, string>? hash) && hash.Remove(field.ToString())));

            databaseMock.Setup(x => x.HashDeleteAsync(It.IsAny<RedisKey>(), It.IsAny<RedisValue[]>(), It.IsAny<CommandFlags>()))
                .Returns((RedisKey key, RedisValue[] fields, CommandFlags flags) => Task.FromResult(
                    hashes.TryGetValue(key.ToString(), out Dictionary<string, string>? hash)
                        ? fields.LongCount(field => hash.Remove(field.ToString()))
                        : 0L));

            multiplexerMock.Setup(x => x.GetDatabase(It.IsAny<int>(), It.IsAny<object>()))
                .Returns(databaseMock.Object);
        }

        private void SetupServer(int endpointCount)
        {
            EndPoint[] endPoints = Enumerable.Range(0, endpointCount)
                .Select(i => (EndPoint)new DnsEndPoint($"redis-{i}", 6379))
                .ToArray();

            serverMock.SetupGet(x => x.IsConnected).Returns(true);

            serverMock.Setup(x => x.KeysAsync(It.IsAny<int>(), It.IsAny<RedisValue>(), It.IsAny<int>(), It.IsAny<long>(), It.IsAny<int>(), It.IsAny<CommandFlags>()))
                .Returns((int database, RedisValue pattern, int pageSize, long cursor, int pageOffset, CommandFlags flags) =>
                    ScanKeysAsync(pattern.ToString()));

            multiplexerMock.Setup(x => x.GetEndPoints(It.IsAny<bool>())).Returns(endPoints);
            multiplexerMock.Setup(x => x.GetServer(It.IsAny<EndPoint>(), It.IsAny<object>())).Returns(serverMock.Object);
        }

        private bool ContainsKey(string key)
            => strings.ContainsKey(key) || hashes.ContainsKey(key);

        private bool RemoveKey(string key)
        {
            bool removed = strings.Remove(key);
            removed |= hashes.Remove(key);
            expirations.Remove(key);
            keyExpirations.Remove(key);
            return removed;
        }

        // Упрощённый MATCH: поддерживаем только маску с замыкающей '*' — ровно то, что используют киперы
        private async IAsyncEnumerable<RedisKey> ScanKeysAsync(string pattern)
        {
            string prefix = pattern.TrimEnd('*');
            List<string> allKeys = strings.Keys.Concat(hashes.Keys).ToList();

            foreach (string key in allKeys)
            {
                if (!key.StartsWith(prefix, StringComparison.Ordinal))
                    continue;

                await Task.Yield();
                yield return key;
            }
        }
    }
}