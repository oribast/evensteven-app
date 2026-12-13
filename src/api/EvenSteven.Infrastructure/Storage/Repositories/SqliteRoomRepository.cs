using Dapper;
using EvenSteven.Infrastructure.Storage.ConnectionFactory;
using EvenSteven.Infrastructure.Storage.Repositories.Interfaces;
using EvenSteven.Shared.Models;

namespace EvenSteven.Infrastructure.Storage.Repositories
{
    public class SqliteRoomRepository(IDbConnectionFactory connectionFactory) : IRoomRepository
    {
        public async Task<Room?> GetRoomByIdAsync(Guid roomId)
        {
            const string sql = """
                               SELECT Id, Title, InviteCode, EditKey, PasswordHash, Version, CreatedAt, EditedAt
                               FROM Rooms
                               WHERE Id = @RoomId;
                               """;

            await using var connection = await connectionFactory.CreateOpenedConnectionAsync(CancellationToken.None);
            return await connection.QueryFirstOrDefaultAsync<Room>(sql, new { RoomId = roomId });
        }

        public async Task<Room?> GetRoomByInviteCodeAsync(string inviteCode)
        {
            const string sql = """
                               SELECT Id, Title, InviteCode, EditKey, PasswordHash, Version, CreatedAt, EditedAt
                               FROM Rooms
                               WHERE InviteCode = @InviteCode;
                               """;

            await using var connection = await connectionFactory.CreateOpenedConnectionAsync(CancellationToken.None);
            return await connection.QueryFirstOrDefaultAsync<Room>(sql, new { InviteCode = inviteCode });
        }

        public async Task<Room?> GetRoomByEditKeyAsync(Guid editKey)
        {
            const string sql = """
                               SELECT Id, Title, InviteCode, EditKey, PasswordHash, Version, CreatedAt, EditedAt
                               FROM Rooms
                               WHERE EditKey = @EditKey;
                               """;

            await using var connection = await connectionFactory.CreateOpenedConnectionAsync(CancellationToken.None);
            return await connection.QueryFirstOrDefaultAsync<Room>(sql, new { EditKey = editKey });
        }

        public async Task<Room> CreateRoomAsync(string title)
        {
            var now = DateTime.UtcNow;
            var room = new Room(
                Id: Guid.NewGuid(),
                Title: title,
                InviteCode: CodeGenerator.Generate(),
                EditKey: Guid.NewGuid(),
                PasswordHash: null,
                Version: 1,
                CreatedAt: now,
                EditedAt: now);

            const string sql = """
                               INSERT INTO Rooms (Id, Title, InviteCode, EditKey, PasswordHash, Version, CreatedAt, EditedAt)
                               VALUES (@Id, @Title, @InviteCode, @EditKey, @PasswordHash, @Version, @CreatedAt, @EditedAt);
                               """;

            await using var connection = await connectionFactory.CreateOpenedConnectionAsync(CancellationToken.None);
            await connection.ExecuteAsync(sql, room);

            return room;
        }

        public async Task UpdateRoomTitleAsync(Guid roomId, string newTitle)
        {
            const string sql = """
                               UPDATE Rooms
                               SET Title = @NewTitle,
                                   EditedAt = @EditedAt
                               WHERE Id = @RoomId;
                               """;

            await using var connection = await connectionFactory.CreateOpenedConnectionAsync(CancellationToken.None);
            await connection.ExecuteAsync(sql, new { RoomId = roomId, NewTitle = newTitle, EditedAt = DateTime.UtcNow });
        }

        public async Task IncreaseRoomVersionAsync(Guid roomId)
        {
            const string sql = """
                               UPDATE Rooms
                               SET Version = Version + 1,
                                   EditedAt = @EditedAt
                               WHERE Id = @RoomId;
                               """;

            await using var connection = await connectionFactory.CreateOpenedConnectionAsync(CancellationToken.None);
            await connection.ExecuteAsync(sql, new { RoomId = roomId, EditedAt = DateTime.UtcNow });
        }
    }
}
