using Dapper;
using EvenSteven.Infrastructure.Storage.DbSession;
using EvenSteven.Infrastructure.Storage.Repositories.Interfaces;
using EvenSteven.Shared.Models;

namespace EvenSteven.Infrastructure.Storage.Repositories
{
    public class SqliteParticipantRepository(IDbSession dbSession) : IParticipantRepository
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

        private const string ParticipantSelectColumns = """
                                                        p.Id,
                                                        p.RoomId,
                                                        p.Name,
                                                        p.Role,
                                                        p.PairCode,
                                                        p.PairCodeExpiresAt,
                                                        p.IsDeleted,
                                                        p.CreatedAt,
                                                        (COALESCE(Paid.TotalPaid, 0) - COALESCE(Shared.TotalShare, 0)) AS Balance,
                                                        EXISTS (SELECT 1 FROM ParticipantDevices pd WHERE pd.ParticipantId = p.Id) AS IsClaimed
                                                        """;

        private const string ParticipantFromWithBalance = """
                                                          FROM Participants AS p
                                                          LEFT JOIN Shared ON Shared.ParticipantId = p.Id
                                                          LEFT JOIN Paid ON Paid.PayerId = p.Id
                                                          """;

        public async Task<Participant?> GetParticipantByIdAsync(Guid participantId)
        {
            const string sql = $"""
                                {BalanceCtes}
                                SELECT {ParticipantSelectColumns}
                                {ParticipantFromWithBalance}
                                WHERE p.Id = @ParticipantId;
                                """;

            var connection = await dbSession.GetConnectionAsync(CancellationToken.None);
            return await connection.QueryFirstOrDefaultAsync<Participant>(sql, new { ParticipantId = participantId }, dbSession.Transaction);
        }

        public async Task<List<Participant>> GetParticipantsByRoomIdAsync(Guid roomId)
        {
            const string sql = $"""
                                {BalanceCtes}
                                SELECT {ParticipantSelectColumns}
                                {ParticipantFromWithBalance}
                                WHERE p.RoomId = @RoomId
                                ORDER BY p.CreatedAt, p.Id;
                                """;

            var connection = await dbSession.GetConnectionAsync(CancellationToken.None);
            return [.. await connection.QueryAsync<Participant>(sql, new { RoomId = roomId }, dbSession.Transaction)];
        }

        public async Task<Participant?> GetParticipantByRoomAndDeviceHashAsync(Guid roomId, string deviceTokenHash)
        {
            const string sql = $"""
                                {BalanceCtes}
                                SELECT {ParticipantSelectColumns}
                                {ParticipantFromWithBalance}
                                INNER JOIN ParticipantDevices pd ON pd.ParticipantId = p.Id
                                WHERE pd.RoomId = @RoomId
                                  AND pd.DeviceTokenHash = @DeviceTokenHash
                                  AND p.IsDeleted = 0;
                                """;

            var connection = await dbSession.GetConnectionAsync(CancellationToken.None);
            return await connection.QueryFirstOrDefaultAsync<Participant>(
                sql,
                new { RoomId = roomId, DeviceTokenHash = deviceTokenHash },
                dbSession.Transaction);
        }

        public async Task<Participant> CreateParticipantAsync(Guid roomId, string name, ParticipantRole role = ParticipantRole.Member)
        {
            var participant = new Participant(
                Id: Guid.CreateVersion7(),
                RoomId: roomId,
                Name: name,
                Role: role,
                PairCode: null,
                PairCodeExpiresAt: null,
                IsDeleted: false,
                CreatedAt: DateTimeOffset.UtcNow);

            const string sql = """
                               INSERT INTO Participants (Id, RoomId, Name, Role, PairCode, PairCodeExpiresAt, IsDeleted, CreatedAt)
                               VALUES (@Id, @RoomId, @Name, @Role, @PairCode, @PairCodeExpiresAt, @IsDeleted, @CreatedAt);
                               """;

            var connection = await dbSession.GetConnectionAsync(CancellationToken.None);
            await connection.ExecuteAsync(sql, participant, dbSession.Transaction);

            return participant;
        }

        public async Task UpdateParticipantNameAsync(Guid participantId, string newName)
        {
            const string sql = """
                               UPDATE Participants
                               SET Name = @NewName
                               WHERE Id = @ParticipantId;
                               """;

            var connection = await dbSession.GetConnectionAsync(CancellationToken.None);
            await connection.ExecuteAsync(sql, new { ParticipantId = participantId, NewName = newName }, dbSession.Transaction);
        }

        public async Task SetPairCodeAsync(Guid participantId, string pairCode, DateTimeOffset expiresAt)
        {
            const string sql = """
                               UPDATE Participants
                               SET PairCode = @PairCode,
                                   PairCodeExpiresAt = @ExpiresAt
                               WHERE Id = @ParticipantId;
                               """;

            var connection = await dbSession.GetConnectionAsync(CancellationToken.None);
            await connection.ExecuteAsync(
                sql,
                new { ParticipantId = participantId, PairCode = pairCode, ExpiresAt = expiresAt.ToUniversalTime() },
                dbSession.Transaction);
        }

        public async Task<Participant?> ValidatePairCodeAsync(Guid roomId, Guid participantId, string pairCode, DateTimeOffset nowUtc)
        {
            const string sql = $"""
                                {BalanceCtes}
                                SELECT {ParticipantSelectColumns}
                                {ParticipantFromWithBalance}
                                WHERE p.RoomId = @RoomId
                                  AND p.Id = @ParticipantId
                                  AND p.PairCode = @PairCode
                                  AND p.PairCodeExpiresAt IS NOT NULL
                                  AND p.PairCodeExpiresAt > @NowUtc
                                  AND p.IsDeleted = 0;
                                """;

            var connection = await dbSession.GetConnectionAsync(CancellationToken.None);
            return await connection.QueryFirstOrDefaultAsync<Participant>(
                sql,
                new { RoomId = roomId, ParticipantId = participantId, PairCode = pairCode, NowUtc = nowUtc.ToUniversalTime() },
                dbSession.Transaction);
        }

        public async Task ClearPairCodeAsync(Guid participantId)
        {
            const string sql = """
                               UPDATE Participants
                               SET PairCode = NULL,
                                   PairCodeExpiresAt = NULL
                               WHERE Id = @ParticipantId;
                               """;

            var connection = await dbSession.GetConnectionAsync(CancellationToken.None);
            await connection.ExecuteAsync(sql, new { ParticipantId = participantId }, dbSession.Transaction);
        }

        public async Task DeleteParticipantByIdAsync(Guid participantId)
        {
            const string checkHistorySql = """
                                           SELECT 1
                                           FROM Expenses
                                           WHERE PayerId = @ParticipantId
                                              OR CreatedById = @ParticipantId
                                              OR RevertedBy = @ParticipantId
                                           UNION ALL
                                           SELECT 1
                                           FROM ExpenseEntries
                                           WHERE ParticipantId = @ParticipantId
                                           LIMIT 1;
                                           """;

            var connection = await dbSession.GetConnectionAsync(CancellationToken.None);
            bool ownsTransaction = dbSession.Transaction is null;
            if (ownsTransaction)
            {
                await dbSession.BeginTransactionAsync(CancellationToken.None);
            }

            try
            {
                var hasHistory = await connection.ExecuteScalarAsync<int?>(
                    checkHistorySql,
                    new { ParticipantId = participantId },
                    dbSession.Transaction) != null;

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

                await connection.ExecuteAsync(deleteSql, new { ParticipantId = participantId }, dbSession.Transaction);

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
    }
}
