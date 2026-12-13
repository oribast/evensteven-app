using Dapper;
using EvenSteven.Infrastructure.Storage.DbSession;
using EvenSteven.Infrastructure.Storage.Repositories.Interfaces;
using EvenSteven.Shared.Models;

namespace EvenSteven.Infrastructure.Storage.Repositories
{
    public class SqliteRoomRepository(IDbSession dbSession) : IRoomRepository
    {
        public async Task<Room?> GetRoomByIdAsync(Guid roomId)
        {
            const string sql = """
                               SELECT Id, Title, InviteCode, EditKey, PasswordHash, Version, CreatedAt, EditedAt
                               FROM Rooms
                               WHERE Id = @RoomId;
                               """;

            var connection = await dbSession.GetConnectionAsync(CancellationToken.None);
            return await connection.QueryFirstOrDefaultAsync<Room>(sql, new { RoomId = roomId }, dbSession.Transaction);
        }

        public async Task<Room?> GetRoomByInviteCodeAsync(string inviteCode)
        {
            const string sql = """
                               SELECT Id, Title, InviteCode, EditKey, PasswordHash, Version, CreatedAt, EditedAt
                               FROM Rooms
                               WHERE InviteCode = @InviteCode;
                               """;

            var connection = await dbSession.GetConnectionAsync(CancellationToken.None);
            return await connection.QueryFirstOrDefaultAsync<Room>(sql, new { InviteCode = inviteCode }, dbSession.Transaction);
        }

        public async Task<Room?> GetRoomByEditKeyAsync(Guid editKey)
        {
            const string sql = """
                               SELECT Id, Title, InviteCode, EditKey, PasswordHash, Version, CreatedAt, EditedAt
                               FROM Rooms
                               WHERE EditKey = @EditKey;
                               """;

            var connection = await dbSession.GetConnectionAsync(CancellationToken.None);
            return await connection.QueryFirstOrDefaultAsync<Room>(sql, new { EditKey = editKey }, dbSession.Transaction);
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

            var connection = await dbSession.GetConnectionAsync(CancellationToken.None);
            await connection.ExecuteAsync(sql, room, dbSession.Transaction);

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

            var connection = await dbSession.GetConnectionAsync(CancellationToken.None);
            await connection.ExecuteAsync(sql, new { RoomId = roomId, NewTitle = newTitle, EditedAt = DateTime.UtcNow }, dbSession.Transaction);
        }

        public async Task IncreaseRoomVersionAsync(Guid roomId)
        {
            const string sql = """
                               UPDATE Rooms
                               SET Version = Version + 1,
                                   EditedAt = @EditedAt
                               WHERE Id = @RoomId;
                               """;

            var connection = await dbSession.GetConnectionAsync(CancellationToken.None);
            await connection.ExecuteAsync(sql, new { RoomId = roomId, EditedAt = DateTime.UtcNow }, dbSession.Transaction);
        }
    }
}
