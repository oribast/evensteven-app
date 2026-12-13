namespace EvenSteven.Shared.Models
{
    public record Room(
        Guid Id,
        string Title,
        string InviteCode,
        string? PasswordHash,
        long Version,
        DateTimeOffset CreatedAt,
        DateTimeOffset UpdatedAt
    );
}
