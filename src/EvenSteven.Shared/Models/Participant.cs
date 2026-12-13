namespace EvenSteven.Shared.Models
{
    public record Participant(
        Guid Id,
        Guid RoomId,
        string Name,
        ParticipantRole Role,
        string? PairCode,
        DateTimeOffset? PairCodeExpiresAt,
        bool IsDeleted,
        DateTimeOffset CreatedAt,
        long Balance = 0,
        bool IsClaimed = false
    );
}
