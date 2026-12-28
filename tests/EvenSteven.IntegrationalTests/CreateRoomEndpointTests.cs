namespace EvenSteven.IntegrationalTests;

public sealed class CreateRoomEndpointTests(EvenStevenApiFactory factory) : IClassFixture<EvenStevenApiFactory>, IAsyncLifetime
{
    private readonly HttpClient _httpClient = factory.CreateClient();

    public ValueTask InitializeAsync()
    {
        return ValueTask.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        await factory.Database.ResetAsync();
    }
    // === Happy path ===

    // TODO: [Fact] Создание комнаты только с создателем и названием (без пароля и без доп. участников).
    // Проверить: 201 Created, заголовок Location (/api/rooms/{inviteCode}), поля ответа (Role = Owner, Version = 1),
    // Set-Cookie es_device (HttpOnly, Secure, SameSite=Lax, длина токена 43).
    // В БД: комната создана с PasswordHash == null, 1 участник с ролью Owner,
    // в ParticipantDevices записан SHA-256 хэш токена (не сырой токен).

    // TODO: [Fact] Создание комнаты только с создателем и паролем.
    // Проверить: 201 Created, Set-Cookie es_device.
    // В БД: PasswordHash не null, формат $argon2id$..., проходит PasswordHasher.VerifyAsync.

    // TODO: [Fact] Создание комнаты с 5 участниками (создатель + 4 доп. участника — или +5 доп., как решишь).
    // Проверить: 201 Created.
    // В БД: все участники созданы, у создателя Role = Owner и есть устройство,
    // у остальных Role = Member и устройств нет.

    // TODO: [Fact] Создание комнаты с 50 участниками (создатель + 49 доп. участников) и паролем — верхняя граница лимита.
    // Проверить: 201 Created.
    // В БД: ровно 50 участников, PasswordHash валидный Argon2id.

    // TODO: [Fact] Нормализация полей (Trim): title, creatorName, password, initialParticipants с пробелами по краям.
    // Проверить: 201 Created.
    // В БД: строки сохранены без крайних пробелов, пароль проходит VerifyAsync без пробелов.

    // === Cookie es_device ===

    // TODO: [Fact] Валидный запрос с битой cookie es_device (неверная длина или не Base64URL).
    // Проверить: 201 Created, сервер игнорирует битую cookie и выдаёт в Set-Cookie новый валидный 43-символьный токен.
    // В БД: в ParticipantDevices сохранён хэш НОВОГО токена, а не битой cookie.

    // TODO: [Fact] Повторное создание комнаты с валидной cookie es_device.
    // Проверить: 201 Created на оба запроса.
    // В БД: в ParticipantDevices для обеих комнат одинаковый DeviceTokenHash.

    // === Невалидные запросы ===

    // TODO: [Theory] Отсутствие полей (в разных комбинациях: пустой title, пустой creatorName, оба пустые, пробелы вместо значений)
    // и отдельный [Fact] для запроса вообще без JSON / с пустым телом / битым JSON.
    // Проверить: 400 Bad Request, code = VALIDATION_ERROR (для битого JSON — 400),
    // ожидаемые коды ошибок в errors (ROOM_NAME_REQUIRED, CREATOR_NAME_REQUIRED),
    // нет Set-Cookie, в БД ничего не записано.

    // TODO: [Theory] Невалидные поля по длине и составу:
    // - title > 200 (ROOM_NAME_TOO_LONG)
    // - creatorName > 100 (CREATOR_NAME_TOO_LONG)
    // - password > 50 (PASSWORD_TOO_LONG)
    // - password с пробелом / табом / переводом строки внутри (PASSWORD_CONTAINS_WHITESPACES)
    // - пустое имя в initialParticipants (PARTICIPANT_NAME_REQUIRED)
    // - имя в initialParticipants > 100 (PARTICIPANT_NAME_TOO_LONG)
    // Проверить: 400 Bad Request, code = VALIDATION_ERROR, нужный код ошибки в errors,
    // нет Set-Cookie, в БД ничего не записано.

    // TODO: [Fact] Превышение лимита участников: 50 доп. участников (+ создатель = 51).
    // Проверить: 400 Bad Request, code = VALIDATION_ERROR, в errors есть TOO_MANY_INITIAL_PARTICIPANTS,
    // нет Set-Cookie, в БД ничего не записано.

    // TODO: [Theory] Совпадающие имена создателя и участника (точное совпадение и разный регистр).
    // Проверить: 400 Bad Request, code = VALIDATION_ERROR, в errors есть EQUAL_PARTICIPANT_NAMES,
    // нет Set-Cookie, в БД ничего не записано.

    // TODO: [Theory] Совпадающие имена среди доп. участников (точное совпадение и разный регистр).
    // Проверить: 400 Bad Request, code = VALIDATION_ERROR, в errors есть EQUAL_PARTICIPANT_NAMES,
    // нет Set-Cookie, в БД ничего не записано.

    // === Ошибки БД (опционально) ===

    // TODO: [Fact] Ошибка внутри транзакции (например, подмена репозитория, бросающего исключение).
    // Проверить: 500 Internal Server Error, code = INTERNAL_ERROR, нет Set-Cookie,
    // в БД нет частично созданной комнаты / участника (откат сработал).
}
