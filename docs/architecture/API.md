# API контракты

Документ описывает HTTP API между клиентом и сервером (ASP.NET Core / .NET 10). Правила доступа и cookie описаны в [ACCESS.md](./ACCESS.md), схема БД - в [DATABASE.md](./DATABASE.md), математика денег - в [CALCULATIONS.md](./CALCULATIONS.md), сценарии - в [USER_FLOW.md](../product/USER_FLOW.md).

---

## 1. Общие соглашения

- **Базовый префикс:** `/api`
- **Формат тел:** `application/json` (camelCase).
- **Идентификаторы:** `Guid` (строки UUIDv7).
- **Даты и время:** `DateTimeOffset` в формате ISO 8601 в UTC (например, `2026-12-23T09:54:00+00:00`).
- **Роли участников:** `0` - `Member`, `1` - `Admin`, `2` - `Owner`.
- **Деньги:** целое число в минимальных единицах (`long`), без `float`/`double`.
- **Идентификация устройства:** `HttpOnly`-cookie `es_device` (в БД хранится только SHA-256 хэш, 64 hex-символа).
- **Временный пропуск для запароленных комнат:** после успешного `verify-password` сервер выдаёт подписанный **JWT-токен** (TTL ~15 минут, привязан к `RoomId`).

### Единый формат ошибок

Используется стандартный ASP.NET Core `ProblemDetails` с дополнительным полем `code` для фронтенда:

```json
{
  "type": "about:blank",
  "title": "Слот уже занят",
  "status": 409,
  "detail": "Другой пользователь уже вошёл под этим именем.",
  "code": "SLOT_TAKEN"
}
```

### Основные статус-коды

| Код | Когда возвращается | Типичные значения `code` |
| :--- | :--- | :--- |
| `400` | Ошибка валидации запроса | `VALIDATION_ERROR`, `SHARES_SUM_MISMATCH`, `INVALID_AMOUNT`, `DUPLICATE_PARTICIPANT` |
| `401` | Нет доступа (нужен пароль или привязка устройства) | `PASSWORD_REQUIRED`, `INVALID_PASSWORD`, `DEVICE_NOT_BOUND` |
| `403` | Не хватает прав или действие запрещено настройкой | `ADMIN_REQUIRED`, `SELF_JOIN_DISABLED`, `ACTION_FORBIDDEN` |
| `404` | Комната, участник или трата не найдены | `ROOM_NOT_FOUND`, `PARTICIPANT_NOT_FOUND`, `EXPENSE_NOT_FOUND` |
| `409` | Конфликт состояния или гонка | `SLOT_TAKEN`, `VERSION_CONFLICT`, `OWNER_CANNOT_LEAVE`, `ALREADY_REVERTED`, `INVALID_PAIR_CODE` |
| `429` | Превышен лимит попыток (пароль / `PairCode`) | `RATE_LIMITED` |

---

## 2. Оптимистичная блокировка (`Rooms.Version`)

- При любом изменении, влияющем на состав участников, роли или расчёт балансов (добавление/удаление участника, добавление/отмена траты), клиент передаёт `expectedVersion` в JSON-теле (для `DELETE` - в query string `?expectedVersion=...`).
- Если в БД `Rooms.Version` уже отличается - возвращается `409 Conflict` с `code: "VERSION_CONFLICT"` и актуальным значением `currentVersion`.
- Успешная мутация атомарно увеличивает `Rooms.Version` на `1` и возвращает новое значение `version` в ответе.

---

## 3. Комнаты и вход

### `POST /api/rooms`
Создаёт комнату, слот создателя с ролью `2` (`Owner`), при желании начальный список участников и привязывает текущий браузер (выставляет `es_device`, если cookie ещё нет).

**Тело запроса:**
```json
{
  "title": "Поездка в горы",
  "creatorName": "Алексей",
  "password": null,
  "initialParticipants": ["Мария", "Иван"]
}
```
**Ответ `201 Created`:**
```json
{
  "inviteCode": "k8mP2x9aBc",
  "roomId": "0194b8c2-1111-7000-8000-000000000001",
  "myParticipantId": "0194b8c2-1111-7000-8000-000000000010",
  "role": 2,
  "version": 1
}
```

