using Dapper;
using EvenSteven.Infrastructure.Storage.DbSession;
using EvenSteven.Infrastructure.Storage.Repositories.Interfaces;
using EvenSteven.Shared.Models;

namespace EvenSteven.Infrastructure.Storage.Repositories
{
    public class SqliteParticipantDeviceRepository(IDbSession dbSession) : IParticipantDeviceRepository
    {
        private const string DeviceColumns = "ParticipantId, DeviceTokenHash, RoomId, CreatedAt";

        public async Task<ParticipantDevice> AddAsync(Guid participantId, string deviceTokenHash, Guid roomId, CancellationToken cancellationToken = default)
        {
            var device = new ParticipantDevice(
                ParticipantId: participantId,
                DeviceTokenHash: deviceTokenHash,
                RoomId: roomId,
                CreatedAt: DateTimeOffset.UtcNow);

            const string sql = $"""
                               INSERT INTO ParticipantDevices ({DeviceColumns})
                               VALUES (@ParticipantId, @DeviceTokenHash, @RoomId, @CreatedAt);
                               """;

            var connection = await dbSession.GetConnectionAsync(cancellationToken);

            var command = new CommandDefinition(sql, device, dbSession.Transaction, cancellationToken: cancellationToken);
            await connection.ExecuteAsync(command);

            return device;
        }

        public async Task<ParticipantDevice?> GetByRoomAndDeviceHashAsync(Guid roomId, string deviceTokenHash, CancellationToken cancellationToken = default)
        {
            const string sql = $"""
                                SELECT {DeviceColumns}
                                FROM ParticipantDevices
                                WHERE RoomId = @RoomId AND DeviceTokenHash = @DeviceTokenHash;
                                """;

            var connection = await dbSession.GetConnectionAsync(cancellationToken);

            var command = new CommandDefinition(sql, new { RoomId = roomId, DeviceTokenHash = deviceTokenHash }, dbSession.Transaction, cancellationToken: cancellationToken);
            return await connection.QueryFirstOrDefaultAsync<ParticipantDevice>(command);
        }

        public async Task<List<ParticipantDevice>> GetAllByParticipantIdAsync(Guid participantId, CancellationToken cancellationToken = default)
        {
            const string sql = $"""
                                SELECT {DeviceColumns}
                                FROM ParticipantDevices
                                WHERE ParticipantId = @ParticipantId
                                ORDER BY CreatedAt, DeviceTokenHash;
                                """;

            var connection = await dbSession.GetConnectionAsync(cancellationToken);

            var command = new CommandDefinition(sql, new { ParticipantId = participantId }, dbSession.Transaction, cancellationToken: cancellationToken);
            return [.. await connection.QueryAsync<ParticipantDevice>(command)];
        }

        public async Task<bool> HasDevicesAsync(Guid participantId, CancellationToken cancellationToken = default)
        {
            const string sql = """
                               SELECT EXISTS (
                                   SELECT 1
                                   FROM ParticipantDevices
                                   WHERE ParticipantId = @ParticipantId
                               );
                               """;

            var connection = await dbSession.GetConnectionAsync(cancellationToken);

            var command = new CommandDefinition(sql, new { ParticipantId = participantId }, dbSession.Transaction, cancellationToken: cancellationToken);
            return await connection.ExecuteScalarAsync<bool>(command);
        }

        public async Task DeleteByRoomAndDeviceHashAsync(Guid roomId, string deviceTokenHash, CancellationToken cancellationToken = default)
        {
            const string sql = """
                               DELETE FROM ParticipantDevices
                               WHERE RoomId = @RoomId AND DeviceTokenHash = @DeviceTokenHash;
                               """;

            var connection = await dbSession.GetConnectionAsync(cancellationToken);

            var command = new CommandDefinition(sql, new { RoomId = roomId, DeviceTokenHash = deviceTokenHash }, dbSession.Transaction, cancellationToken: cancellationToken);
            await connection.ExecuteAsync(command);
        }

        public async Task DeleteByParticipantIdAsync(Guid participantId, CancellationToken cancellationToken = default)
        {
            const string sql = """
                               DELETE FROM ParticipantDevices
                               WHERE ParticipantId = @ParticipantId;
                               """;

            var connection = await dbSession.GetConnectionAsync(cancellationToken);

            var command = new CommandDefinition(sql, new { ParticipantId = participantId }, dbSession.Transaction, cancellationToken: cancellationToken);
            await connection.ExecuteAsync(command);
        }
    }
}
