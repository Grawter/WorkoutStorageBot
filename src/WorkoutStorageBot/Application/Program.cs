using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NLog;
using NLog.Config;
using NLog.Extensions.Hosting;
using StackExchange.Redis;
using Telegram.Bot;
using WorkoutStorageBot.Application.Configuration;
using WorkoutStorageBot.BusinessLogic.Context.Global.ContextKeeper;
using WorkoutStorageBot.BusinessLogic.Context.Global.LimitsKeeper;
using WorkoutStorageBot.BusinessLogic.Handlers.CommandHandlers.CallBackCommandHandler.Context;
using WorkoutStorageBot.BusinessLogic.Handlers.CommandHandlers.MessageCommandHandler.Context;
using WorkoutStorageBot.BusinessLogic.Handlers.MainHandlers;
using WorkoutStorageBot.BusinessLogic.Helpers.Access;
using WorkoutStorageBot.BusinessLogic.Repositories;
using WorkoutStorageBot.Core.BotTools.Listener;
using WorkoutStorageBot.Core.Manager;
using WorkoutStorageBot.Core.Managers;
using WorkoutStorageBot.Core.Sender;
using WorkoutStorageModels.AppContext;

namespace WorkoutStorageBot.Application
{
    internal class Program
    {
        private static async Task Main(string[] args)
        {
            try
            {
                using IHost host = CreateHostAndSetDI();

                IHostApplicationLifetime hostApplicationLifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();
                CancellationManager cancellationManager = host.Services.GetRequiredService<CancellationManager>();
                BotRequestRecipient botRequestRecipient = host.Services.GetRequiredService<BotRequestRecipient>();

                hostApplicationLifetime.ApplicationStopping.Register(() =>
                {
                    cancellationManager.Cancel();
                });

                cancellationManager.CancellationToken.Register(() =>
                {
                    hostApplicationLifetime.StopApplication();
                });

                await botRequestRecipient.StartReceiving();

                await host.RunAsync();
            }
            catch (Exception ex)
            {
                LogManager.GetLogger("Startup").Fatal(ex, "Критическая ошибка при запуске бота");
                throw;
            }
            finally
            {
                LogManager.Flush();
                LogManager.Shutdown();
            }
        }

        private static IHost CreateHostAndSetDI()
        {
            string baseConfigPath = Path.Combine(AppContext.BaseDirectory, "Application", "Settings");
            string appConfigPath = Path.Combine(baseConfigPath, "appsettings.json");
            string nlogConfigPath = Path.Combine(baseConfigPath, "nlog.config");

            ConfigurationData configurationData = ConfigurationReader.GetConfiguration(appConfigPath);

            LogConfiguration(nlogConfigPath, configurationData.DB);
            
            DbSettings dbSettings = GetDbSettingsCopy(configurationData.DB);
            RedisSettings? redisSettings = TryGetRedisSettingsCopy(configurationData.Redis);

            return Host.CreateDefaultBuilder()
                       .ConfigureLogging(logging =>
                       {
                           logging.ClearProviders();
                       })
                       .UseNLog()
                       .ConfigureServices((context, serviceCollection) =>
                       {
                           if (configurationData.App.Mode == AppMode.Distributed && !string.IsNullOrWhiteSpace(redisSettings?.ConnectionString))
                               serviceCollection.AddSingleton<IConnectionMultiplexer>(sp => ConnectionMultiplexer.Connect(redisSettings.ConnectionString));

                           AddStorageAndConfigurationDataToolsToDI(serviceCollection, configurationData, dbSettings, redisSettings);

                           AddCoreLogicToolsToDI(serviceCollection);

                           AddTelegramToolsToDI(serviceCollection, configurationData.Bot.Token);

                           AddRepositoriesToDI(serviceCollection);

                           AddMainHandlersToDI(serviceCollection);

                           AddCommandHandlersToDI(serviceCollection);
                       })
                       .Build();
        }

        private static void AddStorageAndConfigurationDataToolsToDI(IServiceCollection serviceCollection,
                                                                    ConfigurationData configurationData,
                                                                    DbSettings dbSettings,
                                                                    RedisSettings? redisSettings)
        {
            serviceCollection.AddDbContext<EntityContext>(options => ConfigureDbProvider(options, dbSettings.Provider, dbSettings.ConnectionString)
                             .EnableSensitiveDataLogging(false));

            if (configurationData.App.Mode == AppMode.Distributed)
            {
                ArgumentNullException.ThrowIfNull(redisSettings);

                string redisPrefix = redisSettings.Prefix;
                int redisContextTtlHours = redisSettings.ContextTtlHours;

                serviceCollection.AddSingleton<ConfigurationManager>(sp => new ConfigurationManager(sp.GetRequiredService<ILogger<ConfigurationManager>>(),
                                                                                                    configurationData,
                                                                                                    sp.GetRequiredService<IConnectionMultiplexer>(),
                                                                                                    redisSettings.Prefix));

                serviceCollection.AddSingleton<IContextKeeper>(sp => new RedisContextKeeper(sp.GetRequiredService<IConnectionMultiplexer>(),
                                                                                            redisPrefix,
                                                                                            redisContextTtlHours));

                serviceCollection.AddSingleton<ILimitsKeeper>(sp => new RedisLimitsKeeper(sp.GetRequiredService<ConfigurationManager>(),
                                                                                          sp.GetRequiredService<TimeProvider>(),
                                                                                          sp.GetRequiredService<IConnectionMultiplexer>(),
                                                                                          redisPrefix));
            }
            else
            {
                serviceCollection.AddSingleton<ConfigurationManager>(sp => new ConfigurationManager(sp.GetRequiredService<ILogger<ConfigurationManager>>(),
                                                                                                    configurationData));

                serviceCollection.AddSingleton<IContextKeeper>(sp => new MemoryCacheContextKeeper(configurationData.Bot.SlidingExpirationLocalCache));

                serviceCollection.AddSingleton<ILimitsKeeper, MemoryCacheLimitsKeeper>();
            }

            serviceCollection.AddSingleton<AccessChecker>();
        }

