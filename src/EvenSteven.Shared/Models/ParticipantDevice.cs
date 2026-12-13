namespace EvenSteven.Shared.Models
{
    public record ParticipantDevice(
        Guid ParticipantId,
        string DeviceTokenHash,
        Guid RoomId,
        DateTimeOffset CreatedAt
    );
}