### `GET /api/rooms/{{inviteCode}}`
Универсальная точка входа для экрана `/rooms/{inviteCode}`. Ответ зависит от состояния текущего браузера:
- **Браузер не привязан и комната запаролена (нет валидного JWT-пропуска):** возвращает `state: "PasswordRequired"` и `hasPassword: true` - список имён и траты **не отдаются**.
- **Браузер не привязан, пароля нет (или пропуск есть):** возвращает `state: "SelectParticipant"`, `allowSelfJoin` и список участников `{ id, name, isClaimed }` для экрана «Кто вы?».
- **Браузер привязан:** возвращает `state: "Joined"`, данные комнаты (`title`, `hasPassword`, `allowSelfJoin`, `version`), `myParticipantId`, `role` и список участников (включая `isDeleted: true`, если они участвуют в истории).

### `POST /api/rooms/{{inviteCode}}/verify-password`
Проверяет пароль комнаты для нового браузера и выдаёт подписанный JWT-пропуск (TTL ~15 минут, привязан к `RoomId`). Защищён rate-limit (5 попыток, затем временная блокировка).

- **Тело:** `{ "password": "..." }`
- **Ответ:** `204 No Content` (передаёт пропуск) или `401 INVALID_PASSWORD` / `429 RATE_LIMITED`.

### `PATCH /api/rooms/{{inviteCode}}/password` *(только `Admin` или `Owner`)*
Устанавливает, меняет или снимает (`null`) пароль комнаты. Существующие привязанные устройства продолжают работать.

- **Тело:** `{ "password": "new-password" }` или `{ "password": null }`
- **Ответ:** `204 No Content`.

---

## 4. Участники и устройства

### `POST /api/rooms/{{inviteCode}}/participants` *(только `Admin` или `Owner`)*
Добавляет новый свободный слот участника.

- **Тело:** `{ "name": "Ольга", "expectedVersion": 1 }`
- **Ответ `201 Created`:** `{ "id": "0194b8c2-1111-7000-8000-000000000013", "name": "Ольга", "version": 2 }`.

### `POST /api/rooms/{{inviteCode}}/participants/join` *(новый браузер, только если включено `AllowSelfJoin`)*
Самодобавление через кнопку «+ Меня нет в списке»: создаёт участника с ролью `0` (`Member`) и **сразу привязывает** текущий браузер. Требует JWT-пропуск, если у комнаты задан пароль.

- **Тело:** `{ "name": "Ольга", "expectedVersion": 1 }`
- **Ответ `201 Created`:** `{ "myParticipantId": "0194b8c2-1111-7000-8000-000000000013", "role": 0, "version": 2 }`.
- **Ошибки:** `403 SELF_JOIN_DISABLED`, `401 PASSWORD_REQUIRED`, `409 VERSION_CONFLICT`.

### `PATCH /api/rooms/{{inviteCode}}/participants/{{participantId}}` *(только `Admin` или `Owner`)*
Переименовывает участника.

- **Тело:** `{ "name": "Ольга Иванова", "expectedVersion": 2 }`
- **Ответ `200 OK`:** `{ "id": "0194b8c2-1111-7000-8000-000000000013", "name": "Ольга Иванова", "version": 3 }`.

### `POST /api/rooms/{inviteCode}/participants/{{participantId}}/claim`
Привязывает текущий браузер к свободному слоту (требует JWT-пропуск, если у комнаты задан пароль). Проверка, что у слота ещё нет устройств, выполняется внутри транзакции.

- **Ответ `200 OK`:** `{ "myParticipantId": "0194b8c2-1111-7000-8000-000000000011", "role": 0, "version": 2 }` (при гонке - `409 SLOT_TAKEN`).

### `DELETE /api/rooms/{{inviteCode}}/participants/{participantId}` *(только `Admin` или `Owner`)*
Удаляет участника:
- если у участника **нет** истории в тратах/долях - **физическое** удаление;
- если история **есть** - **мягкое** удаление (`IsDeleted = true`).

- **Query:** `?expectedVersion=2`
- **Ответ `200 OK`:** `{ "version": 3 }`.

### `POST /api/rooms/{{inviteCode}}/participants/{{participantId}}/reset-access` *(только `Admin` или `Owner`)*
Отвязывает **все** устройства участника и очищает активный `PairCode`. Слот снова становится свободным.

- **Ответ:** `204 No Content`. *(Нельзя сбросить доступ `Owner` — `403 ACTION_FORBIDDEN` или `409 OWNER_CANNOT_LEAVE`.)*

### `PATCH /api/rooms/{{inviteCode}}/participants/{{participantId}}/role` *(только `Admin` или `Owner`)*
Меняет роль (`0` или `1`). Роль `Owner` (`2`) менять нельзя (`403 ACTION_FORBIDDEN`).

