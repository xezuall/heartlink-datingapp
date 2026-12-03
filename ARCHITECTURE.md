# 🏗 Архитектура HeartLink

Документ описывает устройство приложения **HeartLink** — локального WPF-приложения для знакомств на .NET 11. Здесь собраны слои, зависимости, схема базы данных, UML-диаграммы, сценарии работы и решения, принятые при проектировании.

- [1. Цели и ограничения](#1-цели-и-ограничения)
- [2. Общая архитектура](#2-общая-архитектура)
- [3. Структура проекта](#3-структура-проекта)
- [4. Слои и зависимости](#4-слои-и-зависимости)
- [5. Запуск и жизненный цикл](#5-запуск-и-жизненный-цикл)
- [6. Навигация и представления](#6-навигация-и-представления)
- [7. Данные и SQLite](#7-данные-и-sqlite)
- [8. ER-диаграмма](#8-er-диаграмма)
- [9. Диаграмма вариантов использования](#9-диаграмма-вариантов-использования)
- [10. Диаграмма классов](#10-диаграмма-классов)
- [11. Сценарии (sequence-диаграммы)](#11-сценарии-sequence-диаграммы)
- [12. Ключевые алгоритмы](#12-ключевые-алгоритмы)
- [13. Потоки и асинхронность](#13-потоки-и-асинхронность)
- [14. Обработка ошибок](#14-обработка-ошибок)
- [15. Безопасность](#15-безопасность)
- [16. Оформление и ресурсы WPF](#16-оформление-и-ресурсы-wpf)
- [17. Сборка, запуск и сброс данных](#17-сборка-запуск-и-сброс-данных)
- [18. Расширение приложения](#18-расширение-приложения)
- [19. Ограничения](#19-ограничения)

---

## 1. Цели и ограничения

### Цели

1. Полностью **рабочее** настольное приложение для знакомств: регистрация, вход, поиск, лайки, взаимные симпатии, чаты, редактирование профиля.
2. Современный интерфейс: тёмная тема, Fluent Design, закруглённые карточки, градиентные акценты.
3. **Офлайн-работа**: никаких сетевых запросов, внешних картинок и облачных сервисов.
4. Чистая структура **MVVM**: представления не содержат бизнес-логики.
5. Локальное хранение в **SQLite** с автоматическим созданием схемы и тестовых данных.
6. Сборка `dotnet build` без ошибок и предупреждений.

### Ограничения

- Только Windows (WPF, `net11.0-windows`).
- Один пользователь за сеанс; многопользовательского сервера нет.
- База данных не шифруется: это учебный проект, а не продакшн-сервис.
- Автоответы имитируются локально, реального собеседника нет.
- Статус «Онлайн» и цель знакомства — демонстрационные данные; сервиса присутствия нет.
- Дизайн рассчитан на окно от 1020×660; мобильной адаптации нет.

---

## 2. Общая архитектура

Приложение построено по схеме **MVVM + слои Services/Data** с единственной точкой сборки зависимостей (`AppServices`).

```mermaid
flowchart TB
    subgraph Presentation["Presentation · WPF"]
        direction LR
        Windows["Windows<br/>LoginWindow · MainWindow"]
        Pages["Pages<br/>Discover · Chats · Stats · Profile"]
        Views["XAML + Converters<br/>bindings, styles, animations"]
    end

    subgraph ViewModels["ViewModels · MVVM"]
        direction LR
        LoginVM["LoginViewModel"]
        MainVM["MainViewModel"]
        DiscoverVM["DiscoverViewModel"]
        ChatsVM["ChatsViewModel"]
        StatsVM["StatsViewModel"]
        ProfileVM["ProfileViewModel"]
    end

    subgraph Services["Services · Application"]
        direction LR
        Auth["AuthService"]
        Match["MatchService"]
        Chat["ChatService"]
        History["ProfileHistoryService"]
        Profile["ProfileService"]
        Avatar["AvatarService"]
        Dialog["FileDialogService"]
    end

    subgraph Data["Data · Infrastructure"]
        direction LR
        Repos["UserRepository<br/>LikeRepository<br/>MessageRepository<br/>ProfileHistoryRepository"]
        Db["DatabaseService<br/>SQLite + WAL"]
        Init["DatabaseInitializer"]
        Mapping["DataMapping"]
    end

    Windows --> Views
    Pages --> Views
    Views -->|"DataContext, ICommand"| ViewModels
    LoginVM --> Auth
    MainVM --> DiscoverVM
    MainVM --> ChatsVM
    MainVM --> StatsVM
    MainVM --> ProfileVM
    DiscoverVM --> Match
    DiscoverVM --> History
    ChatsVM --> Chat
    StatsVM --> History
    ProfileVM --> Profile
    ProfileVM --> Dialog
    Auth --> Avatar
    Auth --> Repos
    Match --> Repos
    Chat --> Repos
    History --> Repos
    Profile --> Repos
    Avatar --> Db
    Repos --> Db
    Repos --> Mapping
    Init --> Db
    Init --> Repos
    Init --> Avatar
    MainVM -.->|"создаёт"| DiscoverVM
    MainVM -.->|"создаёт"| ChatsVM
    MainVM -.->|"создаёт"| StatsVM
    MainVM -.->|"создаёт"| ProfileVM
```

**Правила зависимостей:**

- `Views` → `ViewModels` → `Services` → `Data` → `SQLite`.
- Обратных зависимостей нет: `Data` ничего не знает о WPF и ViewModel.
- Модели (`Models`) — простые POCO без поведения, кроме вычисляемых свойств (`InterestsList`, `Initials`).
- `Services` не создают зависимости сами: всё передаётся через конструкторы.
- `AppServices` — единственное место, где собирается граф объектов.

---

## 3. Структура проекта

```text
Проект по умолчанию/
│
├── DatingApp.csproj               WinExe, net11.0-windows, UseWPF, NuGet-пакеты
├── App.xaml                       Тема WPF-UI, палитра, стили, конвертеры
├── App.xaml.cs                    Composition root, запуск LoginWindow
├── AssemblyInfo.cs                Метаданные сборки
├── README.md                      Пользовательская документация
├── ARCHITECTURE.md                Этот документ
│
├── Models/
│   ├── User.cs                    Анкета + цель знакомства, InterestsList, Initials
│   ├── Like.cs                    Лайк или пропуск
│   ├── Message.cs                 Сообщение
│   ├── ChatPartner.cs             Пара «собеседник + последнее сообщение»
│   ├── ProfileHistoryEntry.cs     Запись истории просмотров + анкета
│   └── UserStatistics.cs          Сводная статистика (record)
│
├── Data/
│   ├── DatabaseService.cs         Путь к БД, подключение, схема, индексы, миграции
│   ├── DatabaseInitializer.cs     8 стартовых анкет + генерация аватарок
│   ├── DataMapping.cs             SQLite ↔ модели, ISO-8601 UTC
│   ├── UserRepository.cs          CRUD анкет, фильтры, города
│   ├── LikeRepository.cs          Лайки, пропуски, взаимность, счётчики
│   ├── ProfileHistoryRepository.cs История просмотров и возврат анкет
│   └── MessageRepository.cs       Переписка, последнее сообщение, счётчик
│
├── Services/
│   ├── AppServices.cs             Composition root
│   ├── AuthService.cs             Вход, регистрация, демо-вход
│   ├── MatchService.cs            Кандидаты, совместимость, лайк
│   ├── ChatService.cs             Чаты, отправка, автоответы
│   ├── ProfileHistoryService.cs   Сброс истории, возврат, статистика
│   ├── ProfileService.cs          Сохранение анкеты и фото + диалог файла
│   └── AvatarService.cs           Отрисовка PNG-аватарок
│
├── ViewModels/
│   ├── ObservableObject.cs        INotifyPropertyChanged, SetProperty
│   ├── RelayCommand.cs            ICommand + CanExecute
│   ├── LoginViewModel.cs          Вход / регистрация / демо
│   ├── MainViewModel.cs           Пользователь + четыре дочерние VM
│   ├── DiscoverViewModel.cs       Фильтры, очередь кандидатов, лайки
│   ├── ChatsViewModel.cs          Список чатов, переписка, автоответ
│   ├── ChatItemViewModel.cs       Элемент списка чатов + MessageViewModel
│   ├── StatsViewModel.cs          Статистика и история просмотров
│   ├── HistoryItemViewModel.cs    Строка истории + команда «Вернуть»
│   └── ProfileViewModel.cs        Редактирование анкеты и фото
│
├── Views/
│   ├── LoginWindow.xaml(.cs)      Экран входа и регистрации
│   ├── MainWindow.xaml(.cs)       FluentWindow + NavigationView
│   ├── AppPageProvider.cs         Фабрика страниц для NavigationView
│   └── Pages/
│       ├── DiscoverPage.xaml(.cs) Карточка кандидата + оверлей матча
│       ├── ChatsPage.xaml(.cs)    Список симпатий + переписка
│       ├── StatsPage.xaml(.cs)    Статистика + история просмотров
│       └── ProfilePage.xaml(.cs)  Профиль и форма редактирования
│
├── Converters/
│   ├── PhotoPathConverter.cs      Относительный путь → BitmapImage
│   ├── VisibilityConverters.cs    bool/string/null → Visibility
│   ├── BoolToHorizontalAlignmentConverter.cs
│   └── InterestToBrushConverter.cs
│
├── Helpers/
│   ├── PasswordHasher.cs          PBKDF2-SHA256
│   └── TimeFormatter.cs           UTC → локальное время
│
├── bin/Debug/net11.0-windows/
│   ├── DatingApp.exe
│   ├── dating.db                  Создаётся при первом запуске
│   └── Avatars/                   Создаётся и наполняется при первом запуске
│
└── obj/                           Промежуточные артефакты сборки
```

---

## 4. Слои и зависимости

### 4.1 Models

Простые классы без зависимостей от WPF и БД:

| Класс | Назначение |
|---|---|
| `User` | Анкета: Id, Email, PasswordHash, Name, Age, Gender, City, Interests, Bio, LookingFor, PhotoPath. Вычисляет `InterestsList` и `Initials`. |
| `Like` | Оценка: FromUserId, ToUserId, IsLike, CreatedAt. |
| `Message` | Сообщение: SenderId, ReceiverId, Text, SentAt. |
| `ChatPartner` | Транспортный объект для списка чатов: `User` + `LastMessage`. |
| `ProfileHistoryEntry` | Запись истории: UserId, TargetUserId, IsLike, CreatedAt и вложенная анкета `TargetUser`. |
| `UserStatistics` | `record` со счётчиками: LikesGiven, MutualMatches, MessagesCount, SkippedCount. |

### 4.2 Data

| Класс | Ответственность |
|---|---|
| `DatabaseService` | Вычисляет `BaseDirectory`, `DatabasePath`, `AvatarsDirectory`; хранит connection string; создаёт папку `Avatars`; открывает соединение с `PRAGMA foreign_keys = ON` и `busy_timeout`; создаёт таблицы и индексы; добавляет колонку `LookingFor` и переносит старые оценки в историю. |
| `DatabaseInitializer` | Вызывает `EnsureSchema()`. Если `Users` пуста — вставляет 8 анкет вместе с целью знакомства, генерирует для них аватарки. Пароль всех стартовых анкет — `demo123` (один хеш переиспользуется). |
| `DataMapping` | Единое отображение строк SQLite в модели и обратно. Даты хранятся строками ISO-8601 UTC (`DateTime.ToString("O")`). Отдельно маппит историю вместе с анкетой. |
| `UserRepository` | `GetByEmail`, `GetById`, `Insert`, `Update`, `EmailExists`, `GetCandidates`, `GetCities`, `Count`. |
| `LikeRepository` | `Save` (UPSERT), `Remove`, `HasPositiveLike`, `IsMutual`, `CountGivenLikes`, `CountMutualMatches`, `GetMutualUsers`. |
| `ProfileHistoryRepository` | `Save` (UPSERT), `Delete`, `Clear`, `CountSkipped`, `GetEntries` с JOIN на `Users`. |
| `MessageRepository` | `Insert`, `GetConversation`, `GetLastMessage`, `CountForUser`. |

Все запросы **параметризованы** (`@email`, `@id`, …), поэтому SQL-инъекции через пользовательский ввод невозможны.

### 4.3 Services

| Класс | Ответственность |
|---|---|
| `AppServices` | Создаёт DatabaseService, репозитории, AvatarService, выполняет инициализацию, затем создаёт AuthService, MatchService, ChatService, ProfileHistoryService, ProfileService, FileDialogService. |
| `AuthService` | Валидация, вход, регистрация, демо-вход, выход. Возвращает `AuthResult(Success, Error, User)`. При регистрации сохраняет цель знакомства. |
| `MatchService` | Кандидаты, список городов, пропуск, лайк с вероятностью взаимности 75%, расчёт совместимости, общие интересы. Пишет действие в `Likes` и `ProfileHistory`. Возвращает `MatchResult(IsMatch, MatchedUser, Compatibility)`. |
| `ChatService` | Список взаимных симпатий, переписка, отправка сообщения, генерация автоответа по ключевым словам. |
| `ProfileHistoryService` | История просмотров, сброс истории, возврат пропущенной анкеты в поиск, сборка `UserStatistics` из репозиториев. |
| `ProfileService` | Сохранение анкеты, копирование фото в `Avatars`, проверка занятости email. Здесь же `IFileDialogService` и реализация через `OpenFileDialog`. |
| `AvatarService` | Рисует PNG 512×512 через `DrawingVisual` + `RenderTargetBitmap` + `PngBitmapEncoder`. |

### 4.4 ViewModels

| Класс | Ответственность |
|---|---|
| `ObservableObject` | База `INotifyPropertyChanged`: `SetProperty<T>`, `OnPropertyChanged`. |
| `RelayCommand` | `ICommand` с делегатами и необязательным `CanExecute`. |
| `LoginViewModel` | Поля формы, режим вход/регистрация, команды `Submit`, `DemoLogin`, `ToggleMode`; событие `LoginSucceeded`. |
| `MainViewModel` | Хранит `CurrentUser`, создаёт четыре дочерние VM, связывает события (новый матч → `Chats.Reload`, изменение истории → обновление статистики и пула кандидатов, профиль сохранён → обновление карточки). |
| `DiscoverViewModel` | Очередь кандидатов, фильтры по городу и возрасту, совместимость, общие интересы, лайк/пропуск, счётчик оставшихся анкет, сброс истории, события `MatchHappened` и `HistoryChanged`. |
| `ChatsViewModel` | Список чатов, выбранный чат, сообщения, отправка, индикатор «печатает», автоответ через 1 секунду. |
| `ChatItemViewModel` | Отображаемое имя, аватар, последнее сообщение и время; `MessageViewModel` — текст, время, признак «моё». |
| `StatsViewModel` | Счётчики лайков/мэтчей/сообщений/пропусков, коллекция истории, сброс истории, возврат пропущенной анкеты. |
| `HistoryItemViewModel` | Строка истории: анкета, тип действия, время, видимость и команда «Вернуть». |
| `ProfileViewModel` | Редактируемые поля (включая цель знакомства), валидация, сохранение, загрузка фото, выход; события `ProfileSaved`, `LogoutRequested`. |

### 4.5 Views

- **LoginWindow** — `FluentWindow` с двумя колонками: брендинг и форма. Пароли обрабатываются в code-behind (`PasswordChanged`) и передаются во ViewModel.
- **MainWindow** — `FluentWindow` + `TitleBar` + `NavigationView`. Меню содержит четыре пункта («Поиск анкет», «Чаты и симпатии», «Симпатии и статистика», «Моя анкета»); в футере — карточка пользователя и кнопка выхода.
- **AppPageProvider** — реализует `INavigationViewPageProvider`, создаёт страницы с уже существующими VM.
- **DiscoverPage / ChatsPage / StatsPage / ProfilePage** — `Page` с XAML-разметкой; code-behind используется только для анимации матча, автопрокрутки, Enter-to-send и фокуса.

---

## 5. Запуск и жизненный цикл

```mermaid
sequenceDiagram
    autonumber
    participant OS as Windows
    participant App as App
    participant Theme as WPF-UI Theme
    participant Services as AppServices
    participant DB as DatabaseService
    participant Init as DatabaseInitializer
    participant Login as LoginWindow
    participant Auth as AuthService
    participant Main as MainWindow

    OS->>App: OnStartup
    App->>Theme: Apply(Dark, Mica)
    App->>Services: new AppServices()
    Services->>DB: new DatabaseService()
    DB->>DB: создать папку Avatars
    Services->>Init: Initialize()
    Init->>DB: EnsureSchema()
    alt Users пуста
        Init->>DB: вставить 8 анкет
        Init->>Init: нарисовать 8 PNG-аватарок
    end
    Services-->>App: готовый граф сервисов
    App->>Login: new LoginWindow(Services)
    Login->>Login: Show()
    Login->>Auth: Login / Register / DemoLogin
    Auth-->>Login: AuthResult(User)
    Login->>Main: new MainWindow(Services, user)
    Main->>Main: MainViewModel создаёт Discover/Chats/Stats/Profile
    Main->>Main: NavigationView.Navigate("discover")
    Main->>Login: Close()
```

**Выход из аккаунта:**

1. `ProfileViewModel.LogoutCommand` или кнопка в футере вызывает `LogoutRequested`.
2. `MainWindow` создаёт новый `LoginWindow`, делает его `Application.Current.MainWindow`.
3. Старое главное окно закрывается; подписки на события снимаются в `Closed`.

---

## 6. Навигация и представления

```mermaid
flowchart LR
    Login["LoginWindow"]
    Main["MainWindow"]
    Nav["NavigationView"]
    Discover["DiscoverPage"]
    Chats["ChatsPage"]
    Stats["StatsPage"]
    Profile["ProfilePage"]

    Login -->|"LoginSucceeded"| Main
    Main --> Nav
    Nav -->|"TargetPageTag = discover"| Discover
    Nav -->|"TargetPageTag = chats"| Chats
    Nav -->|"TargetPageTag = stats"| Stats
    Nav -->|"TargetPageTag = profile"| Profile
    Profile -->|"LogoutRequested"| Login
    Main -->|"LogoutRequested"| Login
```

- Пункты меню задают `TargetPageTag` и `TargetPageType`.
- В `MainWindow.OnLoaded` вызывается `RootNavigation.SetPageProviderService(new AppPageProvider(vm))`, затем `Navigate("discover")`; если навигация по тегу не удалась — запасной вариант `Navigate(typeof(DiscoverPage))`.
- `AppPageProvider.GetPage(Type)` возвращает страницу с нужной ViewModel, поэтому состояние фильтров и чатов сохраняется между переключениями.
- Страницы создаются один раз на навигацию; `NavigationView` кэширует их в своём фрейме.

---

## 7. Данные и SQLite

### 7.1 Расположение

```text
AppContext.BaseDirectory/
├── DatingApp.exe
├── dating.db
├── dating.db-wal
├── dating.db-shm
└── Avatars/
    ├── user_1.png … user_8.png
    └── profile_<id>_<timestamp>.jpg|png|bmp
```

`AppContext.BaseDirectory` — папка исполняемого файла. Для `dotnet run` это `bin/Debug/net11.0-windows/`.

### 7.2 Подключение

```csharp
ConnectionString = new SqliteConnectionStringBuilder
{
    DataSource = DatabasePath,
    ForeignKeys = true,
    Pooling = true,
}.ToString();
```

- Пул соединений включён.
- `PRAGMA foreign_keys = ON` и `busy_timeout = 5000` выполняются при каждом открытии.
- `PRAGMA journal_mode = WAL` включается при создании схемы: читатели не блокируют писателя, запись устойчивее.
- Каждая операция репозитория открывает и закрывает соединение (паттерн «connection per operation»). Для настольного приложения этого достаточно, а пул убирает накладные расходы.

### 7.3 Схема

```sql
CREATE TABLE Users
(
    Id           INTEGER PRIMARY KEY,
    Email        TEXT NOT NULL UNIQUE,
    PasswordHash TEXT NOT NULL,
    Name         TEXT NOT NULL,
    Age          INTEGER NOT NULL,
    Gender       TEXT NOT NULL,
    City         TEXT NOT NULL,
    Interests    TEXT NOT NULL DEFAULT '',
    Bio          TEXT NOT NULL DEFAULT '',
    LookingFor   TEXT NOT NULL DEFAULT 'Серьёзные отношения',
    PhotoPath    TEXT NOT NULL DEFAULT ''
);

CREATE TABLE Likes
(
    Id         INTEGER PRIMARY KEY,
    FromUserId INTEGER NOT NULL,
    ToUserId   INTEGER NOT NULL,
    IsLike     INTEGER NOT NULL DEFAULT 1,
    CreatedAt  TEXT NOT NULL,
    FOREIGN KEY (FromUserId) REFERENCES Users (Id) ON DELETE CASCADE,
    FOREIGN KEY (ToUserId)   REFERENCES Users (Id) ON DELETE CASCADE,
    UNIQUE (FromUserId, ToUserId)
);

CREATE TABLE Messages
(
    Id         INTEGER PRIMARY KEY,
    SenderId   INTEGER NOT NULL,
    ReceiverId INTEGER NOT NULL,
    Text       TEXT NOT NULL,
    SentAt     TEXT NOT NULL,
    FOREIGN KEY (SenderId)   REFERENCES Users (Id) ON DELETE CASCADE,
    FOREIGN KEY (ReceiverId) REFERENCES Users (Id) ON DELETE CASCADE
);

CREATE TABLE ProfileHistory
(
    Id           INTEGER PRIMARY KEY,
    UserId       INTEGER NOT NULL,
    TargetUserId INTEGER NOT NULL,
    IsLike       INTEGER NOT NULL,
    CreatedAt    TEXT NOT NULL,
    FOREIGN KEY (UserId)       REFERENCES Users (Id) ON DELETE CASCADE,
    FOREIGN KEY (TargetUserId) REFERENCES Users (Id) ON DELETE CASCADE,
    UNIQUE (UserId, TargetUserId)
);
```

Индексы:

| Индекс | Зачем |
|---|---|
| `IX_Likes_ToUser (ToUserId, IsLike)` | Поиск входящих лайков и взаимностей. |
| `IX_Messages_Participants (SenderId, ReceiverId, SentAt)` | Быстрая выборка диалога в хронологическом порядке. |
| `IX_Users_CityAge (City, Age)` | Фильтрация кандидатов по городу и возрасту. |
| `IX_ProfileHistory_User (UserId, CreatedAt DESC)` | Лента истории просмотров. |

### 7.4 Особенности

- `Likes` имеет `UNIQUE(FromUserId, ToUserId)`, поэтому повторный лайк/пропуск — это **UPSERT**: `INSERT … ON CONFLICT DO UPDATE`.
- `ProfileHistory` тоже использует UPSERT: повторный просмотр обновляет тип действия и время.
- Каскадное удаление пользователя автоматически чистит его лайки, историю и сообщения.
- Время хранится в UTC ISO-8601 (`"O"`), отображается в локальном часовом поясе через `TimeFormatter`.
- `PhotoPath` относителен (`Avatars/user_1.png`), но `PhotoPathConverter` и `ProfileService` поддерживают и абсолютные пути.
- **Миграции без пересоздания БД:**
  - `EnsureLookingForColumn` проверяет `PRAGMA table_info(Users)` и при необходимости выполняет `ALTER TABLE Users ADD COLUMN LookingFor …`;
  - `MigrateHistory` под `PRAGMA user_version` однократно переносит старые лайки/пропуски в `ProfileHistory`, чтобы история не заполнялась повторно после сброса.

---

## 8. ER-диаграмма

```mermaid
erDiagram
    USERS ||--o{ LIKES : "отправляет"
    USERS ||--o{ LIKES : "получает"
    USERS ||--o{ MESSAGES : "пишет"
    USERS ||--o{ MESSAGES : "читает"
    USERS ||--o{ PROFILE_HISTORY : "просматривает"
    USERS ||--o{ PROFILE_HISTORY : "попадает в историю"

    USERS {
        INTEGER Id PK "AUTOINCREMENT через rowid"
        TEXT Email UK "уникальный логин"
        TEXT PasswordHash "PBKDF2-SHA256"
        TEXT Name "имя"
        INTEGER Age "18–99"
        TEXT Gender "Женщина / Мужчина / Другое"
        TEXT City "город"
        TEXT Interests "теги через запятую"
        TEXT Bio "описание"
        TEXT LookingFor "цель знакомства"
        TEXT PhotoPath "Avatars/..."
    }

    LIKES {
        INTEGER Id PK
        INTEGER FromUserId FK "кто оценил"
        INTEGER ToUserId FK "кого оценили"
        INTEGER IsLike "1 = лайк, 0 = пропуск"
        TEXT CreatedAt "ISO-8601 UTC"
    }

    MESSAGES {
        INTEGER Id PK
        INTEGER SenderId FK
        INTEGER ReceiverId FK
        TEXT Text
        TEXT SentAt "ISO-8601 UTC"
    }

    PROFILE_HISTORY {
        INTEGER Id PK
        INTEGER UserId FK "кто просмотрел"
        INTEGER TargetUserId FK "чья анкета"
        INTEGER IsLike "1 = лайк, 0 = пропуск"
        TEXT CreatedAt "ISO-8601 UTC"
    }
```

> В Mermaid пары связей `USERS → LIKES`, `USERS → MESSAGES` и `USERS → PROFILE_HISTORY` означают разные внешние ключевые роли (отправитель/получатель, владелец истории/цель). В SQL это шесть `FOREIGN KEY`.

---

## 9. Диаграмма вариантов использования

```mermaid
flowchart LR
    Guest(("Гость"))
    User(("Пользователь"))
    Scheduler(("Таймер<br/>1 секунда"))

    subgraph App["HeartLink"]
        direction TB
        Login([Войти по email и паролю])
        Register([Зарегистрировать анкету])
        Demo([Быстрый демо-вход])
        Browse([Просмотреть анкеты])
        Filter([Фильтровать по городу и возрасту])
        Compatibility([Увидеть совместимость])
        Like([Поставить лайк])
        Pass([Пропустить анкету])
        Match([Получить уведомление «Это взаимно!»])
        Chats([Открыть список взаимных симпатий])
        Send([Отправить сообщение])
        AutoReply([Получить автоответ])
        Edit([Редактировать профиль])
        Photo([Загрузить фото])
        Logout([Выйти из аккаунта])
        ResetHistory([Сбросить историю просмотров])
        Stats([Открыть симпатии и статистику])
        ReturnSkipped([Вернуть пропущенную анкету])
        SetGoal([Выбрать цель знакомства])
    end

    Guest --> Login
    Guest --> Register
    Guest --> Demo
    User --> Browse
    Browse -.-> Filter
    Browse -.-> Compatibility
    Browse --> Like
    Browse --> Pass
    Like -.->|"ответная симпатия или 75%"| Match
    User --> Chats
    Chats --> Send
    Scheduler -->|"через 1 с"| AutoReply
    Send -.-> AutoReply
    User --> Edit
    Edit --> Photo
    User --> Logout
    Browse --> ResetHistory
    User --> Stats
    Stats --> ResetHistory
    Stats --> ReturnSkipped
    ReturnSkipped -.-> Browse
    Register --> SetGoal
    Edit --> SetGoal
```

---

## 10. Диаграмма классов

```mermaid
classDiagram
    direction LR

    class User {
        +int Id
        +string Email
        +string PasswordHash
        +string Name
        +int Age
        +string Gender
        +string City
        +string Interests
        +string Bio
        +string LookingFor
        +string PhotoPath
        +InterestsList
        +Initials
    }

    class Like {
        +int Id
        +int FromUserId
        +int ToUserId
        +bool IsLike
        +DateTime CreatedAt
    }

    class Message {
        +int Id
        +int SenderId
        +int ReceiverId
        +string Text
        +DateTime SentAt
    }

    class ChatPartner {
        +User User
        +Message LastMessage
    }

    class ProfileHistoryEntry {
        +int Id
        +int UserId
        +int TargetUserId
        +bool IsLike
        +DateTime CreatedAt
        +User TargetUser
    }

    class UserStatistics {
        +int LikesGiven
        +int MutualMatches
        +int MessagesCount
        +int SkippedCount
    }

    class DatabaseService {
        +string BaseDirectory
        +string DatabasePath
        +string AvatarsDirectory
        +string ConnectionString
        +OpenConnection()
        +EnsureSchema()
    }

    class UserRepository {
        +Count()
        +GetByEmail(email)
        +GetById(id)
        +Insert(user)
        +Update(user)
        +EmailExists(email, exceptUserId)
        +GetCandidates(currentUserId, city, minAge, maxAge)
        +GetCities()
    }

    class LikeRepository {
        +Save(fromUserId, toUserId, isLike)
        +Remove(fromUserId, toUserId)
        +HasPositiveLike(fromUserId, toUserId)
        +IsMutual(firstUserId, secondUserId)
        +CountGivenLikes(userId)
        +CountMutualMatches(userId)
        +GetMutualUsers(currentUserId)
    }

    class ProfileHistoryRepository {
        +Save(userId, targetUserId, isLike)
        +Delete(userId, targetUserId)
        +Clear(userId)
        +CountSkipped(userId)
        +GetEntries(userId)
    }

    class MessageRepository {
        +Insert(message)
        +GetConversation(firstUserId, secondUserId)
        +GetLastMessage(firstUserId, secondUserId)
        +CountForUser(userId)
    }

    class AuthService {
        +string DemoEmail
        +string DemoPassword
        +User CurrentUser
        +Login(email, password) AuthResult
        +Register(...) AuthResult
        +DemoLogin() AuthResult
        +Logout()
    }

    class MatchService {
        +GetCandidates(currentUser, city, minAge, maxAge)
        +GetCities()
        +Pass(currentUser, candidate)
        +Like(currentUser, candidate) MatchResult
        +CalculateCompatibility(first, second) int
        +GetSharedInterests(first, second)
    }

    class ChatService {
        +GetChats(currentUserId)
        +GetConversation(currentUserId, partnerId)
        +SendMessage(senderId, receiverId, text) Message
        +CreateAutoReply(currentUser, partner, incomingText) Message
    }

    class ProfileHistoryService {
        +GetHistory(userId)
        +Reset(userId) int
        +ReturnToSearch(userId, targetUserId)
        +GetStatistics(userId) UserStatistics
    }

    class ProfileService {
        +IsEmailTaken(email, userId) bool
        +Save(user)
        +SavePhoto(user, sourcePath)
    }

    class AvatarService {
        +CreateAvatar(user) string
        +RenderAvatar(fullPath, name, seed)
    }

    class AppServices {
        +DatabaseService Database
        +UserRepository Users
        +LikeRepository Likes
        +MessageRepository Messages
        +ProfileHistoryRepository HistoryRepository
        +AvatarService Avatars
        +AuthService Auth
        +MatchService Matches
        +ChatService Chats
        +ProfileHistoryService History
        +ProfileService Profiles
        +IFileDialogService FileDialogs
    }

    class ObservableObject {
        #SetProperty(property, value, propertyName) bool
        #OnPropertyChanged(propertyName)
    }

    class RelayCommand {
        +Execute(parameter)
        +CanExecute(parameter) bool
        +event CanExecuteChanged
    }

    class LoginViewModel {
        +string Email
        +string Password
        +bool IsRegisterMode
        +ICommand SubmitCommand
        +ICommand DemoLoginCommand
        +event LoginSucceeded
    }

    class MainViewModel {
        +User CurrentUser
        +DiscoverViewModel Discover
        +ChatsViewModel Chats
        +StatsViewModel Stats
        +ProfileViewModel Profile
        +ICommand LogoutCommand
        +event LogoutRequested
    }

    class DiscoverViewModel {
        +User CurrentCandidate
        +int Compatibility
        +string CompatibilityText
        +int RemainingCount
        +string RemainingText
        +ICommand LikeCommand
        +ICommand SkipCommand
        +ICommand ResetHistoryCommand
        +event MatchHappened
        +event HistoryChanged
        +Reload()
    }

    class ChatsViewModel {
        +ObservableCollection Chats
        +ObservableCollection Messages
        +ChatItemViewModel SelectedChat
        +bool IsTyping
        +ICommand SendCommand
        +Reload()
    }

    class StatsViewModel {
        +ObservableCollection History
        +int LikesGiven
        +int MutualMatches
        +int MessagesCount
        +int SkippedCount
        +ICommand ResetHistoryCommand
        +event HistoryChanged
        +Reload()
    }

    class HistoryItemViewModel {
        +User TargetUser
        +bool IsLike
        +bool CanReturn
        +string ActionText
        +string CreatedAtText
        +ICommand ReturnCommand
    }

    class ProfileViewModel {
        +string Name
        +string Email
        +string City
        +string Interests
        +string Bio
        +ICommand SaveCommand
        +ICommand UploadPhotoCommand
        +event ProfileSaved
        +event LogoutRequested
    }

    ObservableObject <|-- LoginViewModel
    ObservableObject <|-- MainViewModel
    ObservableObject <|-- DiscoverViewModel
    ObservableObject <|-- ChatsViewModel
    ObservableObject <|-- StatsViewModel
    ObservableObject <|-- HistoryItemViewModel
    ObservableObject <|-- ProfileViewModel
    RelayCommand ..|> ICommand

    AppServices *-- DatabaseService
    AppServices *-- UserRepository
    AppServices *-- LikeRepository
    AppServices *-- MessageRepository
    AppServices *-- ProfileHistoryRepository
    AppServices *-- AvatarService
    AppServices *-- AuthService
    AppServices *-- MatchService
    AppServices *-- ChatService
    AppServices *-- ProfileHistoryService
    AppServices *-- ProfileService

    AuthService --> UserRepository
    AuthService --> LikeRepository
    AuthService --> MessageRepository
    AuthService --> ProfileHistoryRepository
    AuthService --> AvatarService
    MatchService --> UserRepository
    MatchService --> LikeRepository
    MatchService --> ProfileHistoryRepository
    ChatService --> LikeRepository
    ChatService --> MessageRepository
    ProfileHistoryService --> ProfileHistoryRepository
    ProfileHistoryService --> LikeRepository
    ProfileHistoryService --> MessageRepository
    ProfileService --> UserRepository
    ProfileService --> DatabaseService
    AvatarService --> DatabaseService

    UserRepository --> DatabaseService
    LikeRepository --> DatabaseService
    MessageRepository --> DatabaseService
    ProfileHistoryRepository --> DatabaseService
    UserRepository ..> User
    LikeRepository ..> Like
    MessageRepository ..> Message
    MessageRepository ..> ChatPartner
    ProfileHistoryRepository ..> ProfileHistoryEntry
    ProfileHistoryService ..> UserStatistics

    MainViewModel *-- DiscoverViewModel
    MainViewModel *-- ChatsViewModel
    MainViewModel *-- StatsViewModel
    MainViewModel *-- ProfileViewModel
    DiscoverViewModel ..> MatchService
    DiscoverViewModel ..> ProfileHistoryService
    DiscoverViewModel ..> User
    ChatsViewModel ..> ChatService
    ChatsViewModel *-- ChatItemViewModel
    ChatsViewModel *-- MessageViewModel
    StatsViewModel ..> ProfileHistoryService
    StatsViewModel *-- HistoryItemViewModel
    ProfileViewModel ..> ProfileService
```

---

## 11. Сценарии (sequence-диаграммы)

### 11.1 Вход и демо-вход

```mermaid
sequenceDiagram
    autonumber
    actor U as Пользователь
    participant W as LoginWindow
    participant VM as LoginViewModel
    participant A as AuthService
    participant R as UserRepository
    participant H as PasswordHasher
    participant M as MainWindow

    U->>W: email + пароль
    W->>VM: свойства Email / Password
    U->>W: кнопка «Войти» / демо-вход
    W->>VM: SubmitCommand / DemoLoginCommand
    VM->>A: Login(email, password) / DemoLogin()
    A->>R: GetByEmail(email)
    R-->>A: User?
    A->>H: Verify(password, PasswordHash)
    H-->>A: true / false
    alt Успех
        A-->>VM: AuthResult.Ok(user)
        VM-->>W: LoginSucceeded(user)
        W->>M: new MainWindow(services, user)
        M->>M: Show + Navigate("discover")
        W->>W: Close()
    else Ошибка
        A-->>VM: AuthResult.Fail("Неверный email или пароль")
        VM-->>W: ErrorMessage (красная плашка)
    end
```

При демо-входе `AuthService` дополнительно:

1. Создаёт анкету «Алекс», если её нет.
2. Проверяет наличие файла аватарки и при необходимости перерисовывает его.
3. Вызывает `SeedDemoChats`: создаёт взаимные лайки с Анной и Софией, записи в истории и по три сообщения в каждом диалоге, если переписки ещё нет.

### 11.2 Лайк и взаимная симпатия

```mermaid
sequenceDiagram
    autonumber
    actor U as Пользователь
    participant P as DiscoverPage
    participant VM as DiscoverViewModel
    participant MS as MatchService
    participant LR as LikeRepository
    participant HR as ProfileHistoryRepository
    participant CB as ChatsViewModel

    U->>P: «Лайк»
    P->>VM: LikeCommand
    VM->>MS: Like(currentUser, candidate)
    MS->>LR: Save(current → candidate, IsLike = 1)
    MS->>HR: Save(current → candidate, IsLike = 1)
    MS->>LR: HasPositiveLike(candidate → current)
    alt Встречный лайк уже есть
        LR-->>MS: true
    else Случайная взаимность
        MS->>MS: Random.NextDouble() < 0.75
    end
    alt Взаимно
        MS->>LR: Save(candidate → current, IsLike = 1)
        MS-->>VM: MatchResult(IsMatch = true, candidate)
        VM->>VM: ShowNext()
        VM-->>P: MatchHappened(candidate)
        P->>P: анимация «Это взаимно! (It's a Match!)»
        VM-->>CB: через MainViewModel — Chats.Reload()
    else Не взаимно
        MS-->>VM: MatchResult(IsMatch = false)
        VM->>VM: ShowNext()
    end
```

### 11.3 Отправка сообщения и автоответ

```mermaid
sequenceDiagram
    autonumber
    actor U as Пользователь
    participant P as ChatsPage
    participant VM as ChatsViewModel
    participant CS as ChatService
    participant MR as MessageRepository

    U->>P: ввод текста + Enter
    P->>VM: SendCommand
    VM->>CS: SendMessage(currentUserId, partnerId, text)
    CS->>MR: Insert(Message, SentAt = UtcNow)
    MR-->>CS: Message c Id
    CS-->>VM: Message
    VM->>VM: Messages.Add(моё сообщение)
    VM->>VM: NewMessageText = ""
    VM->>VM: IsTyping = true
    Note over VM: await Task.Delay(1000)
    VM->>CS: CreateAutoReply(currentUser, partner, text)
    CS->>CS: BuildReply(...) по ключевым словам
    CS->>MR: Insert(ответ, SentAt = UtcNow)
    MR-->>CS: Message
    CS-->>VM: Message
    VM->>VM: Dispatcher.InvokeAsync → Messages.Add(ответ)
    VM->>VM: IsTyping = false
    P->>P: автопрокрутка вниз
```

Автоответ строится по приоритетам:

1. Приветствие → «Привет! Очень приятно 😊…»
2. «Как дела / как ты» → развёрнутый ответ о дне.
3. «Встреча / свидание / кофе / погулять» → согласие и предложение выбрать день.
4. «Люблю / нравится» → просьба рассказать подробнее.
5. Есть общие интересы → фраза с одним из них.
6. Вопросительный знак → «Интересный вопрос…».
7. Иначе — случайная нейтральная реплика.

### 11.4 Загрузка фото и сохранение профиля

```mermaid
sequenceDiagram
    autonumber
    actor U as Пользователь
    participant P as ProfilePage
    participant VM as ProfileViewModel
    participant FD as FileDialogService
    participant PS as ProfileService
    participant UR as UserRepository
    participant FS as Файловая система

    U->>P: «Загрузить фото»
    P->>VM: UploadPhotoCommand
    VM->>FD: PickImage()
    FD-->>VM: путь к файлу или null
    VM->>PS: SavePhoto(user, sourcePath)
    PS->>PS: проверить расширение (.jpg/.jpeg/.png/.bmp)
    PS->>FS: File.Copy → Avatars/profile_<id>_<timestamp>.<ext>
    PS->>UR: Update(user.PhotoPath)
    PS->>FS: удалить старое фото, если оно в Avatars
    VM->>VM: OnPropertyChanged(PhotoPath)
    VM-->>P: StatusMessage «Фото обновлено ✅»
```

Сохранение текстовых полей:

1. `ProfileViewModel.Save()` валидирует имя, возраст, email, город и уникальность email.
2. Обновляет объект `User` и вызывает `ProfileService.Save` → `UserRepository.Update`.
3. Публикует `ProfileSaved`; `MainViewModel` обновляет карточку пользователя в футере и пересчитывает совместимость текущего кандидата.

### 11.5 Сброс истории и возврат пропущенной анкеты

```mermaid
sequenceDiagram
    autonumber
    actor U as Пользователь
    participant SP as StatsPage
    participant SV as StatsViewModel
    participant HS as ProfileHistoryService
    participant HR as ProfileHistoryRepository
    participant LR as LikeRepository
    participant DV as DiscoverViewModel

    U->>SP: «Сбросить историю»
    SP->>SV: ResetHistoryCommand
    SV->>HS: Reset(userId)
    HS->>HR: Clear(userId)
    HR-->>HS: удалено N записей
    SV->>SV: Reload() — статистика и список
    SV-->>DV: HistoryChanged → Reload()
    DV->>DV: заново строит очередь кандидатов
    Note over HR,LR: Likes, взаимные симпатии и Messages не затрагиваются

    U->>SP: «Вернуть» у пропущенной анкеты
    SP->>SV: ReturnCommand(item)
    SV->>HS: ReturnToSearch(userId, targetUserId)
    HS->>HR: Delete(userId, targetUserId)
    HS->>LR: Remove(userId, targetUserId)
    SV->>SV: Reload()
    SV-->>DV: HistoryChanged → Reload()
    DV->>DV: анкета снова попадает в подборку
```

**Почему история вынесена в отдельную таблицу.** Если хранить историю только в `Likes`, то сброс истории удалил бы и взаимные лайки — исчезли бы мэтчи и чаты. `ProfileHistory` фиксирует сам факт просмотра, а `Likes` остаётся источником истины для взаимности. Сброс чистит только историю.

**Возврат пропущенной анкеты.** Удаляются обе записи: из `ProfileHistory` (чтобы анкета снова прошла фильтр «не показывать просмотренные») и из `Likes` (чтобы не осталось «пропуска», влияющего на статистику). Лайки не возвращаются: это разрушило бы существующий мэтч.

---

## 12. Ключевые алгоритмы

### 12.1 Совместимость

```text
A = множество интересов пользователя A (нижний регистр)
B = множество интересов пользователя B (нижний регистр)

если A пусто или B пусто:
    результат = 40

common     = |A ∩ B|
comparable = max(1, min(|A|, |B|))
результат  = clamp(40 + round(60 * common / comparable), 0, 100)
```

Свойства:

- Нет общих интересов → 40%.
- Полное совпадение меньшего набора → 100%.
- Совместимость симметрична.
- Дубликаты интересов удаляются, регистр не важен.

### 12.2 Кандидаты

SQL-запрос исключает:

- самого пользователя (`Id <> @currentUserId`);
- тех, чьи анкеты уже есть в истории просмотров — `Id NOT IN (SELECT TargetUserId FROM ProfileHistory WHERE UserId = @currentUserId)`;
- тех, кому пользователь уже поставил лайк — `Id NOT IN (SELECT ToUserId FROM Likes … AND IsLike = 1)`, чтобы повторный показ не разрушил мэтч;
- не подходящих по возрасту и городу.

Результат перемешивается `ORDER BY RANDOM()`, чтобы порядок анкет менялся. После сброса истории записи `ProfileHistory` удаляются, и пропущенные анкеты снова доступны; взаимные лайки при этом остаются, а уже лайкнутые профили не возвращаются в поиск.

### 12.3 Взаимность

```text
Like(A → B):
    UPSERT Likes(A → B, IsLike = 1)
    UPSERT ProfileHistory(A → B, IsLike = 1)
    if Likes(B → A, IsLike = 1) существует:
        match = true
    else:
        match = Random.NextDouble() < 0.75
    if match:
        UPSERT Likes(B → A, IsLike = 1)
```

Вероятность 75% задана требованием; при повторном лайке уже существующая взаимность сохраняется. Пропуск аналогично пишет `IsLike = 0` в `Likes` и `ProfileHistory`.

### 12.4 Список чатов

`LikeRepository.GetMutualUsers` делает два `INNER JOIN` на `Likes`:

- исходящий лайк текущего пользователя к партнёру;
- входящий лайк партнёра к текущему пользователю.

Оба должны иметь `IsLike = 1`. `ChatService` дополняет каждого партнёра последним сообщением и сортирует чаты по времени сообщения (новые сверху), затем по имени.

### 12.5 Аватарки

`AvatarService.RenderAvatar`:

1. Выбирает палитру по `seed % 8`.
2. Рисует градиентный фон 512×512.
3. Добавляет три полупрозрачных круга и кольцо.
4. Вычисляет инициалы (1–2 символа).
5. Рисует тень и белый текст по центру.
6. Кодирует в PNG через `PngBitmapEncoder` в `Avatars/`.

Всё выполняется офлайн, файлы всегда доступны локально.

### 12.6 История и статистика

**История.** `ProfileHistoryRepository.GetEntries` делает `INNER JOIN Users` и возвращает записи вместе с анкетой, сортируя по `CreatedAt DESC, Id DESC`. Каждая запись — лайк или пропуск; `HistoryItemViewModel` решает, показывать ли кнопку «Вернуть» (`CanReturn = !IsLike`).

**Счётчики.** Все значения считаются SQL-агрегатами, без загрузки полных списков:

| Метрика | SQL |
|---|---|
| Лайки | `COUNT(*) FROM Likes WHERE FromUserId = @id AND IsLike = 1` |
| Мэтчи | `COUNT(*) FROM Likes outgoing JOIN Likes incoming ON … WHERE outgoing.FromUserId = @id AND outgoing.IsLike = 1 AND incoming.IsLike = 1` |
| Сообщения | `COUNT(*) FROM Messages WHERE SenderId = @id OR ReceiverId = @id` |
| Пропуски | `COUNT(*) FROM ProfileHistory WHERE UserId = @id AND IsLike = 0` |

**Сброс.** `Clear` удаляет строки только из `ProfileHistory`. `MainViewModel` подписан на `Discover.HistoryChanged` и `Stats.HistoryChanged`, поэтому после сброса или возврата анкеты статистика и очередь кандидатов обновляются согласованно.

---

## 13. Потоки и асинхронность

- UI работает в одном STA-потоке WPF.
- `ChatsViewModel.Send` синхронно пишет сообщение в БД, затем запускает `SimulateReplyAsync` без ожидания (`_ = …`), чтобы не блокировать интерфейс.
- `await Task.Delay(1s)` не блокирует UI-поток.
- Возврат в UI-поток выполняется через `Application.Current.Dispatcher.InvokeAsync`, после чего безопасно обновляются `ObservableCollection` и `IsTyping`.
- Если пользователь переключился на другой чат, ответ всё равно сохраняется в БД, но в `Messages` добавляется только при совпадении выбранного чата (`ReferenceEquals(SelectedChat, chat)`).
- Ошибки в фоновой задаче перехватываются, индикатор «печатает» сбрасывается.

---

## 14. Обработка ошибок

| Уровень | Поведение |
|---|---|
| Валидация форм | Возвращает понятное сообщение в `ErrorMessage`, без исключений. |
| Ошибки БД при старте | `App.OnStartup` показывает `MessageBox` и завершает приложение с кодом 1. |
| Необработанные исключения UI | `DispatcherUnhandledException` показывает предупреждение и помечает событие обработанным. |
| Отправка сообщения | `try/catch`, текст возвращается в поле ввода, показывается `MessageBox`. |
| Сохранение профиля/фото | `try/catch`, сообщение выводится в `ErrorMessage`. |
| Ошибки авторизации | `AuthResult.Fail`, текст показывается в форме. |
| Ошибки фонового автоответа | Подавляются; сбрасывается индикатор набора. |

---

## 15. Безопасность

### Что сделано

- **PBKDF2-SHA256**, 100 000 итераций, соль 16 байт, ключ 32 байта.
- Формат хранения: `PBKDF2$100000$<salt-base64>$<hash-base64>`.
- Сравнение хешей — `CryptographicOperations.FixedTimeEquals` (защита от timing-атак).
- Все SQL-запросы параметризованы.
- Валидация email через `System.Net.Mail.MailAddress.TryCreate`.
- Проверка уникальности email без учёта регистра (`COLLATE NOCASE`).
- Загружаются только файлы `.jpg`, `.jpeg`, `.png`, `.bmp`.
- Нет сетевых вызовов и телеметрии.

### Что важно понимать

- `dating.db` **не шифруется**. Любой, у кого есть доступ к файлу, может прочитать анкеты и переписку. Для учебного локального приложения это допустимо.
- Пароли не хранятся в открытом виде, но сам файл БД стоит беречь.
- Демо-пароль `demo123` публично известен — это тестовый аккаунт.
- Приложение не претендует на роль продакшн-сервиса знакомств.

---

## 16. Оформление и ресурсы WPF

`App.xaml` содержит:

- `<ui:ThemesDictionary Theme="Dark" />` и `<ui:ControlsDictionary />` — тёмная тема WPF-UI.
- Палитру: `BrandPinkBrush`, `BrandGradientBrush`, `BrandGradientHorizontalBrush`, `SurfaceBrush`, `SurfaceStrongBrush`, `StrokeBrush`, `TextPrimaryBrush`, `TextSecondaryBrush`, `TextMutedBrush`, `DangerBrush`, `SuccessBrush`.
- Стили: `PageTitleStyle`, `PageSubtitleStyle`, `SectionLabelStyle`, `MutedTextStyle`, `SurfaceCardStyle`, `SoftCardStyle`, `ChipStyle`, `DividerStyle`, `AppFont`.
- Конвертеры: `PhotoConverter`, `BoolToVisibility`, `InverseBoolToVisibility`, `StringToVisibility`, `NullToVisibility`, `BoolToAlignment`, `InterestBrush`.

В `App.xaml.cs`:

```csharp
ApplicationThemeManager.Apply(ApplicationTheme.Dark, WindowBackdropType.Mica, true);
ApplicationAccentColorManager.Apply(
    Color.FromRgb(0xFF, 0x4E, 0x8C),
    ApplicationTheme.Dark,
    systemGlassColor: false,
    systemAccentColor: false);
```

Окна наследуются от `FluentWindow`, используют `ExtendsContentIntoTitleBar="True"` и `TitleBar`. Основная навигация — `NavigationView` с `PaneDisplayMode="Left"`.

---

## 17. Сборка, запуск и сброс данных

### Требования

- Windows 10/11;
- .NET SDK 11.0.100 или новее;
- интернет нужен только для первого восстановления NuGet-пакетов.

### Команды

```powershell
dotnet restore
dotnet build
dotnet run
```

Готовый файл:

```text
bin\Debug\net11.0-windows\DatingApp.exe
```

### Проверенный результат сборки

```text
Сборка успешно завершена.
Предупреждений: 0
Ошибок: 0
```

### Сброс демо-данных

1. Закрыть приложение.
2. Удалить рядом с `.exe`:
   - `dating.db`
   - `dating.db-wal`
   - `dating.db-shm`
   - папку `Avatars`
3. Запустить приложение снова — схема, 8 анкет и аватарки создадутся автоматически.

### Публикация

```powershell
dotnet publish -c Release -r win-x64 --self-contained false
```

Для self-contained сборки:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true
```

---

## 18. Расширение приложения

| Задача | Куда добавлять |
|---|---|
| Новый экран | `Views/Pages/NewPage.xaml`, пункт `NavigationViewItem`, ветка в `AppPageProvider`, VM в `MainViewModel`. |
| Новый сервис | Класс в `Services/`, свойство в `AppServices`, передача через конструктор VM. |
| Новая таблица | SQL в `DatabaseService.EnsureSchema`, репозиторий в `Data/`, модель в `Models/`. |
| Реальные сообщения | Заменить `ChatService.CreateAutoReply` на SignalR/WebSocket-клиент; `ChatsViewModel` уже асинхронный. |
| Хеширование паролей новее | Увеличить итерации в `PasswordHasher`; формат хранения уже содержит число итераций. |
| Шифрование БД | SQLCipher или шифрование полей на уровне приложения. |
| Тесты | Добавить `DatingApp.Tests` с xUnit; `IFileDialogService` уже позволяет подменить диалог. |
| DI-контейнер | Заменить `AppServices` на Microsoft.Extensions.DependencyInjection. |
| Локализация | Вынести строки в `.resx`; сейчас текст на русском захардкожен. |

---

## 19. Ограничения

1. **Нет реального собеседника.** Автоответы генерируются локально по ключевым словам.
2. **Один пользователь за сеанс.** Нет сервера и синхронизации между устройствами.
3. **Нет шифрования БД.** Это учебный проект.
4. **Минимальные миграции.** Схема создаётся через `CREATE TABLE IF NOT EXISTS`; для новых колонок и истории добавлены точечные миграции (`ALTER TABLE`, `PRAGMA user_version`). При существенном изменении структуры старую БД всё же проще удалить.
5. **Нет транзакций в инициализации.** При аварийном завершении во время первого запуска возможна частично заполненная база; лечится сбросом файла.
6. **Один общий хеш для 8 стартовых анкет.** Пароль у всех `demo123`; хеш переиспользуется для скорости заполнения.
7. **Ограниченный набор автоответов.** Правила детерминированы, но не претендуют на «искусственный интеллект».
8. **Нет пагинации.** Все анкеты и сообщения загружаются целиком; для 8 профилей это оптимально.
9. **Нет тестового проекта.** Проверка выполнялась сборкой и сценариями вручную.
10. **Дизайн не адаптирован под маленькие экраны.** Минимальный размер окна — 1020×660.

---

## Приложение: карта файлов и ответственности

| Файл | Слой | Ключевая ответственность |
|---|---|---|
| `App.xaml(.cs)` | Composition root | Тема, ресурсы, запуск, глобальные ошибки |
| `Models/*.cs` | Domain | Данные, включая историю и статистику |
| `Data/DatabaseService.cs` | Infrastructure | Пути, соединение, схема, миграции |
| `Data/DatabaseInitializer.cs` | Infrastructure | Seed 8 анкет |
| `Data/*Repository.cs` | Infrastructure | SQL-запросы, включая историю |
| `Data/DataMapping.cs` | Infrastructure | Маппинг строк |
| `Services/AuthService.cs` | Application | Вход/регистрация/демо |
| `Services/MatchService.cs` | Application | Кандидаты, совместимость, лайки |
| `Services/ChatService.cs` | Application | Чаты и автоответы |
| `Services/ProfileHistoryService.cs` | Application | Сброс истории и статистика |
| `Services/ProfileService.cs` | Application | Профиль и фото |
| `Services/AvatarService.cs` | Application | Генерация PNG |
| `Services/AppServices.cs` | Composition root | Сборка зависимостей |
| `ViewModels/*.cs` | Presentation logic | Состояние экранов и команды |
| `Views/LoginWindow.xaml(.cs)` | Presentation | Вход и регистрация |
| `Views/MainWindow.xaml(.cs)` | Presentation | Навигация и выход |
| `Views/Pages/DiscoverPage.xaml(.cs)` | Presentation | Карточка, фильтры, матч-оверлей |
| `Views/Pages/ChatsPage.xaml(.cs)` | Presentation | Список чатов и переписка |
| `Views/Pages/StatsPage.xaml(.cs)` | Presentation | Статистика и история |
| `Views/Pages/ProfilePage.xaml(.cs)` | Presentation | Профиль и фото |
| `Views/AppPageProvider.cs` | Presentation | Фабрика страниц |
| `Converters/*.cs` | Presentation | Преобразование значений для XAML |
| `Helpers/PasswordHasher.cs` | Security | PBKDF2 |
| `Helpers/TimeFormatter.cs` | Presentation helper | UTC → локальное время |

---

**Итог:** HeartLink разделён на независимые слои с однонаправленными зависимостями. MVVM отвечает за состояние и команды, сервисы — за прикладные сценарии, репозитории — за SQLite. Такой каркас позволяет заменить локальные автоответы на реальный чат, добавить DI, тесты или шифрование без переписывания интерфейса.
