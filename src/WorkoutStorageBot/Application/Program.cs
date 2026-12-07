using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NLog;
using NLog.Extensions.Hosting;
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
using WorkoutStorageBot.Model.AppContext;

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

            LogManager.Setup().LoadConfigurationFromFile(nlogConfigPath);

            return Host.CreateDefaultBuilder()
                       .ConfigureLogging(logging =>
                       {
                           logging.ClearProviders();
                       })
                       .UseNLog()
                       .ConfigureServices((context, serviceCollection) =>
                       {
                           AddStorageDataToolsToDI(serviceCollection, configurationData);

                           AddConfigurationHelpersToDI(serviceCollection, configurationData);

                           AddCoreLogicToolsToDI(serviceCollection);

                           AddTelegramToolsToDI(serviceCollection, configurationData.Bot.Token);

                           AddRepositoriesToDI(serviceCollection);

                           AddMainHandlersToDI(serviceCollection);

                           AddCommandHandlersToDI(serviceCollection);
                       })
                       .Build();
        }

        private static void AddStorageDataToolsToDI(IServiceCollection serviceCollection, ConfigurationData configurationData)
        {
            serviceCollection.AddDbContext<EntityContext>(options => options.UseSqlite(configurationData.DB.ConnectionString)
                                                                                           .EnableSensitiveDataLogging(false));
            serviceCollection.AddSingleton<IContextKeeper>(_ => GetContextKeeper(configurationData.Bot.IsNeedCacheContext));

            serviceCollection.AddSingleton<ILimitsKeeper, DictionaryLimitsKeeper>();
        }

        private static void AddConfigurationHelpersToDI(IServiceCollection serviceCollection, ConfigurationData configurationData)
        {
            serviceCollection.AddSingleton<ConfigurationManager>(sp => new ConfigurationManager(sp.GetRequiredService<ILogger<ConfigurationManager>>(),
                                                                                                configurationData));
            serviceCollection.AddSingleton<AccessChecker>();
        }

        private static void AddCoreLogicToolsToDI(IServiceCollection serviceCollection)
        {
            serviceCollection.AddSingleton<CancellationManager>();

            serviceCollection.AddScoped<UpdateManager>();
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
            serviceCollection.AddScoped<PrimaryUpdateHandler>();
            serviceCollection.AddScoped<UpdateHandler>();
        }

        private static void AddCommandHandlersToDI(IServiceCollection serviceCollection)
        {
            serviceCollection.AddScoped<AdminCH>();
            serviceCollection.AddScoped<CommonCH>();
            serviceCollection.AddScoped<SettingsCH>();
            serviceCollection.AddScoped<WorkoutCH>();
            serviceCollection.AddScoped<TextMessageCH>();
        }

        private static IContextKeeper GetContextKeeper(bool isNeedCacheMode)
        {
            if (isNeedCacheMode)
                return new MemoryCacheAdapterContextKeeper();
            else
                return new DictionaryAdapterContextKeeper();
        }
    }
}