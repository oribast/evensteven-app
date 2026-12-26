using EvenSteven.Infrastructure.Storage.DbSession;
using EvenSteven.Infrastructure.Storage.Repositories.Interfaces;
using EvenSteven.Shared.Errors;

namespace EvenSteven.Api.Features.Rooms.CreateRoom;

public class CreateRoomHandler(DbSession dbSession, IRoomRepository roomRepository, IParticipantRepository participantRepository)
{
    public async Task<IResult> HandleAsync(CreateRoomRequest request, CancellationToken cancellationToken)
    {
        var errors = new List<ValidationError>();

        var title = request.Title.Trim();
        var creatorName = request.CreatorName.Trim();
        var password = request.Password?.Trim();
        var initialParticipants = request.InitialParticipants.Select(x => x.Trim()).ToList();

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
                    nameof(title),
                    "CREATOR_NAME_REQUIRED",
                    "Имя создателя комнаты обязательно"
                ));
        }
        else if (creatorName.Length > 100)
        {
            errors.Add(new ValidationError(
                    nameof(title),
                    "CRETOR_NAME_TOO_LONG",
                    "Имя должно быть не длиннее 100 символов"
                ));
        }

        if (initialParticipants.Any(x => x.IsWhiteSpace()))
        {
            errors.Add(new ValidationError(
                    nameof(title),
                    "PARTICIPANT_NAME_REQUIRED",
                    "Имя участника обязательно"
                ));
        }
        else if (initialParticipants.Any(x => x.Length > 100))
        {
            errors.Add(new ValidationError(
                    nameof(title),
                    "PARTICIPANT_NAME_TOO_LONG",
                    "Имя должно быть не длиннее 100 символов"
                ));
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { creatorName };
        if (!initialParticipants.All(seen.Add))
        {
            errors.Add(new ValidationError(
                    nameof(initialParticipants),
                    "EQUAL_PARTICIPANT_NAMES",
                    "Имена участников не должны совпадать"
                ));
        }

        // TODO: Add password nullability if whitespaced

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

        await dbSession.BeginTransactionAsync(cancellationToken);
        var room = await roomRepository.CreateAsync(title, passwordHash, cancellationToken);
        var creator = await participantRepository.CreateAsync(room.Id, creatorName, Shared.Models.ParticipantRole.Owner, cancellationToken);
        initialParticipants.ForEach(x => participantRepository.CreateAsync(room.Id, x, cancellationToken: cancellationToken));
        await dbSession.CommitAsync(cancellationToken);

        var response = new CreateRoomResponse(room.InviteCode, room.Id, creator.Id, Shared.Models.ParticipantRole.Owner, room.Version);

        return Results.Created($"/rooms/{room.InviteCode}", response);
    }
}
