using Dapper;
using EvenSteven.Infrastructure.Storage.DbSession;
using EvenSteven.Infrastructure.Storage.Repositories.Interfaces;
using EvenSteven.Shared.Models;

namespace EvenSteven.Infrastructure.Storage.Repositories
{
    public class SqliteExpenseRepository(IDbSession dbSession) : IExpenseRepository
    {
        private const string ExpenseColumns = "Id, RoomId, PayerId, CreatedById, Amount, Note, IsReverted, RevertedById, RevertedAt, CreatedAt";

        public async Task<Expense?> GetExpenseByIdAsync(Guid expenseId, CancellationToken cancellationToken = default)
        {
            const string expenseSql = $"""
                                       SELECT {ExpenseColumns}
                                       FROM Expenses
                                       WHERE Id = @ExpenseId;
                                       """;

            var connection = await dbSession.GetConnectionAsync(cancellationToken);

            var expenseCommand = new CommandDefinition(expenseSql, new { ExpenseId = expenseId }, dbSession.Transaction, cancellationToken: cancellationToken);
            var expense = await connection.QueryFirstOrDefaultAsync<Expense>(expenseCommand);

            if (expense is null)
            {
                return null;
            }

            var entries = await GetAllExpenseEntriesByExpenseIdAsync(expenseId, cancellationToken);
            return expense with { Entries = entries };
        }

        public async Task<List<Expense>> GetAllExpensesByRoomIdAsync(Guid roomId, CancellationToken cancellationToken = default)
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

            var connection = await dbSession.GetConnectionAsync(cancellationToken);

            var expensesCommand = new CommandDefinition(expensesSql, new { RoomId = roomId }, dbSession.Transaction, cancellationToken: cancellationToken);
            var expenses = (await connection.QueryAsync<Expense>(expensesCommand)).ToList();

            if (expenses.Count == 0)
            {
                return expenses;
            }

            var entriesCommand = new CommandDefinition(entriesSql, new { RoomId = roomId }, dbSession.Transaction, cancellationToken: cancellationToken);
            var entriesByExpense = (await connection.QueryAsync<ExpenseEntry>(entriesCommand))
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

        public async Task<Expense> CreateExpenseAsync(Guid roomId, Guid payerId, Guid createdById, long amount, string? note = null, CancellationToken cancellationToken = default)
        {
            var expense = new Expense(
                Id: Guid.CreateVersion7(),
                RoomId: roomId,
                PayerId: payerId,
                CreatedById: createdById,
                Amount: amount,
                Note: note,
                IsReverted: false,
                RevertedById: null,
                RevertedAt: null,
                CreatedAt: DateTimeOffset.UtcNow);

            const string sql = """
                               INSERT INTO Expenses (Id, RoomId, PayerId, CreatedById, Amount, Note, IsReverted, RevertedById, RevertedAt, CreatedAt)
                               VALUES (@Id, @RoomId, @PayerId, @CreatedById, @Amount, @Note, @IsReverted, @RevertedById, @RevertedAt, @CreatedAt);
                               """;

            var connection = await dbSession.GetConnectionAsync(cancellationToken);

            var command = new CommandDefinition(sql, expense, dbSession.Transaction, cancellationToken: cancellationToken);
            await connection.ExecuteAsync(command);

            return expense;
        }

        public async Task RevertExpenseByIdAsync(Guid expenseId, Guid revertedById, CancellationToken cancellationToken = default)
        {
            const string sql = """
                               UPDATE Expenses
                               SET IsReverted = 1,
                                   RevertedById = @RevertedById,
                                   RevertedAt = @RevertedAt
                               WHERE Id = @ExpenseId AND IsReverted = 0;
                               """;

            var connection = await dbSession.GetConnectionAsync(cancellationToken);

            var command = new CommandDefinition(sql, new
            {
                ExpenseId = expenseId,
                RevertedById = revertedById,
                RevertedAt = DateTimeOffset.UtcNow
            }, dbSession.Transaction, cancellationToken: cancellationToken);
            await connection.ExecuteAsync(command);
        }

        public async Task CreateExpenseEntriesAsync(Guid expenseId, Dictionary<Guid, long> shares, CancellationToken cancellationToken = default)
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

            var connection = await dbSession.GetConnectionAsync(cancellationToken);
            bool ownsTransaction = dbSession.Transaction is null;
            if (ownsTransaction)
            {
                await dbSession.BeginTransactionAsync(cancellationToken);
            }

            try
            {
                var command = new CommandDefinition(sql, parameters, dbSession.Transaction, cancellationToken: cancellationToken);
                await connection.ExecuteAsync(command);

                if (ownsTransaction)
                {
                    await dbSession.CommitAsync(cancellationToken);
                }
            }
            catch
            {
                if (ownsTransaction)
                {
                    await dbSession.RollbackAsync(cancellationToken);
                }

                throw;
            }
        }

        public async Task<ExpenseEntry?> GetExpenseEntryByIdAsync(Guid expenseEntryId, CancellationToken cancellationToken = default)
        {
            const string sql = """
                               SELECT Id, ExpenseId, ParticipantId, Share
                               FROM ExpenseEntries
                               WHERE Id = @ExpenseEntryId;
                               """;

            var connection = await dbSession.GetConnectionAsync(cancellationToken);

            var command = new CommandDefinition(sql, new { ExpenseEntryId = expenseEntryId }, dbSession.Transaction, cancellationToken: cancellationToken);
            return await connection.QueryFirstOrDefaultAsync<ExpenseEntry>(command);
        }

        public async Task<List<ExpenseEntry>> GetAllExpenseEntriesByExpenseIdAsync(Guid expenseId, CancellationToken cancellationToken = default)
        {
            const string sql = """
                               SELECT Id, ExpenseId, ParticipantId, Share
                               FROM ExpenseEntries
                               WHERE ExpenseId = @ExpenseId;
                               """;

            var connection = await dbSession.GetConnectionAsync(cancellationToken);

            var command = new CommandDefinition(sql, new { ExpenseId = expenseId }, dbSession.Transaction, cancellationToken: cancellationToken);
            return [.. await connection.QueryAsync<ExpenseEntry>(command)];
        }

        public async Task<List<ExpenseEntry>> GetAllExpenseEntriesByParticipantIdAsync(Guid participantId, CancellationToken cancellationToken = default)
        {
            const string sql = """
                               SELECT Id, ExpenseId, ParticipantId, Share
                               FROM ExpenseEntries
                               WHERE ParticipantId = @ParticipantId;
                               """;

            var connection = await dbSession.GetConnectionAsync(cancellationToken);

            var command = new CommandDefinition(sql, new { ParticipantId = participantId }, dbSession.Transaction, cancellationToken: cancellationToken);
            return [.. await connection.QueryAsync<ExpenseEntry>(command)];
        }
    }
}
