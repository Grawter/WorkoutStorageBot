# :robot: WorkoutStorageBot

A simple Telegram bot for recording, storing, and viewing workout results

**Read this in other languages:** [Русский](README.md) | **English**

## :pushpin: Description

**WorkoutStorageBot** can:

- Store workout results, split into cycles and days
- Show the latest workout data and filter results by day
- Export workout data to .xlsx and .json files
- Dynamically configure cycles, days, and exercises

---

## :rocket: Quick Start

To get the bot up and running quickly, follow these steps:

### 1. Clone the repository

```
git clone https://github.com/Grawter/WorkoutStorageBot.git
```

### 2. Fill in the initial configuration

```
cd ./WorkoutStorageBot/src/WorkoutStorageBot/Application/Settings
cp TemplateAppSettings.json appsettings.json
nano appsettings.json
```

Specify your Telegram bot token under Bot->Token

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

Logging is handled by the NLOG library -> https://github.com/nlog/NLog \
You can keep the default settings or configure them as needed in the nlog files \
./WorkoutStorageBot/src/WorkoutStorageBot/Application/Settings/nlog.*

### 3. Build and run the bot

```
cd ../../../docker
docker compose -f docker-compose.selfhosted_bot-sqlite_docker.yml up
```

### 4. Create your first workout cycle
![til](./CommonResources/DescriptionResources/StartBot.gif)


## :world_map: Button map
![Description of diagram elements](./CommonResources/DescriptionResources/ButtonsMap.jpg)

## :jigsaw: Full appsettings.json reference

```
{
  // You can customize how settings are read in ConfigurationReader -> GetConfiguration

  /*
  Application operating mode.

  Mode - SelfHosted / Distributed [Optional] [Default - SelfHosted]
  SelfHosted - cache/limits/global flags live in process memory.
  Distributed - cache/limits/global flags live in Redis, DB - PostgreSQL only.
  Any setting can be overridden via an environment variable (section separator — "__"):
  App__Mode, DB__Provider, DB__ConnectionString, Redis__ConnectionString, Bot__Token, etc.
  */
  "App": {
    "Mode": "SelfHosted"
  },

  /*
  Database connection settings.

  EnsureCreated - Whether initial DB initialization is required on application startup (Database.EnsureCreated()) [Optional] [Default - False]
  Provider - DB provider: Sqlite / PostgreSql [Optional] [Default - Sqlite]
  ConnectionString - Connection string in the provider's format [Required]

  After all dependencies are initialized, secrets inside ConnectionString will be masked. See: ConnectionStringCensor
  */
  "DB": {
    "EnsureCreated": "False",
    "Provider": "Sqlite",
    "ConnectionString": "Data Source=data/test.db"
  },

  /*
  Bot functionality settings.

  Token - Token for controlling the bot [Required]
  WhiteListIsEnable - Whether to enable whitelist mode [Required]
  OwnersChatIDs - Telegram IDs of the bot admins (for access to the admin panel) [Required]
  SlidingExpirationLocalCache - Lifetime of the local context cache (MemoryCacheContextKeeper) in hours without access (sliding TTL) [Optional] [Default - 0, i.e. permanent]
  Only meaningful in SelfHosted mode; ignored in Distributed.
  IsNeedLimits - Whether to enable limits mode. [Optional] [Default - True]
  IsSupportOnlyKnownTypes - Support only known update types (UpdateType.Message, UpdateType.CallbackQuery). [Optional] [Default - True]

  After all dependencies are initialized, Token will be masked. See: ConnectionStringCensor.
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
  Operation notification settings.

  NotifyOwnersAboutCriticalErrors - Send notifications to admins about critical errors in the bot [Required]
  NotifyOwnersAboutRuntimeErrors - Send notifications to admins about non-critical errors in the bot [Required]
  */
  "Notifications": {
    "NotifyOwnersAboutCriticalErrors": "False",
    "NotifyOwnersAboutRuntimeErrors": "False"
  },

  /*
  Redis settings (required for Distributed mode, ignored in SelfHosted).

  ConnectionString - Redis connection string in the native StackExchange.Redis format [Required for Distributed]
  Prefix - Key prefix in Redis [Optional] [Default - wsb]
  ContextTtlHours - User context lifetime in hours without access (sliding TTL) [Optional] [Default - 0, i.e. permanent]

  After all dependencies are initialized, secrets inside ConnectionString will be masked. See: ConnectionStringCensor.
  */
  "Redis": {
    "ConnectionString": "",
    "Prefix": "wsb",
    "ContextTtlHours": "0"
  },

  /*
  AboutBot - Description shown from the settings menu via the "About bot" button [Optional]
  */
  "AboutBot": "Some information about <b>bot</b>"
}
```

## :gear: Launch modes (Compose)

The `docker` folder contains several scenarios and .env.*.example files for them:
- **`docker-compose.distributed_bot-infra_external`** — Distributed mode with connection strings to existing PG DB and Redis.
- **`docker-compose.distributed_bot-infra_docker`** — Distributed mode with PG DB and Redis running in Docker.
- **`docker-compose.selfhosted_bot-pg_external`** — Standalone mode with in-memory cache and a connection string to an existing PG DB.
- **`docker-compose.selfhosted_bot-pg_docker`** — Standalone mode with in-memory cache and PG DB running in Docker.
- **`docker-compose.selfhosted_bot-sqlite_docker`** — Standalone mode with in-memory cache and a local Sqlite database.

Example of launching Distributed mode:

```
cd docker
<Create and fill in the .env file following the .env.docker-compose.distributed_bot-infra_external.example>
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

### :clipboard: Table descriptions
**Domains**

- UserInformation — User profiles

- Cycle — User workout cycles

- Day — Workout days within a cycle

- Exercise — Exercises within a workout day

- ResultExercise — Exercise execution results

**Infrastructure Tables**

- ImportInfo - Stores the history of imported domain entities

- Log - Log table (infrastructure, no FK)

## :toolbox: Additional information

Data storage: SQLite / PostgreSQL + EF Core; Redis — for Distributed mode
- **WorkoutStorageBot** - Bot logic handling
- **WorkoutStorageImport** - Utility for importing workout data from JSON
- **WorkoutStorageModels** - Models
- **WorkoutStorageBot.UnitTests** - Unit tests
- **WorkoutStorageBot.IntegrationTests** - Integration tests
- **WorkoutStorageBot.E2ETests** - E2E tests
- **WorkoutStorageImport.UnitTests** - Tests for the data import utility
- **WorkoutStorageBot.TestCommon** - Shared test logic