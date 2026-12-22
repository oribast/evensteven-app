using Dapper;
using EvenSteven.Infrastructure.Storage.DbSession;
using EvenSteven.Infrastructure.Storage.Repositories.Interfaces;
using EvenSteven.Shared.Models;

namespace EvenSteven.Infrastructure.Storage.Repositories
{
    public class SqliteRoomRepository(IDbSession dbSession) : IRoomRepository
    {
        private const string RoomColumns = "Id, Title, InviteCode, PasswordHash, Version, CreatedAt, EditedAt";

        public async Task<Room?> GetRoomByIdAsync(Guid roomId, CancellationToken cancellationToken = default)
        {
            const string sql = $"""
                                SELECT {RoomColumns}
                                FROM Rooms
                                WHERE Id = @RoomId;
                                """;

            var connection = await dbSession.GetConnectionAsync(cancellationToken);

            var command = new CommandDefinition(sql, new { RoomId = roomId }, dbSession.Transaction, cancellationToken: cancellationToken);
            return await connection.QueryFirstOrDefaultAsync<Room>(command);
        }

        public async Task<Room?> GetRoomByInviteCodeAsync(string inviteCode, CancellationToken cancellationToken = default)
        {
            const string sql = $"""
                                SELECT {RoomColumns}
                                FROM Rooms
                                WHERE InviteCode = @InviteCode;
                                """;

            var connection = await dbSession.GetConnectionAsync(cancellationToken);

            var command = new CommandDefinition(sql, new { InviteCode = inviteCode }, dbSession.Transaction, cancellationToken: cancellationToken);
            return await connection.QueryFirstOrDefaultAsync<Room>(command);
        }

        public async Task<Room> CreateRoomAsync(string title, string? passwordHash = null, CancellationToken cancellationToken = default)
        {
            var now = DateTimeOffset.UtcNow;
            var room = new Room(
                Id: Guid.CreateVersion7(),
                Title: title,
                InviteCode: CodeGenerator.Generate(10),
                PasswordHash: passwordHash,
                Version: 1,
                CreatedAt: now,
                EditedAt: now);

            const string sql = """
                               INSERT INTO Rooms (Id, Title, InviteCode, PasswordHash, Version, CreatedAt, EditedAt)
                               VALUES (@Id, @Title, @InviteCode, @PasswordHash, @Version, @CreatedAt, @EditedAt);
                               """;

            var connection = await dbSession.GetConnectionAsync(cancellationToken);

            var command = new CommandDefinition(sql, room, dbSession.Transaction, cancellationToken: cancellationToken);
            await connection.ExecuteAsync(command);

            return room;
        }

        public async Task UpdateRoomTitleAsync(Guid roomId, string newTitle, CancellationToken cancellationToken = default)
        {
            const string sql = """
                               UPDATE Rooms
                               SET Title = @NewTitle,
                                   EditedAt = @EditedAt
                               WHERE Id = @RoomId;
                               """;

            var connection = await dbSession.GetConnectionAsync(cancellationToken);

            var command = new CommandDefinition(sql, new { RoomId = roomId, NewTitle = newTitle, EditedAt = DateTimeOffset.UtcNow }, dbSession.Transaction, cancellationToken: cancellationToken);
            await connection.ExecuteAsync(command);
        }

        public async Task UpdatePasswordHashAsync(Guid roomId, string? passwordHash, CancellationToken cancellationToken = default)
        {
            const string sql = """
                               UPDATE Rooms
                               SET PasswordHash = @PasswordHash,
                                   EditedAt = @EditedAt
                               WHERE Id = @RoomId;
                               """;

            var connection = await dbSession.GetConnectionAsync(cancellationToken);

            var command = new CommandDefinition(sql, new { RoomId = roomId, PasswordHash = passwordHash, EditedAt = DateTimeOffset.UtcNow }, dbSession.Transaction, cancellationToken: cancellationToken);
            await connection.ExecuteAsync(command);
        }

        public async Task IncreaseRoomVersionAsync(Guid roomId, CancellationToken cancellationToken = default)
        {
            const string sql = """
                               UPDATE Rooms
                               SET Version = Version + 1,
                                   EditedAt = @EditedAt
                               WHERE Id = @RoomId;
                               """;

            var connection = await dbSession.GetConnectionAsync(cancellationToken);

            var command = new CommandDefinition(sql, new { RoomId = roomId, EditedAt = DateTimeOffset.UtcNow }, dbSession.Transaction, cancellationToken: cancellationToken);
            await connection.ExecuteAsync(command);
        }
    }
}