        private static void AddCoreLogicToolsToDI(IServiceCollection serviceCollection)
        {
            serviceCollection.AddSingleton<CancellationManager>();

            serviceCollection.AddScoped<UpdateManager>();

            serviceCollection.AddSingleton(TimeProvider.System);
        }

        private static void AddTelegramToolsToDI(IServiceCollection serviceCollection, string telegramBotToken)
        {
            serviceCollection.AddHttpClient("TelegramBotClient")
                                            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
                                            {
                                                PooledConnectionLifetime = TimeSpan.FromMinutes(5)
                                            });

            serviceCollection.AddSingleton<ITelegramBotClient>(sp =>
            {
                IHttpClientFactory httpClientFactory = sp.GetRequiredService<IHttpClientFactory>();
                HttpClient httpClient = httpClientFactory.CreateClient("TelegramBotClient");
                CancellationManager cancellationManager = sp.GetRequiredService<CancellationManager>();

                return new TelegramBotClient(telegramBotToken, httpClient, cancellationManager.CancellationToken);
            });

            serviceCollection.AddSingleton<IBotResponseSender, BotResponseSender>();
            serviceCollection.AddSingleton<BotRequestRecipient>();
        }

        private static void AddRepositoriesToDI(IServiceCollection serviceCollection)
        {
            serviceCollection.AddScoped<UserInformationRepository>();
            serviceCollection.AddScoped<LogsRepository>();
        }

        private static void AddMainHandlersToDI(IServiceCollection serviceCollection)
        {
            serviceCollection.AddScoped<AuthHandler>();
            serviceCollection.AddScoped<MainRouterHandler>();
        }

        private static void AddCommandHandlersToDI(IServiceCollection serviceCollection)
        {
            serviceCollection.AddScoped<AdminCH>();
            serviceCollection.AddScoped<CommonCH>();
            serviceCollection.AddScoped<SettingsCH>();
            serviceCollection.AddScoped<WorkoutCH>();
            serviceCollection.AddScoped<TextMessageCH>();
        }

        private static void LogConfiguration(string nlogConfigPath, DbSettings dbSettings)
        {
            string providerName = dbSettings.Provider switch
            {
                DbProvider.Sqlite => "Sqlite",
                DbProvider.PostgreSql => "PostgreSql",
                _ => throw new InvalidOperationException(
                    $"Неизвестный провайдер БД: {dbSettings.Provider}")
            };

            GlobalDiagnosticsContext.Set("DbProviderName", providerName);

            GlobalDiagnosticsContext.Set("LogDbConnectionString", dbSettings.ConnectionString);

            LogManager.Configuration = new XmlLoggingConfiguration(nlogConfigPath);

            LogManager.ReconfigExistingLoggers();
        }

        private static DbContextOptionsBuilder ConfigureDbProvider(DbContextOptionsBuilder options, DbProvider dbProvider, string connectionString)
        {
            return dbProvider switch
            {
                DbProvider.Sqlite => options.UseSqlite(connectionString),
                DbProvider.PostgreSql => options.UseNpgsql(connectionString),
                _ => throw new InvalidOperationException($"Неожиданный провайдер БД: {dbProvider}"),
            };
        }

        // ConfigurationManager при создании маскирует секреты в том же экземпляре configurationData,
        // поэтому провайдер и строку подключения фиксируем до построения хоста и резолва зависимостей.
        // Иначе в PostgreSql-строке Username/Password окажутся заменены на "******".
        private static DbSettings GetDbSettingsCopy(DbSettings dbSettings)
            => new DbSettings() { Provider = dbSettings.Provider, ConnectionString = dbSettings.ConnectionString };

        // Redis-настройки фиксируем копией по той же причине:
        // ConfigurationManager маскирует ConnectionString в том же экземпляре configurationData.Redis
        private static RedisSettings? TryGetRedisSettingsCopy(RedisSettings? redisSettings)
            => redisSettings != null
                ? new RedisSettings() { ConnectionString = redisSettings.ConnectionString, Prefix = redisSettings.Prefix, ContextTtlHours = redisSettings.ContextTtlHours } 
                : null;
    }
}