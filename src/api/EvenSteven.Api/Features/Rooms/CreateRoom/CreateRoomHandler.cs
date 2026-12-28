using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

using EvenSteven.Infrastructure.Services.PasswordHasher;
using EvenSteven.Infrastructure.Storage.DbSession;
using EvenSteven.Infrastructure.Storage.Repositories.Interfaces;
using EvenSteven.Shared.Errors;
using EvenSteven.Shared.FeaturesDTO.Rooms.CreateRoom;
using EvenSteven.Shared.Models;

namespace EvenSteven.Api.Features.Rooms.CreateRoom;

public partial class CreateRoomHandler(
    ILogger<CreateRoomHandler> logger,
    IDbSession dbSession,
    IRoomRepository roomRepository,
    IParticipantRepository participantRepository,
    IParticipantDeviceRepository participantDeviceRepository)
{
    private const string DeviceCookieName = "es_device";

    public async Task<IResult> HandleAsync(CreateRoomRequest request, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var title = RetrieveTitle(request);
        var creatorName = RetrieveCreatorName(request);
        var password = RetrievePassword(request);
        var initialParticipants = RetrieveInitialParticipants(request);

        var errors = ValidateRequest(title, creatorName, password, initialParticipants);
        if (errors.Count > 0)
        {
            return Results.Problem(
                title: "Ошибка валидации",
                detail: "Проверьте корректность переданных полей",
                statusCode: StatusCodes.Status400BadRequest,
                extensions: new Dictionary<string, object?>
                {
                    ["code"] = "VALIDATION_ERROR",
                    ["errors"] = errors
                });
        }

        var rawToken = GetOrCreateDeviceToken(httpContext);
        var deviceTokenHash = HashDeviceToken(rawToken);

        var passwordHash = password is null ? password : await PasswordHasher.HashAsync(password);
        Room room;
        Participant creator;
        try
        {
            await dbSession.BeginTransactionAsync(cancellationToken);
            room = await roomRepository.CreateAsync(title, passwordHash, cancellationToken);
            creator = await participantRepository.CreateAsync(room.Id, creatorName, ParticipantRole.Owner,
                cancellationToken);
            await participantDeviceRepository.AddAsync(creator.Id, deviceTokenHash, room.Id, cancellationToken);
            foreach (var participantName in initialParticipants)
            {
                await participantRepository.CreateAsync(room.Id, participantName, cancellationToken: cancellationToken);
            }

            await dbSession.CommitAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            if (dbSession.Transaction is not null)
            {
                await dbSession.RollbackAsync(CancellationToken.None);
            }

            throw;
        }
        catch (Exception ex)
        {
            if (dbSession.Transaction is not null)
            {
                await dbSession.RollbackAsync(CancellationToken.None);
            }

            LogCreateRoomFailed(logger, ex);

            return Results.Problem(
                title: "Ошибка создания комнаты",
                detail: "При обработке вашего запроса возникла ошибка. Попробуйте повторить запрос позднее",
                statusCode: StatusCodes.Status500InternalServerError,
                extensions: new Dictionary<string, object?>
                {
                    ["code"] = "INTERNAL_ERROR"
                });
        }

        AppendDeviceCookie(httpContext, rawToken);
        var response = new CreateRoomResponse(room.InviteCode, room.Id, creator.Id, ParticipantRole.Owner, room.Version);

        return Results.Created($"/api/rooms/{room.InviteCode}", response);
    }

    private static string RetrieveTitle(CreateRoomRequest request) => request.Title?.Trim() ?? string.Empty;
    private static string RetrieveCreatorName(CreateRoomRequest request) => request.CreatorName?.Trim() ?? string.Empty;
    private static string? RetrievePassword(CreateRoomRequest request) => string.IsNullOrWhiteSpace(request.Password) ? null : request.Password.Trim();
    private static List<string> RetrieveInitialParticipants(CreateRoomRequest request) => request.InitialParticipants?
                .Select(x => x?.Trim() ?? string.Empty)
                .ToList() ?? [];

    private static List<ValidationError> ValidateRequest(string title, string creatorName, string? password, List<string> initialParticipants)
    {
        var errors = new List<ValidationError>();

        if (title.IsWhiteSpace())
        {
            errors.Add(new ValidationError(
                    nameof(title),
                    "ROOM_NAME_REQUIRED",
                    "Название комнаты обязательно"
                ));
        }
        else if (title.Length > 200)
        {
            errors.Add(new ValidationError(
                    nameof(title),
                    "ROOM_NAME_TOO_LONG",
                    "Название комнаты должно быть не длиннее 200 символов"
                ));
        }

        if (creatorName.IsWhiteSpace())
        {
            errors.Add(new ValidationError(
                    nameof(creatorName),
                    "CREATOR_NAME_REQUIRED",
                    "Имя создателя комнаты обязательно"
                ));
        }
        else if (creatorName.Length > 100)
        {
            errors.Add(new ValidationError(
                    nameof(creatorName),
                    "CREATOR_NAME_TOO_LONG",
                    "Имя должно быть не длиннее 100 символов"
                ));
        }

        if (password?.Length > 50)
        {
            errors.Add(new ValidationError(
                    nameof(password),
                    "PASSWORD_TOO_LONG",
                    "Длина пароля не может превышать 50 символов"
                ));
        }
        if (password?.Any(char.IsWhiteSpace) == true)
        {
            errors.Add(new ValidationError(
                    nameof(password),
                    "PASSWORD_CONTAINS_WHITESPACES",
                    "Пароль не может содержать пробельные символы"
                ));
        }

        if (initialParticipants.Count > 50)
        {
            errors.Add(new ValidationError(
                    nameof(initialParticipants),
                    "TOO_MANY_INITIAL_PARTICIPANTS",
                    "Передано слишком большое количество участников"
                ));
        }
        if (initialParticipants.Any(x => x.IsWhiteSpace()))
        {
            errors.Add(new ValidationError(
                    nameof(initialParticipants),
                    "PARTICIPANT_NAME_REQUIRED",
                    "Имя участника обязательно"
                ));
        }
        else if (initialParticipants.Any(x => x.Length > 100))
        {
            errors.Add(new ValidationError(
                    nameof(initialParticipants),
                    "PARTICIPANT_NAME_TOO_LONG",
                    "Имя должно быть не длиннее 100 символов"
                ));
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { creatorName };
        if (!initialParticipants.Where(x => x.Length > 0).All(seen.Add))
        {
            errors.Add(new ValidationError(
                    nameof(initialParticipants),
                    "EQUAL_PARTICIPANT_NAMES",
                    "Имена участников не должны совпадать"
                ));
        }

        return errors;
    }

    private static string GetOrCreateDeviceToken(HttpContext httpContext)
    {
        return httpContext.Request.Cookies.TryGetValue(DeviceCookieName, out var rawToken)
                && !string.IsNullOrWhiteSpace(rawToken) && Base64Url.IsValid(rawToken) && rawToken.Length == 43
            ? rawToken
            : Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
    }

    private static string HashDeviceToken(string rawToken) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));

    private static void AppendDeviceCookie(HttpContext httpContext, string rawToken) =>
        httpContext.Response.Cookies.Append(DeviceCookieName, rawToken, new CookieOptions
        {
            HttpOnly = true,
            // TODO: Add validation from site url to set security level
            Secure = true,
            SameSite = SameSiteMode.Lax,
            MaxAge = TimeSpan.FromDays(400),
            Path = "/"
        });

    [LoggerMessage(Level = LogLevel.Error, Message = "Failed to create room")]
    private static partial void LogCreateRoomFailed(ILogger logger, Exception exception);
}
