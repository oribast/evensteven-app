using Dapper;
using EvenSteven.Infrastructure.Storage.DbSession;
using EvenSteven.Infrastructure.Storage.Repositories.Interfaces;
using EvenSteven.Shared.Models;

namespace EvenSteven.Infrastructure.Storage.Repositories
{
    public class SqliteExpenseRepository(IDbSession dbSession) : IExpenseRepository
    {
        private const string ExpenseColumns = "Id, RoomId, PayerId, CreatedById, Amount, Note, IsReverted, RevertedBy, RevertedAt, CreatedAt";

        public async Task<Expense?> GetExpenseByIdAsync(Guid expenseId)
        {
            const string expenseSql = $"""
                                       SELECT {ExpenseColumns}
                                       FROM Expenses
                                       WHERE Id = @ExpenseId;
                                       """;

            const string entriesSql = """
                                      SELECT Id, ExpenseId, ParticipantId, Share
                                      FROM ExpenseEntries
                                      WHERE ExpenseId = @ExpenseId;
                                      """;

            var connection = await dbSession.GetConnectionAsync(CancellationToken.None);
            var expense = await connection.QueryFirstOrDefaultAsync<Expense>(expenseSql, new { ExpenseId = expenseId }, dbSession.Transaction);
            if (expense is null)
            {
                return null;
            }

            var entries = (await connection.QueryAsync<ExpenseEntry>(entriesSql, new { ExpenseId = expenseId }, dbSession.Transaction)).ToList();
            return expense with { Entries = entries };
        }

        public async Task<List<Expense>> GetAllExpensesByRoomIdAsync(Guid roomId)
        {
            const string expensesSql = $"""
                                        SELECT {ExpenseColumns}
                                        FROM Expenses
                                        WHERE RoomId = @RoomId
                                        ORDER BY CreatedAt, Id;
                                        """;

            const string entriesSql = """
                                      SELECT ee.Id, ee.ExpenseId, ee.ParticipantId, ee.Share
                                      FROM ExpenseEntries ee
                                      INNER JOIN Expenses e ON e.Id = ee.ExpenseId
                                      WHERE e.RoomId = @RoomId;
                                      """;

            var connection = await dbSession.GetConnectionAsync(CancellationToken.None);
            var expenses = (await connection.QueryAsync<Expense>(expensesSql, new { RoomId = roomId }, dbSession.Transaction)).ToList();
            if (expenses.Count == 0)
            {
                return expenses;
            }

            var entriesByExpense = (await connection.QueryAsync<ExpenseEntry>(entriesSql, new { RoomId = roomId }, dbSession.Transaction))
                .GroupBy(e => e.ExpenseId)
                .ToDictionary(g => g.Key, g => g.ToList());

            return
            [
                .. expenses.Select(expense =>
                    entriesByExpense.TryGetValue(expense.Id, out var entries)
                        ? expense with { Entries = entries }
                        : expense)
            ];
        }

        public async Task<Expense> CreateExpenseAsync(Guid roomId, Guid payerId, Guid createdById, long amount, string? note = null)
        {
            var expense = new Expense(
                Id: Guid.CreateVersion7(),
                RoomId: roomId,
                PayerId: payerId,
                CreatedById: createdById,
                Amount: amount,
                Note: note,
                IsReverted: false,
                RevertedBy: null,
                RevertedAt: null,
                CreatedAt: DateTimeOffset.UtcNow);

            const string sql = """
                               INSERT INTO Expenses (Id, RoomId, PayerId, CreatedById, Amount, Note, IsReverted, RevertedBy, RevertedAt, CreatedAt)
                               VALUES (@Id, @RoomId, @PayerId, @CreatedById, @Amount, @Note, @IsReverted, @RevertedBy, @RevertedAt, @CreatedAt);
                               """;

            var connection = await dbSession.GetConnectionAsync(CancellationToken.None);
            await connection.ExecuteAsync(sql, expense, dbSession.Transaction);

            return expense;
        }

        public async Task RevertExpenseByIdAsync(Guid expenseId, Guid revertedBy)
        {
            const string sql = """
                               UPDATE Expenses
                               SET IsReverted = 1,
                                   RevertedBy = @RevertedBy,
                                   RevertedAt = @RevertedAt
                               WHERE Id = @ExpenseId AND IsReverted = 0;
                               """;

            var connection = await dbSession.GetConnectionAsync(CancellationToken.None);
            await connection.ExecuteAsync(sql, new
            {
                ExpenseId = expenseId,
                RevertedBy = revertedBy,
                RevertedAt = DateTimeOffset.UtcNow
            }, dbSession.Transaction);
        }

        public async Task CreateExpenseEntriesAsync(Guid expenseId, Dictionary<Guid, long> shares)
        {
            const string sql = """
                               INSERT INTO ExpenseEntries (Id, ExpenseId, ParticipantId, Share)
                               VALUES (@Id, @ExpenseId, @ParticipantId, @Share);
                               """;

            var parameters = shares.Select(s => new
            {
                Id = Guid.CreateVersion7(),
                ExpenseId = expenseId,
                ParticipantId = s.Key,
                Share = s.Value
            });

            var connection = await dbSession.GetConnectionAsync(CancellationToken.None);
            bool ownsTransaction = dbSession.Transaction is null;
            if (ownsTransaction)
            {
                await dbSession.BeginTransactionAsync(CancellationToken.None);
            }

            try
            {
                await connection.ExecuteAsync(sql, parameters, dbSession.Transaction);
                if (ownsTransaction)
                {
                    await dbSession.CommitAsync(CancellationToken.None);
                }
            }
            catch
            {
                if (ownsTransaction)
                {
                    await dbSession.RollbackAsync(CancellationToken.None);
                }

                throw;
            }
        }

        public async Task<ExpenseEntry?> GetExpenseEntryByIdAsync(Guid expenseEntryId)
        {
            const string sql = """
                               SELECT Id, ExpenseId, ParticipantId, Share
                               FROM ExpenseEntries
                               WHERE Id = @ExpenseEntryId;
                               """;

            var connection = await dbSession.GetConnectionAsync(CancellationToken.None);
            return await connection.QueryFirstOrDefaultAsync<ExpenseEntry>(sql, new { ExpenseEntryId = expenseEntryId }, dbSession.Transaction);
        }

        public async Task<List<ExpenseEntry>> GetAllExpenseEntriesByExpenseIdAsync(Guid expenseId)
        {
            const string sql = """
                               SELECT Id, ExpenseId, ParticipantId, Share
                               FROM ExpenseEntries
                               WHERE ExpenseId = @ExpenseId;
                               """;

            var connection = await dbSession.GetConnectionAsync(CancellationToken.None);
            return [.. await connection.QueryAsync<ExpenseEntry>(sql, new { ExpenseId = expenseId }, dbSession.Transaction)];
        }

        public async Task<List<ExpenseEntry>> GetAllExpenseEntriesByParticipantIdAsync(Guid participantId)
        {
            const string sql = """
                               SELECT Id, ExpenseId, ParticipantId, Share
                               FROM ExpenseEntries
                               WHERE ParticipantId = @ParticipantId;
                               """;

            var connection = await dbSession.GetConnectionAsync(CancellationToken.None);
            return [.. await connection.QueryAsync<ExpenseEntry>(sql, new { ParticipantId = participantId }, dbSession.Transaction)];
        }
    }
}
