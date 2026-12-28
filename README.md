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
./WorkoutStorageBot/src/WorkoutStorageBot/Application/Settings/nlog.*

### 3. Соберите и запустите бота

```
cd ../../../docker
docker compose -f docker-compose.selfhosted_bot-sqlite_docker.yml up
```

### 4. Создайте свой первый тренировочный цикл
![til](./CommonResources/DescriptionResources/StartBot.gif)

## :world_map: Карта кнопок

**Легенда:**\
· 🟢 — Конечное действие\
· 🟡 — Назад\
· 🔴 — Вернуться к главному меню\
· 📋 — Список для выбора\
· -> — Переход на другую вкладку\
· => — Продолжение на другой схеме

---
### Главное меню

```mermaid
flowchart LR

    subgraph SG_Start ["Главное меню"]
        direction TB
        S_Workout["Начать тренировку =>"]
        S_Settings["Настройки =>"]
        S_Admin["Админка =>"]
        S_Workout ~~~ S_Settings ~~~ S_Admin
    end
```

### Блок 1. Тренировки

```mermaid
flowchart LR

    classDef terminal fill:#d4edda,stroke:#28a745,color:#155724
    classDef back fill:#fff3cd,stroke:#ffc107,color:#856404
    classDef listNode fill:#e2e3e5,stroke:#6c757d,color:#383d41
    classDef mainMenu fill:#f8d7da,stroke:#dc3545,color:#721c24

    subgraph SG_Workout ["Начать тренировку"]
        direction TB
        W_Last["🟢 Последняя тренировка"]
        W_ByDate["🟢 Найти тренировку по дате"]
        W_DayList["📋 Список дней из тренировочного цикла"]
        W_Back["🟡 Назад"]
        W_Last ~~~ W_ByDate ~~~ W_DayList ~~~ W_Back
    end

    subgraph SG_SelectedDay ["Выбранный день"]
        direction TB
        SD_Find["🟢 Найти тренировку по дате"]
        SD_Exercises["📋 Список упражнений для этого дня"]
        SD_MainMenu["🔴 Вернуться к главному меню"]
        SD_Back["🟡 Назад"]
        SD_Find ~~~ SD_Exercises ~~~ SD_MainMenu ~~~ SD_Back
    end

    W_DayList --> SG_SelectedDay

    class W_Last,W_ByDate,SD_Find terminal
    class SD_MainMenu mainMenu
    class W_Back,SD_Back back
    class W_DayList,SD_Exercises listNode
```

### Блок 2. Настройки

```mermaid
flowchart LR
    classDef terminal fill:#d4edda,stroke:#28a745,color:#155724
    classDef back fill:#fff3cd,stroke:#ffc107,color:#856404

    subgraph SG_Settings ["Настройки"]
        direction TB
        Set_Cycles["Настройка тренировочных циклов =>"]
        Set_Archive["Архив =>"]
        Set_Export["Экспорт тренировок =>"]
        Set_DeleteAcc["🟢 Удалить свой аккаунт"]
        Set_Back["🟡 Назад"]
        Set_Cycles ~~~ Set_Archive ~~~ Set_Export ~~~ Set_DeleteAcc ~~~ Set_Back
    end

    class Set_DeleteAcc terminal
    class Set_Back back
```

#### Блок 2.1 Настройка тренировочных циклов

```mermaid
flowchart LR

    classDef terminal fill:#d4edda,stroke:#28a745,color:#155724
    classDef back fill:#fff3cd,stroke:#ffc107,color:#856404
    classDef listNode fill:#e2e3e5,stroke:#6c757d,color:#383d41
    classDef mainMenu fill:#f8d7da,stroke:#dc3545,color:#721c24

    subgraph SG_CycleSettings ["Настройка тренировочных циклов"]
        direction TB
        C_Add["🟢 Добавить новый цикл"]
        C_Existing["Настройка существующих циклов"]
        C_MainMenu["🔴 Вернуться к главному меню"]
        C_Back["🟡 Назад"]
        C_Add ~~~ C_Existing ~~~ C_MainMenu ~~~ C_Back
    end

    subgraph SG_CycleExisting ["Настройка существующих циклов"]
        direction TB
        CE_List["📋 Список циклов"]
        CE_Back["🟡 Назад"]
        CE_List ~~~ CE_Back
    end

    subgraph SG_CycleSelected ["Настройка выбранного цикла"]
        direction TB
        CS_Active["🟢 Сделать активным"]
        CS_Rename["🟢 Сменить название"]
        CS_Archive["🟢 Добавить в архив"]
        CS_Delete["🟢 Удалить"]
        CS_Days["Настройка дней =>"]
        CS_MainMenu["🔴 Вернуться к главному меню"]
        CS_Back["🟡 Назад"]
        CS_Active ~~~ CS_Rename ~~~ CS_Archive ~~~ CS_Delete ~~~ CS_Days ~~~ CS_MainMenu ~~~ CS_Back
    end

    C_Existing --> SG_CycleExisting
    CE_List --> SG_CycleSelected

    class C_Add,CS_Active,CS_Rename,CS_Archive,CS_Delete terminal
    class C_MainMenu,CS_MainMenu mainMenu
    class C_Back,CE_Back,CS_Back back
    class CE_List listNode
```