### `POST /api/rooms/{{inviteCode}}/me/pair-code` *(привязанное устройство)*
Генерирует одноразовый 6-значный код (TTL 5 минут) для привязки второго устройства. Перезаписывает предыдущий активный код этого участника.

- **Ответ `200 OK`:**
```json
{
  "pairCode": "482915",
  "expiresAt": "2026-12-23T09:59:00+00:00"
}
```

### `POST /api/rooms/{{inviteCode}}/pair`
Привязывает текущий браузер по 6-значному `PairCode`. **Не требует** выбора имени и **не требует** ввода пароля комнаты. Защищён rate-limit (5 попыток) и сбросом кода после 3-5 неверных попыток подряд.

- **Тело:** `{ "pairCode": "482915" }`
- **Поведение:** находит участника по `(RoomId, PairCode)`, проверяет срок действия, атомарно сбрасывает код и привязывает устройство (если браузер был ошибочно привязан к другому слоту в этой комнате - отвязывает старую привязку с проверкой, что это не единственное устройство `Owner`).
- **Ответ `200 OK`:** `{ "myParticipantId": "0194b8c2-1111-7000-8000-000000000010", "role": 1 }`.
- **Ошибки:** `409 INVALID_PAIR_CODE`, `429 RATE_LIMITED`.

### `DELETE /api/rooms/{{inviteCode}}/me/device` *(привязанное устройство)*
Кнопка «Это не я»: отвязывает **только текущий браузер**. `Owner` не может покинуть комнату (отвязать единственное устройство) — он может только удалить комнату (`409 OWNER_CANNOT_LEAVE`).

- **Ответ:** `204 No Content`.

---

## 5. Траты и балансы

Все эндпоинты этого раздела требуют привязанное устройство (`401 DEVICE_NOT_BOUND`).

### `GET /api/rooms/{{inviteCode}}/expenses`
Возвращает историю трат комнаты (включая отменённые с флагом `isReverted: true`). При большом числе записей поддерживает пагинацию (`?limit=50&beforeId=...`).

### `POST /api/rooms/{{inviteCode}}/expenses`
Создаёт новую трату. Клиент передаёт уже посчитанные доли `entries` (записи со `share == 0` сохраняются как есть, см. [CALCULATIONS.md](./CALCULATIONS.md)).

- **Тело запроса:**
```json
{
  "expectedVersion": 3,
  "payerId": "0194b8c2-1111-7000-8000-000000000010",
  "amount": 100000,
  "note": "Ужин",
  "entries": [
    { "participantId": "0194b8c2-1111-7000-8000-000000000010", "share": 33334 },
    { "participantId": "0194b8c2-1111-7000-8000-000000000011", "share": 33333 },
    { "participantId": "0194b8c2-1111-7000-8000-000000000012", "share": 33333 }
  ]
}
```
- **Проверки на сервере:** `amount > 0`, все участники принадлежат комнате и не удалены, нет дублей `participantId` в `entries`, `share >= 0`, `SUM(share) == amount`, `expectedVersion` совпадает. `createdById` всегда берётся из текущего устройства.
- **Ответ `201 Created`:** созданная трата + обновлённое поле `version`.

### `POST /api/rooms/{{inviteCode}}/expenses/{{expenseId}}/revert` *(доступно `Member`, `Admin`, `Owner`)*
Мягко отменяет трату (`IsReverted = true`, фиксируются `revertedById` и `revertedAt`).

- **Тело:** `{ "expectedVersion": 4 }`
- **Ответ `200 OK`:** обновлённая трата + `version`.

### `GET /api/rooms/{{inviteCode}}/balances`
Возвращает текущую сводку расчётов (алгоритм из [CALCULATIONS.md](./CALCULATIONS.md)):

```json
{
  "version": 4,
  "balances": [
    { "participantId": "0194b8c2-1111-7000-8000-000000000010", "paid": 100000, "owed": 33334, "balance": 66666 },
    { "participantId": "0194b8c2-1111-7000-8000-000000000011", "paid": 0, "owed": 33333, "balance": -33333 },
    { "participantId": "0194b8c2-1111-7000-8000-000000000012", "paid": 0, "owed": 33333, "balance": -33333 }
  ],
  "settlements": [
    {
      "fromParticipantId": "0194b8c2-1111-7000-8000-000000000011",
      "toParticipantId": "0194b8c2-1111-7000-8000-000000000010",
      "amount": 33333
    },
    {
      "fromParticipantId": "0194b8c2-1111-7000-8000-000000000012",
      "toParticipantId": "0194b8c2-1111-7000-8000-000000000010",
      "amount": 33333
    }
  ]
}
```
