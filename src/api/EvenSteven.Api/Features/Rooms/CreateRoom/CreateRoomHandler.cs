using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

using EvenSteven.Infrastructure.Services.PasswordHasher;
using EvenSteven.Infrastructure.Storage.DbSession;
using EvenSteven.Infrastructure.Storage.Repositories.Interfaces;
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
        var normalized = CreateRoomValidator.Normalize(request);

        var errors = CreateRoomValidator.Validate(normalized);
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
        var passwordHash = normalized.Password is null ? null : await PasswordHasher.HashAsync(normalized.Password);

        var response = await TryCreateRoomAsync(normalized, passwordHash, deviceTokenHash, cancellationToken);
        if (response is null)
        {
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
        return Results.Created($"/api/rooms/{response.InviteCode}", response);
    }

    private async Task<CreateRoomResponse?> TryCreateRoomAsync(
        CreateRoomRequest normalized,
        string? passwordHash,
        string deviceTokenHash,
        CancellationToken cancellationToken)
    {
        try
        {
            await dbSession.BeginTransactionAsync(cancellationToken);

            var room = await roomRepository.CreateAsync(normalized.Title, passwordHash, cancellationToken);
            var creator = await participantRepository.CreateAsync(room.Id, normalized.CreatorName, ParticipantRole.Owner,
                cancellationToken);
            await participantDeviceRepository.AddAsync(creator.Id, deviceTokenHash, room.Id, cancellationToken);
            foreach (var participantName in normalized.InitialParticipants ?? [])
            {
                await participantRepository.CreateAsync(room.Id, participantName, cancellationToken: cancellationToken);
            }

            await dbSession.CommitAsync(cancellationToken);

            return new CreateRoomResponse(room.InviteCode, room.Id, creator.Id, ParticipantRole.Owner, room.Version);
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
            return null;
        }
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