##### Блок 2.1.1 Настройка дней

```mermaid
flowchart LR

    classDef terminal fill:#d4edda,stroke:#28a745,color:#155724
    classDef back fill:#fff3cd,stroke:#ffc107,color:#856404
    classDef listNode fill:#e2e3e5,stroke:#6c757d,color:#383d41
    classDef mainMenu fill:#f8d7da,stroke:#dc3545,color:#721c24

    subgraph SG_DaySettings ["Настройка дней"]
        direction TB
        D_Add["🟢 Добавить новый день в цикл"]
        D_Existing["Настройка существующих дней"]
        D_MainMenu["🔴 Вернуться к главному меню"]
        D_Back["🟡 Назад"]
        D_Add ~~~ D_Existing ~~~ D_MainMenu ~~~ D_Back
    end

    subgraph SG_DayExisting ["Настройка существующих дней"]
        direction TB
        DE_List["📋 Список дней"]
        DE_Back["🟡 Назад"]
        DE_List ~~~ DE_Back
    end

    subgraph SG_DaySelected ["Настройка выбранного дня"]
        direction TB
        DS_Rename["🟢 Сменить название"]
        DS_Move["🟢 Перенести день"]
        DS_Archive["🟢 Добавить в архив"]
        DS_Delete["🟢 Удалить"]
        DS_Exercises["Настройка упражнений =>"]
        DS_MainMenu["🔴 Вернуться к главному меню"]
        DS_Back["🟡 Назад"]
        DS_Rename ~~~ DS_Move ~~~ DS_Archive ~~~ DS_Delete ~~~ DS_Exercises ~~~ DS_MainMenu ~~~ DS_Back
    end

    D_Existing --> SG_DayExisting
    DE_List --> SG_DaySelected

    class D_Add,DS_Rename,DS_Move,DS_Archive,DS_Delete terminal
    class D_MainMenu,DS_MainMenu mainMenu
    class D_Back,DE_Back,DS_Back back
    class DE_List listNode
```

###### Блок 2.1.1.1 Настройка упражнений

```mermaid
flowchart LR

    classDef terminal fill:#d4edda,stroke:#28a745,color:#155724
    classDef back fill:#fff3cd,stroke:#ffc107,color:#856404
    classDef listNode fill:#e2e3e5,stroke:#6c757d,color:#383d41
    classDef mainMenu fill:#f8d7da,stroke:#dc3545,color:#721c24

    subgraph SG_ExSettings ["Настройка упражнений"]
        direction TB
        E_Add["🟢 Добавить новые упражнения в день"]
        E_Existing["Настройка сущ. упражнений"]
        E_MainMenu["🔴 Вернуться к главному меню"]
        E_Back["🟡 Назад"]
        E_Add ~~~ E_Existing ~~~ E_MainMenu ~~~ E_Back
    end

    subgraph SG_ExExisting ["Настройка существующих упражнений"]
        direction TB
        EE_List["📋 Список упражнений"]
        EE_Back["🟡 Назад"]
        EE_List ~~~ EE_Back
    end

    subgraph SG_ExSelected ["Настройка выбранного упражнения"]
        direction TB
        ES_Rename["🟢 Сменить название"]
        ES_Type["🟢 Сменить тип"]
        ES_Move["🟢 Перенести упражнение"]
        ES_Archive["🟢 Добавить в архив"]
        ES_Delete["🟢 Удалить"]
        ES_MainMenu["🔴 Вернуться к главному меню"]
        ES_Back["🟡 Назад"]
        ES_Rename ~~~ ES_Type ~~~ ES_Move ~~~ ES_Archive ~~~ ES_Delete ~~~ ES_MainMenu ~~~ ES_Back
    end

    E_Existing --> SG_ExExisting
    EE_List --> SG_ExSelected

    class E_Add,ES_Rename,ES_Type,ES_Move,ES_Archive,ES_Delete terminal
    class E_MainMenu,ES_MainMenu mainMenu
    class E_Back,EE_Back,ES_Back back
    class EE_List listNode
```

#### Блок 2.2 Архив

```mermaid
flowchart LR

    classDef back fill:#fff3cd,stroke:#ffc107,color:#856404
    classDef listNode fill:#e2e3e5,stroke:#6c757d,color:#383d41
    classDef mainMenu fill:#f8d7da,stroke:#dc3545,color:#721c24

    subgraph SG_Archive ["Архив"]
        direction TB
        Ar_Cycles["Архивированные циклы"]
        Ar_Days["Архивированные дни"]
        Ar_Exercises["Архивированные упражнения"]
        Ar_MainMenu["🔴 Вернуться к главному меню"]
        Ar_Back["🟡 Назад"]
        Ar_Cycles ~~~ Ar_Days ~~~ Ar_Exercises ~~~ Ar_MainMenu ~~~ Ar_Back
    end

    subgraph SG_ArchiveLists ["Архивные списки"]
        direction TB
        ArL_Cycles["📋 Список арх. циклов"]
        ArL_Days["📋 Список арх. дней"]
        ArL_Exercises["📋 Список арх. упражнений"]
        ArL_Back["🟡 Назад"]
        ArL_Cycles ~~~ ArL_Days ~~~ ArL_Exercises ~~~ ArL_Back
    end

    Ar_Cycles --> SG_ArchiveLists
    Ar_Days --> SG_ArchiveLists
    Ar_Exercises --> SG_ArchiveLists

    class Ar_MainMenu mainMenu
    class Ar_Back,ArL_Back back
    class ArL_Cycles,ArL_Days,ArL_Exercises listNode
```

