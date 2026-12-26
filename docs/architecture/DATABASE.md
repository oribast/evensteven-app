# Схема базы данных

Схема БД **EvenSteven** управляется через **FluentMigrator**, доступ к данным - через **Dapper**. 

Схема состоит из **5 таблиц**: `Rooms`, `Participants`, `ParticipantDevices`, `Expenses`, `ExpenseEntries`.

---

## 1. Общие соглашения

Эти правила не зависят от конкретной СУБД:

- **Первичные ключи:** `Guid` (для новых записей используется `Guid.CreateVersion7()`).
- **Денежные суммы:** `Int64` в минимальных единицах (копейки/центы).
- **Даты и время:** в моделях C# и API используется `DateTimeOffset` строго в UTC.
- **Секреты:** в БД хранятся только хэши (`PasswordHash`, `DeviceTokenHash`), сырые пароли и токены не сохраняются.

---

## 2. Таблицы

### `Rooms`

| Колонка | Тип (FluentMigrator) | NULL | Default | Ограничения / Назначение |
| :--- | :--- | :---: | :--- | :--- |
| `Id` | `Guid` | NO | - | PK |
| `Title` | `string(200)` | NO | - | Название комнаты |
| `InviteCode` | `string(16)` | NO | - | UNIQUE; публичный код приглашения |
| `PasswordHash` | `string(512)` | YES | `NULL` | Опциональный хэш пароля комнаты |
| `Version` | `Int64` | NO | `1` | Версия комнаты (оптимистичная блокировка / синхронизация) |
| `CreatedAt` | `DateTime` (`DateTimeOffset` в C#) | NO | UTC now | Дата создания |
| `UpdatedAt` | `DateTime` (`DateTimeOffset` в C#) | NO | UTC now | Дата последнего изменения |

### `Participants`

| Колонка | Тип (FluentMigrator) | NULL | Default | Ограничения / Назначение |
| :--- | :--- | :---: | :--- | :--- |
| `Id` | `Guid` | NO | - | PK |
| `RoomId` | `Guid` | NO | - | Indexed, FK → `Rooms.Id` (`ON DELETE CASCADE`) |
| `Name` | `string(100)` | NO | - | Отображаемое имя в рамках комнаты |
| `Role` | `Int16` | NO | `0` | `ParticipantRole`: `0 = Member`, `1 = Admin`, `2 = Owner` |
| `PairCode` | `string(6)` | YES | `NULL` | Временный одноразовый код привязки второго устройства |
| `PairCodeExpiresAt` | `DateTime` (`DateTimeOffset?` в C#) | YES | `NULL` | Время истечения `PairCode` (UTC) |
| `IsDeleted` | `bool` | NO | `false` | Мягкое удаление (не ломает историю трат) |
| `CreatedAt` | `DateTime` (`DateTimeOffset` в C#) | NO | UTC now | Дата добавления |

**Ключевые индексы:**
- `IX_Participants_RoomId_Owner` (**UNIQUE**, частичный `WHERE Role = 2`) на `(RoomId)` — гарантирует, что в комнате не может быть больше одного `Owner`.

### `ParticipantDevices`

Связь «многие-ко-многим» между участниками и привязанными браузерами.

| Колонка | Тип (FluentMigrator) | NULL | Default | Ограничения / Назначение |
| :--- | :--- | :---: | :--- | :--- |
| `ParticipantId` | `Guid` | NO | - | PK (часть 1), FK → `Participants.Id` (`ON DELETE CASCADE`) |
| `DeviceTokenHash` | `string(64)` | NO | - | PK (часть 2), Indexed; SHA-256 hex от токена cookie |
| `RoomId` | `Guid` | NO | - | FK → `Rooms.Id` (`ON DELETE NONE`); денормализовано ради уникального индекса ниже |
| `CreatedAt` | `DateTime` (`DateTimeOffset` в C#) | NO | UTC now | Дата привязки устройства |

**Ключевые индексы:**
- `PK_ParticipantDevices` на `(ParticipantId, DeviceTokenHash)`.
- `IX_ParticipantDevices_RoomId_DeviceTokenHash` (**UNIQUE**) на `(RoomId, DeviceTokenHash)`:
  - один участник может иметь много устройств в комнате (разные `DeviceTokenHash`);
  - одно устройство может состоять в разных комнатах (разные `RoomId`);
  - одно устройство **не может** занять два слота участников в одной комнате;
  - ускоряет определение текущего участника при открытии комнаты.
- Индекс на `DeviceTokenHash` позволяет быстро находить все привязки устройства без указания `RoomId`.

### `Expenses`

| Колонка | Тип (FluentMigrator) | NULL | Default | Ограничения / Назначение |
| :--- | :--- | :---: | :--- | :--- |
| `Id` | `Guid` | NO | - | PK |
| `RoomId` | `Guid` | NO | - | Indexed, FK → `Rooms.Id` (`ON DELETE CASCADE`) |
| `PayerId` | `Guid` | NO | - | Indexed, FK → `Participants.Id` (`ON DELETE NONE`); кто физически оплатил |
| `CreatedById` | `Guid` | NO | - | Indexed, FK → `Participants.Id` (`ON DELETE NONE`); кто внёс трату |
| `Amount` | `Int64` | NO | - | Сумма в минимальных единицах |
| `Note` | `string(500)` | YES | `NULL` | Комментарий к трате |
| `IsReverted` | `bool` | NO | `false` | Флаг отмены траты |
| `RevertedById` | `Guid` | YES | `NULL` | Indexed, FK → `Participants.Id` (`ON DELETE NONE`); кто отменил |
| `RevertedAt` | `DateTime` (`DateTimeOffset?` в C#) | YES | `NULL` | Время отмены (UTC) |
| `CreatedAt` | `DateTime` (`DateTimeOffset` в C#) | NO | UTC now | Дата внесения траты |

### `ExpenseEntries`

| Колонка | Тип (FluentMigrator) | NULL | Default | Ограничения / Назначение |
| :--- | :--- | :---: | :--- | :--- |
| `Id` | `Guid` | NO | - | PK |
| `ExpenseId` | `Guid` | NO | - | Indexed, FK → `Expenses.Id` (`ON DELETE CASCADE`) |
| `ParticipantId` | `Guid` | NO | - | Indexed, FK → `Participants.Id` (`ON DELETE NONE`) |
| `Share` | `Int64` | NO | - | Доля участника в минимальных единицах |

**Ключевой индекс:**
- `IX_ExpenseEntries_ExpenseId_ParticipantId` (**UNIQUE**) на `(ExpenseId, ParticipantId)` - запрещает дублирование одного участника в долях одной траты.

---

## 3. Политика `ON DELETE`

- **`Rule.Cascade`** ставится вниз по иерархии владения: удаление `Room` удаляет `Participants` (и `ParticipantDevices`) и `Expenses` (и `ExpenseEntries`).
- **`Rule.None`** ставится на ссылки из истории трат (`PayerId`, `CreatedById`, `RevertedById`, `ExpenseEntries.ParticipantId`), чтобы физическое удаление участника не искажало прошлые расчёты - для таких участников используется мягкое удаление (`IsDeleted = true`).
- **`ParticipantDevices.RoomId`** использует `Rule.None`, чтобы избегать множественных каскадных путей (важно для переносимости на другие СУБД); при удалении комнаты записи всё равно удаляются через цепочку `Rooms → Participants → ParticipantDevices`.

---

## 4. Особенности СУБД

### SQLite (текущая)

- **Внешние ключи:** проверки FK и `ON DELETE CASCADE` в SQLite выключены по умолчанию - при открытии соединения выполняется `PRAGMA foreign_keys = ON`.
- **Даты и время:** в миграции колонки объявлены через `AsDateTime()`, а в Dapper зарегистрирован `DateTimeOffsetTypeHandler`. Значения сохраняются как ISO-8601 в UTC (`.ToUniversalTime().ToString("O")`), чтобы строковые сравнения (например, `PairCodeExpiresAt > @nowUtc`) работали предсказуемо.
  - *Важно:* SQL-дефолт `SystemMethods.CurrentUTCDateTime` в SQLite возвращает формат `YYYY-MM-DD HH:MM:SS` без `T` и смещения - поэтому все даты пишутся из приложения, чтобы сохранялся единый формат `"O"`.

### PostgreSQL

При переезде на PostgreSQL логическая схема остаётся прежней; изменятся только детали хранения: нативный тип `uuid` вместо строковых/бинарных `Guid`, `timestamptz` вместо строкового ISO-8601, нативный `boolean` и встроенная проверка FK без `PRAGMA`.

---

## 5. Потенциальное развитие схемы (вне MVP)

- `Users` и `Participants.UserId` (nullable FK) для опциональных аккаунтов.
- `Rooms.Currency` (и при необходимости валюта на уровне `Expenses`).
- Настройки комнаты (`EditPolicy`, `AllowSelfJoin`, `SimplifyDebts`, `IsClosed`).
