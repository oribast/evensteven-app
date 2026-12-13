using Dapper;
using EvenSteven.Infrastructure.Storage.DbSession;
using EvenSteven.Infrastructure.Storage.Repositories.Interfaces;
using EvenSteven.Shared.Models;

namespace EvenSteven.Infrastructure.Storage.Repositories
{
    public class SqliteParticipantDeviceRepository(IDbSession dbSession) : IParticipantDeviceRepository
    {
        private const string DeviceColumns = "ParticipantId, DeviceTokenHash, RoomId, CreatedAt";

        public async Task<ParticipantDevice> AddAsync(Guid participantId, string deviceTokenHash, Guid roomId)
        {
            var device = new ParticipantDevice(
                ParticipantId: participantId,
                DeviceTokenHash: deviceTokenHash,
                RoomId: roomId,
                CreatedAt: DateTimeOffset.UtcNow);

            const string sql = """
                               INSERT INTO ParticipantDevices (ParticipantId, DeviceTokenHash, RoomId, CreatedAt)
                               VALUES (@ParticipantId, @DeviceTokenHash, @RoomId, @CreatedAt);
                               """;

            var connection = await dbSession.GetConnectionAsync(CancellationToken.None);
            await connection.ExecuteAsync(sql, device, dbSession.Transaction);

            return device;
        }

        public async Task<ParticipantDevice?> GetByRoomAndDeviceHashAsync(Guid roomId, string deviceTokenHash)
        {
            const string sql = $"""
                                SELECT {DeviceColumns}
                                FROM ParticipantDevices
                                WHERE RoomId = @RoomId AND DeviceTokenHash = @DeviceTokenHash;
                                """;

            var connection = await dbSession.GetConnectionAsync(CancellationToken.None);
            return await connection.QueryFirstOrDefaultAsync<ParticipantDevice>(
                sql,
                new { RoomId = roomId, DeviceTokenHash = deviceTokenHash },
                dbSession.Transaction);
        }

        public async Task<List<ParticipantDevice>> GetByParticipantIdAsync(Guid participantId)
        {
            const string sql = $"""
                                SELECT {DeviceColumns}
                                FROM ParticipantDevices
                                WHERE ParticipantId = @ParticipantId
                                ORDER BY CreatedAt, DeviceTokenHash;
                                """;

            var connection = await dbSession.GetConnectionAsync(CancellationToken.None);
            return [.. await connection.QueryAsync<ParticipantDevice>(sql, new { ParticipantId = participantId }, dbSession.Transaction)];
        }

        public async Task<bool> HasDevicesAsync(Guid participantId)
        {
            const string sql = """
                               SELECT EXISTS (
                                   SELECT 1
                                   FROM ParticipantDevices
                                   WHERE ParticipantId = @ParticipantId
                               );
                               """;

            var connection = await dbSession.GetConnectionAsync(CancellationToken.None);
            return await connection.ExecuteScalarAsync<bool>(sql, new { ParticipantId = participantId }, dbSession.Transaction);
        }

        public async Task DeleteByRoomAndDeviceHashAsync(Guid roomId, string deviceTokenHash)
        {
            const string sql = """
                               DELETE FROM ParticipantDevices
                               WHERE RoomId = @RoomId AND DeviceTokenHash = @DeviceTokenHash;
                               """;

            var connection = await dbSession.GetConnectionAsync(CancellationToken.None);
            await connection.ExecuteAsync(
                sql,
                new { RoomId = roomId, DeviceTokenHash = deviceTokenHash },
                dbSession.Transaction);
        }

        public async Task DeleteByParticipantIdAsync(Guid participantId)
        {
            const string sql = """
                               DELETE FROM ParticipantDevices
                               WHERE ParticipantId = @ParticipantId;
                               """;

            var connection = await dbSession.GetConnectionAsync(CancellationToken.None);
            await connection.ExecuteAsync(sql, new { ParticipantId = participantId }, dbSession.Transaction);
        }
    }
}