#### Блок 2.3 Экспорт тренировок

```mermaid
flowchart LR

    classDef terminal fill:#d4edda,stroke:#28a745,color:#155724
    classDef back fill:#fff3cd,stroke:#ffc107,color:#856404
    classDef mainMenu fill:#f8d7da,stroke:#dc3545,color:#721c24

    subgraph SG_Export ["Экспорт тренировок"]
        direction TB
        Ex_Excel["Экспорт тренировок в Excel"]
        Ex_Json["Экспорт тренировок в JSON"]
        Ex_MainMenu["🔴 Вернуться к главному меню"]
        Ex_Back["🟡 Назад"]
        Ex_Excel ~~~ Ex_Json ~~~ Ex_MainMenu ~~~ Ex_Back
    end

    subgraph SG_ExportPeriod ["Экспорт тренировок в Excel/JSON"]
        direction TB
        ExP_Month["🟢 Месяц"]
        ExP_Quarter["🟢 Квартал"]
        ExP_HalfYear["🟢 Полгода"]
        ExP_Year["🟢 Год"]
        ExP_AllTime["🟢 За всё время"]
        ExP_Back["🟡 Назад"]
        ExP_Month ~~~ ExP_Quarter ~~~ ExP_HalfYear ~~~ ExP_Year ~~~ ExP_AllTime ~~~ ExP_Back
    end

    Ex_Excel --> SG_ExportPeriod
    Ex_Json --> SG_ExportPeriod

    class ExP_Month,ExP_Quarter,ExP_HalfYear,ExP_Year,ExP_AllTime terminal
    class Ex_MainMenu mainMenu
    class Ex_Back,ExP_Back back
```

### Блок 3. Администрирование

```mermaid
flowchart LR
    classDef terminal fill:#d4edda,stroke:#28a745,color:#155724
    classDef back fill:#fff3cd,stroke:#ffc107,color:#856404
    classDef mainMenu fill:#f8d7da,stroke:#dc3545,color:#721c24

    subgraph SG_Admin ["Админка"]
        direction TB
        A_Logs["Логи"]
        A_Users["Администрирование пользователей"]
        A_StartCfg["🟢 Показать стартовую настройку"]
        A_Limits["🟢 Сменить режим использования лимитов"]
        A_WhiteList["🟢 Сменить режим Белого списка"]
        A_Shutdown["🟢 Выключить бота"]
        A_Back["🟡 Назад"]
        A_Logs ~~~ A_Users ~~~ A_StartCfg ~~~ A_Limits ~~~ A_WhiteList ~~~ A_Shutdown ~~~ A_Back
    end

    subgraph SG_Logs ["Логи"]
        direction TB
        L_Last["🟢 Показать последний лог"]
        L_Errors["🟢 Показать последние логи ошибок"]
        L_ById["🟢 Найти лог по ID"]
        L_ByEvent["🟢 Найти лог по eventID"]
        L_MainMenu["🔴 Вернуться к главному меню"]
        L_Back["🟡 Назад"]
        L_Last ~~~ L_Errors ~~~ L_ById ~~~ L_ByEvent ~~~ L_MainMenu ~~~ L_Back
    end

    subgraph SG_AdminUsers ["Администрирование пользователей"]
        direction TB
        AU_Sessions["🟢 Показать ко-во активных сессий"]
        AU_SendUser["🟢 Отослать сообщение пользователю"]
        AU_SendActive["🟢 Разослать сообщение по активным сессиям"]
        AU_SendAll["🟢 Разослать сообщение всем пользователям"]
        AU_WLBL["🟢 Сменить white/black list у пользователя"]
        AU_Delete["🟢 Удалить пользователя"]
        AU_MainMenu["🔴 Вернуться к главному меню"]
        AU_Back["🟡 Назад"]
        AU_Sessions ~~~ AU_SendUser ~~~ AU_SendActive ~~~ AU_SendAll ~~~ AU_WLBL ~~~ AU_Delete ~~~ AU_MainMenu ~~~ AU_Back
    end

    A_Logs --> SG_Logs
    A_Users --> SG_AdminUsers

    class A_StartCfg,A_Limits,A_WhiteList,A_Shutdown,L_Last,L_Errors,L_ById,L_ByEvent,AU_Sessions,AU_SendUser,AU_SendActive,AU_SendAll,AU_WLBL,AU_Delete terminal
    class L_MainMenu,AU_MainMenu mainMenu
    class A_Back,L_Back,AU_Back back
```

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