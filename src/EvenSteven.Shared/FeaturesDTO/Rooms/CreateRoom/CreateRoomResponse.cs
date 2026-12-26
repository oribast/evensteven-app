using EvenSteven.Shared.Models;

namespace EvenSteven.Shared.FeaturesDTO.Rooms.CreateRoom;

public sealed record CreateRoomResponse(
    string InviteCode,
    Guid RoomId,
    Guid MyParticipantId,
    ParticipantRole Role,
    long Version
);
