using StackExchange.Redis;
using System.Data.Common;
using WorkoutStorageBot.BusinessLogic.Extensions;

namespace WorkoutStorageBot.Application.Configuration
{
    internal static class ConnectionStringCensor
    {
        private const string CensorValue = "******";

        // Синонимы ключей у разных ADO.NET-провайдеров
        private static readonly string[] secretDbKeys =
        [
            "password", "pwd",
            "username", "user name", "user id", "uid", "user",
        ];

        internal static string CensorDb(string? connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                return CensorValue;

            try
            {
                DbConnectionStringBuilder builder = new DbConnectionStringBuilder
                {
                    ConnectionString = connectionString
                };

                foreach (string key in builder.Keys.Cast<string>().ToArray())
                {
                    if (secretDbKeys.Contains(key, StringComparer.OrdinalIgnoreCase))
                        builder[key] = CensorValue;
                }

                return builder.ToString();
            }
            catch
            {
                return connectionString.GetValueWithCensor(3);
            }
        }

        internal static string CensorRedis(string? connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                return CensorValue;

            try
            {
                ConfigurationOptions options = ConfigurationOptions.Parse(connectionString);

                if (!string.IsNullOrEmpty(options.Password))
                    options.Password = CensorValue;

                if (!string.IsNullOrEmpty(options.User))
                    options.User = CensorValue;

                return options.ToString(true);
            }
            catch
            {
                return connectionString.GetValueWithCensor(3);
            }
        }
    }
}