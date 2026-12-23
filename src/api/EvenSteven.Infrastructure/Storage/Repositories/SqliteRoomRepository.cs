using Dapper;
using EvenSteven.Infrastructure.Storage.DbSession;
using EvenSteven.Infrastructure.Storage.Repositories.Interfaces;
using EvenSteven.Shared.Models;

namespace EvenSteven.Infrastructure.Storage.Repositories
{
    public class SqliteRoomRepository(IDbSession dbSession) : IRoomRepository
    {
        private const string RoomColumns = "Id, Title, InviteCode, PasswordHash, Version, CreatedAt, UpdatedAt";

        public async Task<Room?> GetByIdAsync(Guid roomId, CancellationToken cancellationToken = default)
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

        public async Task<Room?> GetByInviteCodeAsync(string inviteCode, CancellationToken cancellationToken = default)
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

        public async Task<Room> CreateAsync(string title, string? passwordHash = null, CancellationToken cancellationToken = default)
        {
            var now = DateTimeOffset.UtcNow;
            var room = new Room(
                Id: Guid.CreateVersion7(),
                Title: title,
                InviteCode: CodeGenerator.Generate(10),
                PasswordHash: passwordHash,
                Version: 1,
                CreatedAt: now,
                UpdatedAt: now);

            const string sql = """
                               INSERT INTO Rooms (Id, Title, InviteCode, PasswordHash, Version, CreatedAt, UpdatedAt)
                               VALUES (@Id, @Title, @InviteCode, @PasswordHash, @Version, @CreatedAt, @UpdatedAt);
                               """;

            var connection = await dbSession.GetConnectionAsync(cancellationToken);

            var command = new CommandDefinition(sql, room, dbSession.Transaction, cancellationToken: cancellationToken);
            await connection.ExecuteAsync(command);

            return room;
        }

        public async Task UpdateTitleAsync(Guid roomId, string newTitle, CancellationToken cancellationToken = default)
        {
            const string sql = """
                               UPDATE Rooms
                               SET Title = @NewTitle,
                                   UpdatedAt = @UpdatedAt
                               WHERE Id = @RoomId;
                               """;

            var connection = await dbSession.GetConnectionAsync(cancellationToken);

            var command = new CommandDefinition(sql, new { RoomId = roomId, NewTitle = newTitle, UpdatedAt = DateTimeOffset.UtcNow }, dbSession.Transaction, cancellationToken: cancellationToken);
            await connection.ExecuteAsync(command);
        }

        public async Task UpdatePasswordHashAsync(Guid roomId, string? newPasswordHash, CancellationToken cancellationToken = default)
        {
            const string sql = """
                               UPDATE Rooms
                               SET PasswordHash = @NewPasswordHash,
                                   UpdatedAt = @UpdatedAt
                               WHERE Id = @RoomId;
                               """;

            var connection = await dbSession.GetConnectionAsync(cancellationToken);

            var command = new CommandDefinition(sql, new { RoomId = roomId, NewPasswordHash = newPasswordHash, UpdatedAt = DateTimeOffset.UtcNow }, dbSession.Transaction, cancellationToken: cancellationToken);
            await connection.ExecuteAsync(command);
        }

        public async Task IncreaseVersionAsync(Guid roomId, CancellationToken cancellationToken = default)
        {
            const string sql = """
                               UPDATE Rooms
                               SET Version = Version + 1,
                                   UpdatedAt = @UpdatedAt
                               WHERE Id = @RoomId;
                               """;

            var connection = await dbSession.GetConnectionAsync(cancellationToken);

            var command = new CommandDefinition(sql, new { RoomId = roomId, UpdatedAt = DateTimeOffset.UtcNow }, dbSession.Transaction, cancellationToken: cancellationToken);
            await connection.ExecuteAsync(command);
        }
    }
}
