# :robot: WorkoutStorageBot

Простой Telegram-бот для записи, хранения и просмотра результатов тренировок

**Читайте на других языках:** **Русский** | [English](README.en.md)

## :pushpin: Описание

**WorkoutStorageBot** — умеет:

- Хранить результаты тренировок, разбивая их на циклы и дни
- Показывать последние данные тренировок, а также фильтровать результаты по дням
- Экспортировать данные тренировок в файлы .xlsx и .json
- Динамически настраивать циклы, дни, упражнения

---

## :rocket: Quick Start

Чтобы быстро запустить бота, следуйте этим шагам:

### 1. Клонируйте репозиторий

```
git clone https://github.com/Grawter/WorkoutStorageBot.git
```

### 2. Заполните стартовую настройку

```
cd ./WorkoutStorageBot/src/WorkoutStorageBot/Application/Settings
cp TemplateAppSettings.json appsettings.json
nano appsettings.json
```

Укажите токен своего Telegram-бота в Bot->Token

```
{
  "App": {
    "Mode": "SelfHosted"
  },

  "DB": {
    "EnsureCreated": "False",
    "Provider": "Sqlite",
    "ConnectionString": "Data Source=data/test.db"
  },

  "Bot": {
    "Token": "<Your telegram bot token>",
    "WhiteListIsEnable": "False",
    "OwnersChatIDs": [ "000000000" ],
    "SlidingExpirationLocalCache": "0",
    "IsNeedLimits": "True",
    "IsSupportOnlyKnownTypes": "True"
  },

  "Notifications": {
    "NotifyOwnersAboutCriticalErrors": "False",
    "NotifyOwnersAboutRuntimeErrors": "False"
  }
}
```
Логгирование осуществляется средствами библиотеки NLOG -> https://github.com/nlog/NLog \
Можно оставить дефолтное, либо настроить по необходимости /nlog файлы\
./WorkoutStorageBot/src/WorkoutStorageBot/Application/Settings/nlog.* \

### 3. Соберите и запустите бота

```
cd ../../../docker
docker compose -f docker-compose.selfhosted_bot-sqlite_docker.yml up
```

### 4. Создайте свой первый тренировочный цикл
![til](./CommonResources/DescriptionResources/StartBot.gif)


## :world_map: Карта кнопок
![Описание элементов схемы](./CommonResources/DescriptionResources/ButtonsMap.jpg)

## :jigsaw: Полное описание настройки appsettings.json

```
{
  // Настроить считывание настроек под свои нужды можно в ConfigurationReader -> GetConfiguration

  /*
  Режим работы приложения.

  Mode - SelfHosted / Distributed [Необязательно] [По умолчанию - SelfHosted]
  SelfHosted - кэш/лимиты/глобальные флаги живут в памяти процесса.
  Distributed - кэш/лимиты/глобальные флаги живут в Redis, БД - только PostgreSql.
  Любую настройку можно переопределить переменной окружения (разделитель секций — "__"):
  App__Mode, DB__Provider, DB__ConnectionString, Redis__ConnectionString, Bot__Token и т.д.
  */
  "App": {
    "Mode": "SelfHosted"
  },

  /*
  Настройки подключения к БД.

  EnsureCreated - Требуется ли первичная инициализация БД при старте приложения (Database.EnsureCreated()) [Необязательно] [По умолчанию - False]
  Provider - Провайдер БД: Sqlite / PostgreSql [Необязательно] [По умолчанию - Sqlite]
  ConnectionString - Строка подключения в формате провайдера [Обязательно]

  После инициализации всех зависимостей секреты внутри ConnectionString будут замаскированы. Подробнее: ConnectionStringCensor
  */
  "DB": {
    "EnsureCreated": "False",
    "Provider": "Sqlite",
    "ConnectionString": "Data Source=data/test.db"
  },

  /*
  Настройки функциональности бота.

  Token - Токен для управления ботом [Обязательно]
  WhiteListIsEnable - Нужно ли включать режим белого списка [Обязательно]
  OwnersChatIDs - Telegram ID админов бота (для доступа к админке) [Обязательно]
  SlidingExpirationLocalCache - Время жизни локального кэша контекстов (MemoryCacheContextKeeper) в часах без обращений (sliding TTL) [Необязательно] [По умолчанию - 0. Т.е. постоянно]
  Имеет смысл только в режиме SelfHosted, в Distributed игнорируется.
  IsNeedLimits - Нужно ли включать режим лимитов. [Необязательно] [По умолчанию - True]
  IsSupportOnlyKnownTypes - Поддерживать только известные типы обновлений (UpdateType.Message, UpdateType.CallbackQuery). [Необязательно] [По умолчанию - True]

  После инициализации всех зависимостей Token будет замаскирован. Подробнее: ConnectionStringCensor.
  */
  "Bot": {
    "Token": "<Your telegram bot token>",
    "WhiteListIsEnable": "False",
    "OwnersChatIDs": [ "000000000" ],
    "SlidingExpirationLocalCache": "0",
    "IsNeedLimits": "True",
    "IsSupportOnlyKnownTypes": "True"
  },

  /*
  Настройки уведомлений об операциях.

  NotifyOwnersAboutCriticalErrors - Отсылать уведомления админам о критических ошибках в боте [Обязательно]
  NotifyOwnersAboutRuntimeErrors - Отсылать уведомления админам о некритических ошибках в боте [Обязательно]
  */
  "Notifications": {
    "NotifyOwnersAboutCriticalErrors": "False",
    "NotifyOwnersAboutRuntimeErrors": "False"
  },

  /*
  Настройки Redis (обязательны для режима Distributed, в SelfHosted игнорируются).

  ConnectionString - Строка подключения к Redis в нативном формате StackExchange.Redis [Обязательно для Distributed]
  Prefix - Префикс ключей в Redis [Необязательно] [По умолчанию - wsb]
  ContextTtlHours - Время жизни контекста пользователя в часах без обращений (sliding TTL) [Необязательно] [По умолчанию - 0. Т.е. постоянно]

  После инициализации всех зависимостей секреты внутри ConnectionString будут замаскированы. Подробнее: ConnectionStringCensor.
  */
  "Redis": {
    "ConnectionString": "",
    "Prefix": "wsb",
    "ContextTtlHours": "0"
  },

  /*
  AboutBot - Описание, выводимое из меню настройки по кнопке "О боте" [Необязательно]
  */
  "AboutBot": "Some information about <b>bot</b>"
}
```

