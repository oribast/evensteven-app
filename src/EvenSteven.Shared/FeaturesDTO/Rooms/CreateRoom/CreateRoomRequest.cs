namespace EvenSteven.Shared.FeaturesDTO.Rooms.CreateRoom;

public sealed record CreateRoomRequest(
    string Title,
    string CreatorName,
    string? Password,
    string[]? InitialParticipants = null
);
