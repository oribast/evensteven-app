using Dapper;
using EvenSteven.Infrastructure.Storage.ConnectionFactory;
using EvenSteven.Infrastructure.Storage.Repositories.Interfaces;
using EvenSteven.Shared.Models;

namespace EvenSteven.Infrastructure.Storage.Repositories
{
    public class SqliteParticipantRepository(IDbConnectionFactory connectionFactory) : IParticipantRepository
    {
        private const string BalanceCtes = """
                                           WITH Shared AS (
                                               SELECT ee.ParticipantId, SUM(ee.Share) AS TotalShare
                                               FROM ExpenseEntries ee
                                               INNER JOIN Expenses e ON e.Id = ee.ExpenseId
                                               WHERE e.IsReverted = 0
                                               GROUP BY ee.ParticipantId
                                           ), Paid AS (
                                               SELECT PayerId, SUM(Amount) AS TotalPaid
                                               FROM Expenses
                                               WHERE IsReverted = 0
                                               GROUP BY PayerId
                                           )
                                           """;

        public async Task<Participant?> GetParticipantByIdAsync(Guid participantId)
        {
            const string sql = $"""
                                {BalanceCtes}
                                SELECT p.Id,
                                       p.RoomId,
                                       p.Name,
                                       p.ParticipantKey,
                                       p.IsDeleted,
                                       p.CreatedAt,
                                       (COALESCE(Paid.TotalPaid, 0) - COALESCE(Shared.TotalShare, 0)) AS Balance
                                FROM Participants AS p
                                LEFT JOIN Shared ON Shared.ParticipantId = p.Id
                                LEFT JOIN Paid ON Paid.PayerId = p.Id
                                WHERE p.Id = @ParticipantId;
                                """;

            await using var connection = await connectionFactory.CreateOpenedConnectionAsync(CancellationToken.None);
            return await connection.QueryFirstOrDefaultAsync<Participant>(sql, new { ParticipantId = participantId });
        }

        public async Task<List<Participant>> GetParticipantsByRoomIdAsync(Guid roomId)
        {
            const string sql = $"""
                                {BalanceCtes}
                                SELECT p.Id,
                                       p.RoomId,
                                       p.Name,
                                       p.ParticipantKey,
                                       p.IsDeleted,
                                       p.CreatedAt,
                                       (COALESCE(Paid.TotalPaid, 0) - COALESCE(Shared.TotalShare, 0)) AS Balance
                                FROM Participants AS p
                                LEFT JOIN Shared ON Shared.ParticipantId = p.Id
                                LEFT JOIN Paid ON Paid.PayerId = p.Id
                                WHERE p.RoomId = @RoomId
                                ORDER BY p.CreatedAt, p.Id;
                                """;

            await using var connection = await connectionFactory.CreateOpenedConnectionAsync(CancellationToken.None);
            return [.. await connection.QueryAsync<Participant>(sql, new { RoomId = roomId })];
        }

        public async Task<Participant> CreateParticipantAsync(Guid roomId, string name)
        {
            var participant = new Participant(
                Id: Guid.NewGuid(),
                RoomId: roomId,
                Name: name,
                ParticipantKey: CodeGenerator.Generate(),
                IsDeleted: false,
                CreatedAt: DateTime.UtcNow,
                Balance: 0);

            const string sql = """
                               INSERT INTO Participants (Id, RoomId, Name, ParticipantKey, IsDeleted, CreatedAt)
                               VALUES (@Id, @RoomId, @Name, @ParticipantKey, @IsDeleted, @CreatedAt);
                               """;

            await using var connection = await connectionFactory.CreateOpenedConnectionAsync(CancellationToken.None);
            await connection.ExecuteAsync(sql, participant);

            return participant;
        }

        public async Task UpdateParticipantNameAsync(Guid participantId, string newName)
        {
            const string sql = """
                               UPDATE Participants
                               SET Name = @NewName
                               WHERE Id = @ParticipantId;
                               """;

            await using var connection = await connectionFactory.CreateOpenedConnectionAsync(CancellationToken.None);
            await connection.ExecuteAsync(sql, new { ParticipantId = participantId, NewName = newName });
        }

        public async Task DeleteParticipantByIdAsync(Guid participantId)
        {
            const string checkHistorySql = """
                                           SELECT 1
                                           FROM Expenses
                                           WHERE PayerId = @ParticipantId OR RevertedBy = @ParticipantId
                                           UNION ALL
                                           SELECT 1
                                           FROM ExpenseEntries
                                           WHERE ParticipantId = @ParticipantId
                                           LIMIT 1;
                                           """;

            await using var connection = await connectionFactory.CreateOpenedConnectionAsync(CancellationToken.None);
            await using var transaction = await connection.BeginTransactionAsync();

            try
            {
                var hasHistory = await connection.ExecuteScalarAsync<int?>(
                    checkHistorySql,
                    new { ParticipantId = participantId },
                    transaction) != null;

                string deleteSql = hasHistory
                    ? """
                      UPDATE Participants
                      SET IsDeleted = 1
                      WHERE Id = @ParticipantId;
                      """
                    : """
                      DELETE FROM Participants
                      WHERE Id = @ParticipantId;
                      """;

                await connection.ExecuteAsync(deleteSql, new { ParticipantId = participantId }, transaction);
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}