## :gear: Режимы запуска (Compose)

В папке `docker` лежат несколько сценариев и .env.*.example для на них:
- **`docker-compose.distributed_bot-infra_external`** — Распределённый режим с указанием строк подключения к уже существующим PG DB и Redis.
- **`docker-compose.distributed_bot-infra_docker`** — Распределённый режим, PG DB и Redis поднимаются в докере.
- **`docker-compose.selfhosted_bot-pg_external`** — Автономный режим с кэшем в памяти и указанием строки подключения к уже существующей PG DB.
- **`docker-compose.selfhosted_bot-pg_docker`** — Автономный режим с кэшем в памяти и PG DB поднятой в докере.
- **`docker-compose.selfhosted_bot-sqlite_docker`** — Автономный режим с кэшем в памяти и локальной базой данных Sqlite.

Пример запуска распределённого режима:

```
cd docker
<Создание и заполнение .env файла по примеру .env.docker-compose.distributed_bot-infra_external.example>
docker compose -f docker-compose.distributed_bot-infra_external.yml up
```

## :briefcase: Database Schema

```
Domains:
+---------------------+      +-------------------------------+      +---------------------+      +-----------------------+      +------------------------+
|   UserInformation   | 1  * |             Cycle             | 1  * |         Day         | 1  * |       Exercise        | 1  * |     ResultExercise     |
+---------------------+------>-------------------------------+------>---------------------+------>-----------------------+------>------------------------+
| Id (PK) : int       |      | Id (PK) : int                 |      | Id (PK) : int       |      | Id (PK) : int         |      | Id (PK) : int          |
| UserId : long       |      | Name : string                 |      | Name : string       |      | Name : string         |      | Count : int?           |
| FirstName : string  |      | UserInformationId (FK) : int  |      | CycleId (FK) : int  |      | Mode : ExercisesMods  |      | Weight : float?        |
| Username : string   |      | IsActive : bool               |      | IsArchive : bool    |      | DayId (FK) : int      |      | FreeResult : string?   |
| WhiteList : bool    |      | IsArchive : bool              |      |                     |      | IsArchive : bool      |      | DateTime : DateTime    |
| BlackList : bool    |      |                               |      |                     |      |                       |      | ExerciseId (FK) : int  |
| TimeZoneId : string |      |                               |      |                     |      |                       |      |                        |
+---------------------+      +-------------------------------+      +---------------------+      +-----------------------+      +------------------------+

==========================================================================================================================================================

Infrastructure Tables:
+-------------------------+      +-------------------------------+
|           Log           |      |          ImportInfo           |
+-------------------------+      +-------------------------------+
| Id (PK) : int           |      | Id (PK) : int                 |
| LogLevel : string       |      | DomainType : string           |
| EventID : int?          |      | DomainId : int                |
| EventName : string?     |      | UserInformationId (FK) : int  |
| DateTime : DateTime     |      | DateTime : DateTime           |
| Message : string        |      |                               |
| SourceContext : string  |      |                               |
| TelegramUserId : long?  |      |                               |
+-------------------------+      +-------------------------------+

==================================================================

Enums in Tables:
+------------------+
|  ExercisesMods   |
+------------------+
| Count = 0        |
| WeightCount = 1  |
| Timer = 2        |
| FreeResult = 3   |
+-------------------+
```
### :clipboard: Описание таблиц
**Domains**

- UserInformation — Профили пользователей

- Cycle — Тренировочные циклы пользователей

- Day — Тренировочные дни внутри цикла

- Exercise — Упражнения внутри тренировочного дня

- ResultExercise — Результаты выполнения упражнений

**Infrastructure Tables**

- ImportInfo - Хранит историю об импорте доменных сущностей

- Log - Таблица логов (инфраструктурная, без FK)

## :toolbox: Дополнительная информация

Хранение данных: SQLite / PostgreSQL + EF Core; Redis — для Distributed режима
- **WorkoutStorageBot** - Обработка логики бота
- **WorkoutStorageImport** - Утилита для импорта данных тренировок из JSON
- **WorkoutStorageModels** - Модели
- **WorkoutStorageBot.UnitTests** - Unit тесты
- **WorkoutStorageBot.IntegrationTests** - Интеграционные тесты
- **WorkoutStorageBot.E2ETests** - E2E тесты
- **WorkoutStorageImport.UnitTests** - Тесты утилты для импорта данных
- **WorkoutStorageBot.TestCommon** - Общая логика тестов