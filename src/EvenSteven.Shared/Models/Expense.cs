namespace EvenSteven.Shared.Models
{
    public record Expense(
        Guid Id,
        Guid RoomId,
        Guid PayerId,
        Guid CreatedById,
        long Amount,
        string? Note,
        bool IsReverted,
        Guid? RevertedBy,
        DateTimeOffset? RevertedAt,
        DateTimeOffset CreatedAt
    )
    {
        public List<ExpenseEntry> Entries { get; init; } = [];
    }
}
