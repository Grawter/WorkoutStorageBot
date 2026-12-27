using FluentAssertions;
using WorkoutStorageBot.Application.Configuration;

namespace WorkoutStorageBot.UnitTests.Application.Configuration
{
    public class ConnectionStringCensorTests
    {
        #region CensorDb

        [Fact]
        public void CensorDb_WithPostgreSql_ShouldCensorOnlySecrets()
        {
            // Arrange
            string connectionString = "Host=pg-prod-1;Port=5432;Database=workout;Username=botUser;Password=dbSecret";

            // Act
            string result = ConnectionStringCensor.CensorDb(connectionString);

            // Assert
            // Инфраструктурные параметры видны (ключи в нижнем регистре — так приводит DbConnectionStringBuilder)
            result.Should().Contain("host=pg-prod-1");
            result.Should().Contain("port=5432");
            result.Should().Contain("database=workout");

            // Секреты маскированы
            result.Should().NotContain("botUser");
            result.Should().NotContain("dbSecret");
            result.Should().Contain("username=******");
            result.Should().Contain("password=******");
        }

        [Fact]
        public void CensorDb_WithSqlite_ShouldReturnConnectionStringUnchanged()
        {
            // Arrange
            string connectionString = "data source=data/test.db";

            // Act
            string result = ConnectionStringCensor.CensorDb(connectionString);

            // Assert
            // SQLite-строка не содержит секретных ключей — проходит без изменений
            result.Should().Be(connectionString);
        }

        [Fact]
        public void CensorDb_WithCaseInsensitiveKeys_ShouldCensorAllVariants()
        {
            // Arrange
            // Проверяем все синонимы: password/pwd, username/user name/user id/uid/user
            string connectionString = "Server=localhost;PWD=secret1;user id=admin1;uid=admin2;user=admin3;Password=secret2";

            // Act
            string result = ConnectionStringCensor.CensorDb(connectionString);

            // Assert
            result.Should().Contain("******");
            result.Should().NotContain("secret123");
        }

        [Fact]
        public void CensorDb_WithBrokenConnectionString_ShouldFallbackToPartialCensor()
        {
            // Arrange
            // DbConnectionStringBuilder очень терпимый: почти любые строки он принимает без исключений.
            // Единственный надёжный способ вызвать падение — незакрытая кавычка в значении
            string brokenConnectionString = "Server=localhost;Password='unterminated";

            // Act
            string result = ConnectionStringCensor.CensorDb(brokenConnectionString);

            // Assert
            // Fallback на GetValueWithCensor(3): последние 3 символа видны, остальное замаскировано
            result.Should().EndWith("ted");
            result.Should().Contain("******");
            result.Should().NotContain("Server");
            result.Should().NotContain("localhost");
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void CensorDb_WithNullOrEmpty_ShouldReturnCensorValue(string? connectionString)
        {
            // Arrange & Act
            string result = ConnectionStringCensor.CensorDb(connectionString);

            // Assert
            result.Should().Be("******");
        }

        #endregion

        #region CensorRedis

        [Fact]
        public void CensorRedis_WithPasswordAndUser_ShouldCensorOnlySecrets()
        {
            // Arrange
            string connectionString = "redis-prod-1:6379,password=redisSecret,user=redisUser";

            // Act
            string result = ConnectionStringCensor.CensorRedis(connectionString);

            // Assert
            // Endpoints видны
            result.Should().Contain("redis-prod-1");
            result.Should().Contain("6379");

            // Секреты маскированы
            result.Should().NotContain("redisSecret");
            result.Should().NotContain("redisUser");
            result.Should().Contain("password=******");
            result.Should().Contain("user=******");
        }

        [Fact]
        public void CensorRedis_WithOnlyEndpoints_ShouldReturnConnectionStringUnchanged()
        {
            // Arrange
            string connectionString = "redis-prod-1:6379";

            // Act
            string result = ConnectionStringCensor.CensorRedis(connectionString);

            // Assert
            // Строка без секретов проходит без изменений
            result.Should().Be(connectionString);
        }

        [Fact]
        public void CensorRedis_WithBrokenConnectionString_ShouldFallbackToPartialCensor()
        {
            // Arrange
            // ConfigurationOptions.Parse пытается парсить опции строго: нечисловое значение для
            // числовой опции вызывает FormatException и уводит в catch
            string brokenConnectionString = "redis:6379,connectTimeout=abc,password=secret123";

            // Act
            string result = ConnectionStringCensor.CensorRedis(brokenConnectionString);

            // Assert
            // Fallback на GetValueWithCensor(3): последние 3 символа видны, остальное замаскировано
            result.Should().EndWith("123");
            result.Should().Contain("******");
            result.Should().NotContain("redis");
            result.Should().NotContain("secret");
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void CensorRedis_WithNullOrEmpty_ShouldReturnCensorValue(string? connectionString)
        {
            // Arrange & Act
            string result = ConnectionStringCensor.CensorRedis(connectionString);

            // Assert
            result.Should().Be("******");
        }

        #endregion
    }
}