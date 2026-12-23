using EvenSteven.Shared.Models;

namespace EvenSteven.Infrastructure.Storage.Repositories.Interfaces
{
    public interface IExpenseRepository
    {
        Task<Expense?> GetExpenseByIdAsync(Guid expenseId, CancellationToken cancellationToken = default);
        Task<List<Expense>> GetAllExpensesByRoomIdAsync(Guid roomId, CancellationToken cancellationToken = default);
        Task<Expense> CreateExpenseAsync(Guid roomId, Guid payerId, Guid createdById, long amount, string? note = null, CancellationToken cancellationToken = default);
        Task RevertExpenseByIdAsync(Guid expenseId, Guid revertedById, CancellationToken cancellationToken = default);
        Task CreateExpenseEntriesAsync(Guid expenseId, Dictionary<Guid, long> shares, CancellationToken cancellationToken = default);
        Task<ExpenseEntry?> GetExpenseEntryByIdAsync(Guid expenseEntryId, CancellationToken cancellationToken = default);
        Task<List<ExpenseEntry>> GetAllExpenseEntriesByExpenseIdAsync(Guid expenseId, CancellationToken cancellationToken = default);
        Task<List<ExpenseEntry>> GetAllExpenseEntriesByParticipantIdAsync(Guid participantId, CancellationToken cancellationToken = default);
    }
}
