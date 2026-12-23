using EvenSteven.Shared.Models;

namespace EvenSteven.Infrastructure.Storage.Repositories.Interfaces
{
    public interface IExpenseRepository
    {
        Task<Expense?> GetByIdAsync(Guid expenseId, CancellationToken cancellationToken = default);
        Task<List<Expense>> GetAllByRoomIdAsync(Guid roomId, CancellationToken cancellationToken = default);
        Task<Expense> CreateAsync(Guid roomId, Guid payerId, Guid createdById, long amount, string? note = null, CancellationToken cancellationToken = default);
        Task RevertByIdAsync(Guid expenseId, Guid revertedById, CancellationToken cancellationToken = default);
        Task CreateEntriesAsync(Guid expenseId, Dictionary<Guid, long> shares, CancellationToken cancellationToken = default);
        Task<ExpenseEntry?> GetEntryByIdAsync(Guid expenseEntryId, CancellationToken cancellationToken = default);
        Task<List<ExpenseEntry>> GetAllEntriesByExpenseIdAsync(Guid expenseId, CancellationToken cancellationToken = default);
        Task<List<ExpenseEntry>> GetAllEntriesByParticipantIdAsync(Guid participantId, CancellationToken cancellationToken = default);
    }
}
