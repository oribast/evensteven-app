using EvenSteven.Shared.Errors;

namespace EvenSteven.Shared.FeaturesDTO.Rooms.CreateRoom;

public static class CreateRoomValidator
{
    public const int MaxTitleLength = 200;
    public const int MaxNameLength = 100;
    public const int MaxPasswordLength = 50;

    // TODO: Create global restriction with validation when participants is adding
    // 49 + Creator = 50
    public const int MaxInitialParticipants = 49;

    public static CreateRoomRequest Normalize(CreateRoomRequest request) => new(
        Title: request.Title?.Trim() ?? string.Empty,
        CreatorName: request.CreatorName?.Trim() ?? string.Empty,
        Password: string.IsNullOrWhiteSpace(request.Password) ? null : request.Password.Trim(),
        InitialParticipants: request.InitialParticipants?
            .Select(x => x?.Trim() ?? string.Empty)
            .ToArray() ?? []);

    public static List<ValidationError> Validate(CreateRoomRequest normalized)
    {
        var errors = new List<ValidationError>();
        var participants = normalized.InitialParticipants ?? [];

        if (string.IsNullOrWhiteSpace(normalized.Title))
        {
            errors.Add(new ValidationError(
                "title",
                "ROOM_NAME_REQUIRED",
                "Название комнаты обязательно"));
        }
        else if (normalized.Title.Length > MaxTitleLength)
        {
            errors.Add(new ValidationError(
                "title",
                "ROOM_NAME_TOO_LONG",
                $"Название комнаты должно быть не длиннее {MaxTitleLength} символов"));
        }

        if (string.IsNullOrWhiteSpace(normalized.CreatorName))
        {
            errors.Add(new ValidationError(
                "creatorName",
                "CREATOR_NAME_REQUIRED",
                "Имя создателя комнаты обязательно"));
        }
        else if (normalized.CreatorName.Length > MaxNameLength)
        {
            errors.Add(new ValidationError(
                "creatorName",
                "CREATOR_NAME_TOO_LONG",
                $"Имя должно быть не длиннее {MaxNameLength} символов"));
        }

        if (normalized.Password is not null)
        {
            if (normalized.Password.Length > MaxPasswordLength)
            {
                errors.Add(new ValidationError(
                    "password",
                    "PASSWORD_TOO_LONG",
                    $"Длина пароля не может превышать {MaxPasswordLength} символов"));
            }

            if (normalized.Password.Any(char.IsWhiteSpace))
            {
                errors.Add(new ValidationError(
                    "password",
                    "PASSWORD_CONTAINS_WHITESPACES",
                    "Пароль не может содержать пробельные символы"));
            }
        }

        if (participants.Length > MaxInitialParticipants)
        {
            errors.Add(new ValidationError(
                "initialParticipants",
                "TOO_MANY_INITIAL_PARTICIPANTS",
                $"Передано слишком большое количество участников (максимум {MaxInitialParticipants})"));
        }

        if (participants.Any(string.IsNullOrWhiteSpace))
        {
            errors.Add(new ValidationError(
                "initialParticipants",
                "PARTICIPANT_NAME_REQUIRED",
                "Имя участника обязательно"));
        }
        else if (participants.Any(x => x.Length > MaxNameLength))
        {
            errors.Add(new ValidationError(
                "initialParticipants",
                "PARTICIPANT_NAME_TOO_LONG",
                $"Имя должно быть не длиннее {MaxNameLength} символов"));
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { normalized.CreatorName };
        if (!participants.Where(x => x.Length > 0).All(seen.Add))
        {
            errors.Add(new ValidationError(
                "initialParticipants",
                "EQUAL_PARTICIPANT_NAMES",
                "Имена участников не должны совпадать"));
        }

        return errors;
    }

    public static ValidationError? ValidateNewParticipant(
        string rawName,
        string rawCreatorName,
        IReadOnlyCollection<string> existingParticipants)
    {
        var name = rawName.Trim();
        if (name.Length == 0)
        {
            return null;
        }

        if (existingParticipants.Count >= MaxInitialParticipants)
        {
            return new ValidationError(
                "initialParticipants",
                "TOO_MANY_INITIAL_PARTICIPANTS",
                $"Нельзя добавить больше {MaxInitialParticipants} участников");
        }

        if (name.Length > MaxNameLength)
        {
            return new ValidationError(
                "initialParticipants",
                "PARTICIPANT_NAME_TOO_LONG",
                $"Имя должно быть не длиннее {MaxNameLength} символов");
        }

        if (string.Equals(name, rawCreatorName.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return new ValidationError(
                "initialParticipants",
                "EQUAL_PARTICIPANT_NAMES",
                "Вы уже указаны как создатель комнаты");
        }

        return existingParticipants.Contains(name, StringComparer.OrdinalIgnoreCase)
            ? new ValidationError(
                "initialParticipants",
                "EQUAL_PARTICIPANT_NAMES",
                $"«{name}» уже в списке")
            : null;
    }
}
