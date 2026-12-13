using EvenSteven.Shared.Models;

namespace EvenSteven.RepositoryTests
{
    public class SqliteRoomRepositoryTests(SqliteClassFixture fixture) : IAsyncLifetime, IClassFixture<SqliteClassFixture>
    {
        private Room _seededRoom = null!;

        public async ValueTask InitializeAsync()
        {
            _seededRoom = await fixture.RoomRepository.CreateRoomAsync("Seeded Room");
        }

        public async ValueTask DisposeAsync()
        {
            await fixture.Database.ResetAsync();
        }

        [Fact]
        public async Task CreateRoomAsync_ValidTitle_CreatesAndReturnsRoom()
        {
            var created = await fixture.RoomRepository.CreateRoomAsync("Trip to Rome");

            var fetched = await fixture.RoomRepository.GetRoomByIdAsync(created.Id);

            Assert.NotNull(fetched);
            Assert.Equal(created, fetched);
            Assert.Equal("Trip to Rome", fetched.Title);
            Assert.Null(fetched.PasswordHash);
            Assert.Equal(1, fetched.Version);
            Assert.False(string.IsNullOrWhiteSpace(fetched.InviteCode));
            Assert.Equal(TimeSpan.Zero, fetched.CreatedAt.Offset);
            Assert.Equal(TimeSpan.Zero, fetched.EditedAt.Offset);
        }

        [Fact]
        public async Task CreateRoomAsync_WithPasswordHash_PersistsPasswordHash()
        {
            var created = await fixture.RoomRepository.CreateRoomAsync("Secret Room", "hashed-password");

            var fetched = await fixture.RoomRepository.GetRoomByIdAsync(created.Id);

            Assert.NotNull(fetched);
            Assert.Equal("hashed-password", fetched.PasswordHash);
        }

        [Fact]
        public async Task GetRoomByIdAsync_NonExistingId_ReturnsNull()
        {
            var room = await fixture.RoomRepository.GetRoomByIdAsync(Guid.NewGuid());

            Assert.Null(room);
        }

        [Fact]
        public async Task GetRoomByInviteCodeAsync_ExistingInviteCode_ReturnsRoom()
        {
            var room = await fixture.RoomRepository.GetRoomByInviteCodeAsync(_seededRoom.InviteCode);

            Assert.NotNull(room);
            Assert.Equal(_seededRoom, room);
        }

        [Fact]
        public async Task GetRoomByInviteCodeAsync_NonExistingInviteCode_ReturnsNull()
        {
            var room = await fixture.RoomRepository.GetRoomByInviteCodeAsync("NONEXIST");

            Assert.Null(room);
        }

        [Fact]
        public async Task UpdateRoomTitleAsync_ExistingRoom_UpdatesTitleAndEditedAt()
        {
            await fixture.RoomRepository.UpdateRoomTitleAsync(_seededRoom.Id, "Updated Room");

            var updated = await fixture.RoomRepository.GetRoomByIdAsync(_seededRoom.Id);

            Assert.NotNull(updated);
            Assert.Equal("Updated Room", updated.Title);
            Assert.True(updated.EditedAt >= _seededRoom.EditedAt);
        }

        [Fact]
        public async Task UpdatePasswordHashAsync_SetsChangesAndClearsPasswordHash()
        {
            await fixture.RoomRepository.UpdatePasswordHashAsync(_seededRoom.Id, "hash-1");
            var withPassword = await fixture.RoomRepository.GetRoomByIdAsync(_seededRoom.Id);
            Assert.NotNull(withPassword);
            Assert.Equal("hash-1", withPassword.PasswordHash);

            await fixture.RoomRepository.UpdatePasswordHashAsync(_seededRoom.Id, null);
            var cleared = await fixture.RoomRepository.GetRoomByIdAsync(_seededRoom.Id);
            Assert.NotNull(cleared);
            Assert.Null(cleared.PasswordHash);
        }

        [Fact]
        public async Task IncreaseRoomVersionAsync_ExistingRoom_IncrementsVersion()
        {
            await fixture.RoomRepository.IncreaseRoomVersionAsync(_seededRoom.Id);

            var updated = await fixture.RoomRepository.GetRoomByIdAsync(_seededRoom.Id);

            Assert.NotNull(updated);
            Assert.Equal(_seededRoom.Version + 1, updated.Version);
        }
    }
}
