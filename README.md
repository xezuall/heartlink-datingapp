# 💖 HeartLink — WPF-приложение для знакомств

**HeartLink** — локальное настольное приложение для знакомств на **C# / .NET 11 / WPF**, построенное по архитектуре **MVVM** с современным тёмным интерфейсом **WPF-UI (Fluent Design)** и локальной базой данных **SQLite**.

Приложение не требует интернета: база `dating.db`, аватарки и пользовательские фотографии создаются и хранятся рядом с исполняемым файлом. При первом запуске база автоматически наполняется восемью реалистичными анкетами.

---

## Содержание

1. [Возможности](#возможности)
2. [Технологии](#технологии)
3. [Быстрый старт](#быстрый-старт)
4. [Демо-доступ](#демо-доступ)
5. [Структура проекта](#структура-проекта)
6. [Архитектура](#архитектура)
7. [База данных и ER-диаграмма](#база-данных-и-er-диаграмма)
8. [UML: варианты использования](#uml-варианты-использования)
9. [UML: диаграмма классов](#uml-диаграмма-классов)
10. [Логика функций](#логика-функций)
11. [Проверка и сборка](#проверка-и-сборка)
12. [Документация](#документация)

---

## Возможности

### Авторизация и регистрация
- Вход по **Email + пароль**.
- Регистрация новой анкеты: имя, возраст, пол, город, цель знакомства, интересы, описание.
- Пароли хранятся в виде **PBKDF2-SHA256** хеша с индивидуальной солью (100 000 итераций), а не в открытом виде.
- Крупная кнопка **«⚡ Быстрый демо-вход (для проверки)»** — вход в готовую анкету за один клик.

### Вкладка «Поиск анкет» (Tinder-style)
- Фильтры по **городу** и **диапазону возраста**.
- Крупная карточка кандидата с **аватаром 140×140** в градиентном кольце и зелёным индикатором **«Онлайн»**.
- В карточке: фото, имя, возраст, город, **цель знакомства**, «О себе», цветные бейджи интересов.
- Счётчик **«Осталось анкет: N»** в шапке — всегда видно, сколько профилей осталось в текущей подборке.
- Автоматический расчёт **«Совместимость: XX%»** по общим интересам.
- Кнопки **«❌ Пропустить»** и **«❤️ Лайк»**.
- При лайке с вероятностью **75%** срабатывает анимация-уведомление **«Это взаимно! (It's a Match!)»**, а в SQLite сохраняется ответный лайк.
- Кнопка **«Сбросить историю»** очищает историю просмотров и возвращает пропущенные анкеты в подборку; лайкнутые профили остаются в симпатиях и не появляются повторно.
- Демо-аккаунт уже имеет две взаимные симпатии с готовой перепиской.

### Вкладка «Симпатии и статистика»
- Четыре сводные карточки: **лайков поставлено**, **взаимных мэтчей**, **сообщений в диалогах**, **анкет пропущено**.
- Полная **история просмотров**: кто был лайкнут или пропущен, когда и в каком городе.
- Кнопка **«Вернуть»** у пропущенной анкеты — профиль снова появляется в поиске (лайк из истории вернуть нельзя, чтобы не разрушать мэтч).
- Кнопка **«Сбросить историю»** очищает историю просмотров; лайки, взаимные симпатии и сообщения сохраняются.
- Пустое состояние с подсказкой, что делать дальше.

### Вкладка «Чаты и симпатии»
- Слева — список взаимных симпатий с аватарками и последним сообщением.
- Справа — переписка в виде пузырей: свои справа с градиентным акцентом, чужие слева.
- У каждого сообщения отображается время отправки.
- После отправки сообщения собеседник через **1 секунду** присылает живой автоответ, который сохраняется в SQLite.
- Индикатор «печатает…», автопрокрутка переписки.

### Вкладка «Моя анкета»
- Просмотр и редактирование имени, Email, возраста, пола, города, **цели знакомства**, интересов и описания.
- Загрузка собственного фото через **OpenFileDialog** (JPG / PNG / BMP).
- Мгновенное сохранение изменений в SQLite и обновление данных в интерфейсе.
- Кнопка **«Выйти из аккаунта»**.

### Оформление
- `FluentWindow` с тёмной темой WPF-UI и Mica-фоном.
- `NavigationView` с боковой навигацией и карточкой пользователя.
- Закруглённые карточки, градиентные акценты, плавные кнопки, аккуратные отступы.
- Анимация появления уведомления о взаимной симпатии.
- Полностью офлайн: ни одной внешней картинки или сетевой зависимости.

---

## Технологии

| Компонент | Версия / описание |
|---|---|
| Язык | C# 14 |
| Платформа | .NET 11 (`net11.0-windows`) |
| UI | WPF + **WPF-UI 4.3.0** |
| База данных | **SQLite** через `Microsoft.Data.Sqlite 11.0.0` |
| Архитектура | MVVM, repositories, services, composition root |
| Хранение паролей | PBKDF2-SHA256, 100 000 итераций |
| Аватарки | Программная отрисовка WPF `DrawingVisual` → PNG |

---

## Быстрый старт

### Требования
- Windows 10 / 11.
- [.NET SDK 11](https://dotnet.microsoft.com/) или новее.
- Visual Studio 2022+ / JetBrains Rider (опционально).

### Сборка и запуск

```powershell
# 1. Перейти в папку проекта
cd "путь\к\проекту"

# 2. Восстановить пакеты
dotnet restore

# 3. Собрать проект
dotnet build

# 4. Запустить приложение
dotnet run
```

Либо запустить готовый файл:

```text
bin\Debug\net11.0-windows\DatingApp.exe
```

### Где лежат данные

При первом запуске рядом с `.exe` автоматически создаются:

```text
DatingApp.exe
dating.db          ← база SQLite
dating.db-wal      ← журнал WAL (создаётся SQLite)
dating.db-shm      ← разделяемая память SQLite
Avatars\           ← сгенерированные аватарки и загруженные фото
    user_1.png
    ...
    user_9.png
```

Для `dotnet run` это папка `bin/Debug/net11.0-windows/`, для опубликованного приложения — папка рядом с `DatingApp.exe`.

> **Сброс демо-данных:** закройте приложение, удалите `dating.db*` и папку `Avatars` рядом с `.exe`. При следующем запуске база и восемь анкет будут созданы заново.

---

## Демо-доступ

На экране входа нажмите **«⚡ Быстрый демо-вход (для проверки)»**.

| Поле | Значение |
|---|---|
| Email | `demo@heartlink.app` |
| Пароль | `demo123` |
| Имя | Алекс, 24 года, Москва |

Все восемь тестовых анкет также создаются с паролем `demo123`:

| # | Имя | Возраст | Город | Цель | Интересы |
|---|---|---|---|---|---|
| 1 | Анна | 24 | Москва | Серьёзные отношения | Фотография, Путешествия, Кофе, Искусство |
| 2 | София | 22 | Санкт-Петербург | Общение | Музыка, Книги, Йога, Вино |
| 3 | Мария | 26 | Казань | Серьёзные отношения | Кулинария, Танцы, Кино, Собаки |
| 4 | Екатерина | 28 | Екатеринбург | Серьёзные отношения | Спорт, Путешествия, Горные лыжи, Фотография |
| 5 | Дмитрий | 25 | Москва | Дружба | Программирование, Настольные игры, Гитара, Спорт |
| 6 | Артём | 27 | Новосибирск | Общение | Велосипед, Кино, Путешествия, Кофе |
| 7 | Илья | 21 | Санкт-Петербург | Дружба | Музыка, Искусство, Книги, Театр |
| 8 | Никита | 23 | Казань | Серьёзные отношения | Спорт, Кулинария, Автомобили, Кино |

---

## Структура проекта

```text
Проект по умолчанию/
├── DatingApp.csproj              # WinExe, UseWPF, пакеты NuGet
├── App.xaml                      # тёмная тема, палитра, стили, конвертеры
├── App.xaml.cs                   # composition root, запуск LoginWindow
├── README.md
├── ARCHITECTURE.md
│
├── Models/
│   ├── User.cs                   # анкета + цель знакомства
│   ├── Like.cs                   # лайк / пропуск
│   ├── Message.cs                # сообщение
│   ├── ChatPartner.cs            # собеседник + последнее сообщение
│   ├── ProfileHistoryEntry.cs    # запись истории просмотров
│   └── UserStatistics.cs         # сводная статистика
│
├── Data/
│   ├── DatabaseService.cs        # путь к БД, подключение, схема, миграции
│   ├── DatabaseInitializer.cs    # первичное заполнение 8 анкет
│   ├── DataMapping.cs            # маппинг SQLite → модели
│   ├── UserRepository.cs         # CRUD анкет, поиск кандидатов
│   ├── LikeRepository.cs         # лайки и взаимные симпатии
│   ├── ProfileHistoryRepository.cs # история просмотров
│   └── MessageRepository.cs      # переписка
│
├── Services/
│   ├── AppServices.cs            # composition root
│   ├── AuthService.cs            # вход, регистрация, демо-вход
│   ├── MatchService.cs           # поиск, совместимость, лайки
│   ├── ChatService.cs            # чаты и генерация автоответов
│   ├── ProfileHistoryService.cs  # сброс истории и статистика
│   ├── ProfileService.cs         # профиль, фото и OpenFileDialog
│   └── AvatarService.cs          # генерация PNG-аватарок
│
├── ViewModels/
│   ├── ObservableObject.cs       # INotifyPropertyChanged
│   ├── RelayCommand.cs           # ICommand
│   ├── LoginViewModel.cs
│   ├── MainViewModel.cs
│   ├── DiscoverViewModel.cs
│   ├── ChatsViewModel.cs
│   ├── ChatItemViewModel.cs
│   ├── StatsViewModel.cs         # статистика и история
│   ├── HistoryItemViewModel.cs   # строка истории
│   └── ProfileViewModel.cs
│
├── Views/
│   ├── LoginWindow.xaml(.cs)     # экран входа / регистрации
│   ├── MainWindow.xaml(.cs)      # FluentWindow + NavigationView
│   ├── AppPageProvider.cs        # страницы для NavigationView
│   └── Pages/
│       ├── DiscoverPage.xaml(.cs)
│       ├── ChatsPage.xaml(.cs)
│       ├── StatsPage.xaml(.cs)
│       └── ProfilePage.xaml(.cs)
│
├── Converters/                   # конвертеры путей, видимости, цветов
├── Helpers/                      # PBKDF2, форматирование времени
└── bin/                          # dating.db, Avatars создаются здесь
```

---

## Архитектура

Подробное описание — в **[ARCHITECTURE.md](ARCHITECTURE.md)**.

Кратко:

```mermaid
flowchart TB
    subgraph Presentation["Presentation · WPF"]
        Views["Views / Pages / Windows"]
        VMs["ViewModels"]
    end

    subgraph Application["Application"]
        Auth["AuthService"]
        Match["MatchService"]
        Chat["ChatService"]
        History["ProfileHistoryService"]
        Profile["ProfileService"]
        Avatar["AvatarService"]
    end

    subgraph DataLayer["Data"]
        Repos["UserRepository / LikeRepository / MessageRepository / ProfileHistoryRepository"]
        Db["DatabaseService · SQLite"]
        Init["DatabaseInitializer"]
    end

    Views -->|"Bindings / Commands"| VMs
    VMs --> Application
    Application --> Repos
    Repos --> Db
    Init --> Db
    Init --> Avatar
```

- **Views** не содержат бизнес-логики: только XAML, привязки и небольшие UI-обработчики (анимация, автоскролл, пароли).
- **ViewModels** реализуют `INotifyPropertyChanged`, команды и сценарии экранов.
- **Services** инкапсулируют прикладные сценарии: авторизацию, матчинг, чаты, историю и статистику, профиль, аватарки.
- **Data** работает с SQLite через параметризованные запросы; соединение открывается на операцию.
- **AppServices** — единая точка сборки зависимостей; создаётся один раз в `App.OnStartup`.

---

## База данных и ER-диаграмма

Файл БД: `dating.db` рядом с исполняемым файлом.  
Режим журнала: **WAL**, внешние ключи включены.

### Таблица `Users`

| Колонка | Тип | Ограничения | Назначение |
|---|---|---|---|
| `Id` | INTEGER | PRIMARY KEY | Идентификатор |
| `Email` | TEXT | NOT NULL, UNIQUE | Логин |
| `PasswordHash` | TEXT | NOT NULL | PBKDF2-хеш |
| `Name` | TEXT | NOT NULL | Имя |
| `Age` | INTEGER | NOT NULL | Возраст |
| `Gender` | TEXT | NOT NULL | Пол |
| `City` | TEXT | NOT NULL | Город |
| `Interests` | TEXT | NOT NULL | Интересы через запятую |
| `Bio` | TEXT | NOT NULL | Описание |
| `LookingFor` | TEXT | NOT NULL, DEFAULT `'Серьёзные отношения'` | Цель знакомства |
| `PhotoPath` | TEXT | NOT NULL | Относительный путь к фото |

### Таблица `Likes`

| Колонка | Тип | Ограничения | Назначение |
|---|---|---|---|
| `Id` | INTEGER | PRIMARY KEY | Идентификатор |
| `FromUserId` | INTEGER | FK → Users.Id | Кто оценил |
| `ToUserId` | INTEGER | FK → Users.Id | Кого оценили |
| `IsLike` | INTEGER | NOT NULL | 1 — лайк, 0 — пропуск |
| `CreatedAt` | TEXT | NOT NULL | Время в ISO 8601 (UTC) |

Дополнительно: `UNIQUE(FromUserId, ToUserId)` — один пользователь оценивает другого один раз (повторный лайк обновляет запись).

### Таблица `Messages`

| Колонка | Тип | Ограничения | Назначение |
|---|---|---|---|
| `Id` | INTEGER | PRIMARY KEY | Идентификатор |
| `SenderId` | INTEGER | FK → Users.Id | Отправитель |
| `ReceiverId` | INTEGER | FK → Users.Id | Получатель |
| `Text` | TEXT | NOT NULL | Текст сообщения |
| `SentAt` | TEXT | NOT NULL | Время в ISO 8601 (UTC) |

### Таблица `ProfileHistory`

Отдельная история просмотров: благодаря ей сброс истории не удаляет лайки, взаимные симпатии и переписку.

| Колонка | Тип | Ограничения | Назначение |
|---|---|---|---|
| `Id` | INTEGER | PRIMARY KEY | Идентификатор |
| `UserId` | INTEGER | FK → Users.Id | Кто просмотрел |
| `TargetUserId` | INTEGER | FK → Users.Id | Чья анкета |
| `IsLike` | INTEGER | NOT NULL | 1 — лайк, 0 — пропуск |
| `CreatedAt` | TEXT | NOT NULL | Время действия (ISO 8601 UTC) |

Дополнительно: `UNIQUE(UserId, TargetUserId)` — повторный просмотр обновляет запись, а не дублирует её.

### ER-диаграмма

```mermaid
erDiagram
    USERS ||--o{ LIKES : "отправляет лайки"
    USERS ||--o{ LIKES : "получает лайки"
    USERS ||--o{ MESSAGES : "отправляет сообщения"
    USERS ||--o{ MESSAGES : "получает сообщения"
    USERS ||--o{ PROFILE_HISTORY : "просматривает анкеты"
    USERS ||--o{ PROFILE_HISTORY : "попадает в историю"

    USERS {
        INTEGER Id PK
        TEXT Email UK "уникальный логин"
        TEXT PasswordHash "PBKDF2-SHA256"
        TEXT Name
        INTEGER Age
        TEXT Gender
        TEXT City
        TEXT Interests "теги через запятую"
        TEXT Bio
        TEXT LookingFor "цель знакомства"
        TEXT PhotoPath "Avatars/..."
    }

    LIKES {
        INTEGER Id PK
        INTEGER FromUserId FK
        INTEGER ToUserId FK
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

Индексы:

- `IX_Likes_ToUser (ToUserId, IsLike)` — быстрый поиск входящих лайков.
- `IX_Messages_Participants (SenderId, ReceiverId, SentAt)` — выборка переписки.
- `IX_Users_CityAge (City, Age)` — фильтрация анкет.
- `IX_ProfileHistory_User (UserId, CreatedAt DESC)` — лента истории просмотров.

---

## UML: варианты использования

```mermaid
flowchart LR
    Guest((Гость))
    User((Пользователь))
    System((Система))

    subgraph HeartLink["HeartLink"]
        UC1([Вход по Email и паролю])
        UC2([Регистрация анкеты])
        UC3([Быстрый демо-вход])
        UC4([Просмотр и фильтрация анкет])
        UC5([Лайк / пропуск анкеты])
        UC6([Показ уведомления «Это взаимно!»])
        UC7([Просмотр списка симпатий])
        UC8([Отправка сообщения])
        UC9([Автоответ собеседника])
        UC10([Редактирование своего профиля])
        UC11([Загрузка фотографии])
        UC12([Выход из аккаунта])
        UC13([Сброс истории просмотров])
        UC14([Просмотр симпатий и статистики])
        UC15([Возврат пропущенной анкеты])
        UC16([Выбор цели знакомства])
    end

    Guest --> UC1
    Guest --> UC2
    Guest --> UC3
    User --> UC4
    User --> UC5
    User --> UC7
    User --> UC8
    User --> UC10
    User --> UC11
    User --> UC12
    User --> UC13
    User --> UC14
    UC14 --> UC15
    UC2 --> UC16
    UC10 --> UC16

    UC5 -.->|"75% или ответная симпатия"| UC6
    UC8 -.->|"через 1 секунду"| UC9
    System --> UC6
    System --> UC9
```

---

## UML: диаграмма классов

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
        +IReadOnlyList~string~ InterestsList
        +string Initials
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

    class DatabaseService {
        +string DatabasePath
        +string AvatarsDirectory
        +OpenConnection() SqliteConnection
        +EnsureSchema()
    }

    class UserRepository {
        +GetByEmail(email) User
        +GetById(id) User
        +Insert(user) User
        +Update(user)
        +GetCandidates(currentUserId, city, minAge, maxAge)
        +GetCities()
    }

    class LikeRepository {
        +Save(fromUserId, toUserId, isLike)
        +Remove(fromUserId, toUserId)
        +HasPositiveLike(fromUserId, toUserId) bool
        +IsMutual(a, b) bool
        +CountGivenLikes(userId) int
        +CountMutualMatches(userId) int
        +GetMutualUsers(currentUserId)
    }

    class MessageRepository {
        +Insert(message) Message
        +GetConversation(a, b)
        +GetLastMessage(a, b) Message
        +CountForUser(userId) int
    }

    class ProfileHistoryRepository {
        +Save(userId, targetUserId, isLike)
        +Delete(userId, targetUserId)
        +Clear(userId) int
        +CountSkipped(userId) int
        +GetEntries(userId)
    }

    class AuthService {
        +User CurrentUser
        +Login(email, password) AuthResult
        +Register(...) AuthResult
        +DemoLogin() AuthResult
        +Logout()
    }

    class MatchService {
        +GetCandidates(user, city, minAge, maxAge)
        +Like(user, candidate) MatchResult
        +Pass(user, candidate)
        +CalculateCompatibility(a, b) int
    }

    class ChatService {
        +GetChats(currentUserId)
        +GetConversation(currentUserId, partnerId)
        +SendMessage(senderId, receiverId, text) Message
        +CreateAutoReply(user, partner, text) Message
    }

    class ProfileHistoryService {
        +GetHistory(userId)
        +Reset(userId) int
        +ReturnToSearch(userId, targetUserId)
        +GetStatistics(userId) UserStatistics
    }

    class ProfileService {
        +Save(user)
        +SavePhoto(user, sourcePath)
        +IsEmailTaken(email, userId) bool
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
        +AuthService Auth
        +MatchService Matches
        +ChatService Chats
        +ProfileHistoryService History
        +ProfileService Profiles
    }

    class LoginViewModel {
        +string Email
        +string Password
        +bool IsRegisterMode
        +ICommand SubmitCommand
        +ICommand DemoLoginCommand
        +event Action~User~ LoginSucceeded
    }

    class MainViewModel {
        +User CurrentUser
        +DiscoverViewModel Discover
        +ChatsViewModel Chats
        +StatsViewModel Stats
        +ProfileViewModel Profile
        +ICommand LogoutCommand
    }

    class DiscoverViewModel {
        +User CurrentCandidate
        +int Compatibility
        +int RemainingCount
        +string RemainingText
        +double MinAge
        +double MaxAge
        +ICommand LikeCommand
        +ICommand SkipCommand
        +ICommand ResetHistoryCommand
        +event Action~User~ MatchHappened
        +event Action HistoryChanged
    }

    class StatsViewModel {
        +ObservableCollection~HistoryItemViewModel~ History
        +int LikesGiven
        +int MutualMatches
        +int MessagesCount
        +int SkippedCount
        +ICommand ResetHistoryCommand
        +event Action HistoryChanged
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

    class ChatsViewModel {
        +ObservableCollection~ChatItemViewModel~ Chats
        +ObservableCollection~MessageViewModel~ Messages
        +ChatItemViewModel SelectedChat
        +bool IsTyping
        +ICommand SendCommand
    }

    class ProfileViewModel {
        +string Name
        +string Email
        +string City
        +string Interests
        +string Bio
        +ICommand SaveCommand
        +ICommand UploadPhotoCommand
    }

    AppServices *-- DatabaseService
    AppServices *-- AuthService
    AppServices *-- MatchService
    AppServices *-- ChatService
    AppServices *-- ProfileHistoryService
    AppServices *-- ProfileService
    AppServices *-- AvatarService

    AuthService --> UserRepository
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
    StatsViewModel *-- HistoryItemViewModel
    StatsViewModel ..> ProfileHistoryService
    DiscoverViewModel ..> ProfileHistoryService
```

---

## Логика функций

### Расчёт совместимости
1. Интересы пользователей нормализуются и сравниваются без учёта регистра.
2. `common` — количество общих интересов.
3. `comparable = min(кол-во интересов A, кол-во интересов B)`.
4. `Совместимость = 40 + 60 × common / comparable` (ограничивается диапазоном 0–100).
5. Если интересы не заполнены хотя бы у одного — базовая совместимость 40%.

### Лайк и взаимность
```text
Пользователь нажимает «Лайк»
        │
        ├── INSERT/UPDATE Likes (FromUserId → ToUserId, IsLike = 1)
        ├── INSERT/UPDATE ProfileHistory (IsLike = 1)
        │
        ├── уже есть встречный лайк? ──да──► MATCH
        │
        └── Random.NextDouble() < 0.75? ──да──► ответный лайк + MATCH
                                             └──нет──► просто следующий кандидат
```
При матче:
1. В `Likes` добавляется ответная запись.
2. ViewModel вызывает событие `MatchHappened`.
3. `DiscoverPage` показывает анимированное уведомление **«Это взаимно! (It's a Match!)»**.
4. `ChatsViewModel.Reload()` обновляет список взаимных симпатий.

### Чаты и автоответ
- Список чатов строится по взаимным лайкам (`Likes` в обе стороны, `IsLike = 1`).
- Сообщение сохраняется в `Messages` с UTC-временем.
- Через 1 секунду `ChatService.CreateAutoReply` анализирует текст:
  - приветствие;
  - вопрос «как дела»;
  - предложение встречи / кофе / прогулки;
  - упоминание интересов;
  - общие интересы пары;
  - общий вопрос или свободный ответ.
- Автоответ также сохраняется в SQLite.

### История просмотров и статистика
- Каждый лайк и пропуск пишется в `Likes` (для взаимности и чатов) и в `ProfileHistory` (для истории и сброса).
- Сброс истории очищает **только** `ProfileHistory`: взаимные симпатии, лайки и сообщения остаются, поэтому чаты не пропадают. Пропущенные анкеты снова доступны, а лайкнутые не показываются повторно.
- «Вернуть» у пропущенной анкеты удаляет запись из `ProfileHistory` и `Likes`, после чего профиль снова попадает в выборку кандидатов.
- Статистика считается SQL-запросами:
  - лайки — `COUNT(*)` по `Likes` с `IsLike = 1`;
  - мэтчи — `COUNT(*)` по исходящим и входящим лайкам с `IsLike = 1`;
  - сообщения — `COUNT(*)` по `Messages`, где пользователь отправитель или получатель;
  - пропуски — `COUNT(*)` по `ProfileHistory` с `IsLike = 0`.

### Аватарки
`AvatarService` рисует PNG 512×512 через WPF `DrawingVisual`:
- детерминированный градиент из палитры по `Id`;
- декоративные полупрозрачные круги и кольцо;
- инициалы белым шрифтом с тенью.

Файлы создаются в `Avatars/` рядом с `.exe`, поэтому картинки никогда не «битые» и не требуют интернета.

---

## Проверка и сборка

Выполнено в терминале:

```powershell
dotnet build
```

Результат:

```text
Сборка успешно завершена.
Предупреждений: 0
Ошибок: 0
```

Дополнительно проверены сценарии:

- первый запуск и автосоздание `dating.db`;
- генерация 8 аватарок;
- вход и демо-вход;
- регистрация новой анкеты и создание аватарки;
- фильтрация кандидатов;
- лайк, ответный лайк и уведомление о матче;
- счётчик оставшихся анкет и цель знакомства в карточке;
- сброс истории с сохранением взаимных симпатий;
- возврат пропущенной анкеты из статистики;
- сводные карточки статистики и история просмотров;
- миграция старой базы: колонка `LookingFor` и перенос лайков в `ProfileHistory`;
- список чатов, отправка сообщения и автоответ через 1 секунду;
- редактирование профиля и сохранение в SQLite;
- навигация между четырьмя разделами через `NavigationView`.

---

## Документация

- **[ARCHITECTURE.md](ARCHITECTURE.md)** — подробная архитектура, слои, схема БД, UML-диаграммы, sequence-диаграммы, инструкции по сборке и расширению.
- Исходный код содержит XML-комментарии к ключевым классам и методам.

---

## Лицензия и назначение

Проект создан как учебный / демонстрационный. Все анкеты, имена и переписка вымышлены. Приложение хранит данные только локально и не передаёт их по сети.
