using EvenSteven.Infrastructure.Storage.DbSession;
using EvenSteven.Infrastructure.Storage.Repositories.Interfaces;
using EvenSteven.Shared.Errors;
using EvenSteven.Shared.Models;

namespace EvenSteven.Api.Features.Rooms.CreateRoom;

public class CreateRoomHandler(IDbSession dbSession, IRoomRepository roomRepository, IParticipantRepository participantRepository)
{
    public async Task<IResult> HandleAsync(CreateRoomRequest request, CancellationToken cancellationToken)
    {
        var errors = new List<ValidationError>();

        var title = request.Title?.Trim() ?? string.Empty;
        var creatorName = request.CreatorName?.Trim() ?? string.Empty;
        var password = string.IsNullOrWhiteSpace(request.Password) ? null : request.Password.Trim();
        var initialParticipants = request.InitialParticipants?
                .Select(x => x?.Trim() ?? string.Empty)
                .ToList() ?? [];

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

        // TODO: Add password hashing
        var passwordHash = password;
        Room room;
        Participant creator;
        try
        {
            await dbSession.BeginTransactionAsync(cancellationToken);
            room = await roomRepository.CreateAsync(title, passwordHash, cancellationToken);
            creator = await participantRepository.CreateAsync(room.Id, creatorName, ParticipantRole.Owner, cancellationToken);
            foreach (var participantName in initialParticipants)
            {
                await participantRepository.CreateAsync(room.Id, participantName, cancellationToken: cancellationToken);
            }
            await dbSession.CommitAsync(cancellationToken);
        }
        catch (Exception)
        {
            if (dbSession.Transaction is not null)
            {
                await dbSession.RollbackAsync(cancellationToken);
            }

            return Results.Problem(
                title: "Ошибка создания комнаты",
                detail: "При обработке вашего запроса возникла ошибка. Попробуйте повторить запрос позднее",
                statusCode: StatusCodes.Status500InternalServerError);
        }
        
        var response = new CreateRoomResponse(room.InviteCode, room.Id, creator.Id, ParticipantRole.Owner, room.Version);

        return Results.Created($"/api/rooms/{room.InviteCode}", response);
    }
}
