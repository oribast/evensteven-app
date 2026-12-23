using EvenSteven.Shared.Models;

namespace EvenSteven.RepositoryTests
{
    public class SqliteRoomRepositoryTests(SqliteClassFixture fixture) : IAsyncLifetime, IClassFixture<SqliteClassFixture>
    {
        private Room _seededRoom = null!;

        public async ValueTask InitializeAsync()
        {
            _seededRoom = await fixture.RoomRepository.CreateAsync("Seeded Room");
        }

        public async ValueTask DisposeAsync()
        {
            await fixture.Database.ResetAsync();
        }

        [Fact]
        public async Task CreateAsync_ValidTitle_CreatesAndReturnsRoom()
        {
            var created = await fixture.RoomRepository.CreateAsync("Trip to Rome", cancellationToken: TestContext.Current.CancellationToken);

            var fetched = await fixture.RoomRepository.GetByIdAsync(created.Id, TestContext.Current.CancellationToken);

            Assert.NotNull(fetched);
            Assert.Equal(created, fetched);
            Assert.Equal("Trip to Rome", fetched.Title);
            Assert.Null(fetched.PasswordHash);
            Assert.Equal(1, fetched.Version);
            Assert.False(string.IsNullOrWhiteSpace(fetched.InviteCode));
            Assert.Equal(TimeSpan.Zero, fetched.CreatedAt.Offset);
            Assert.Equal(TimeSpan.Zero, fetched.UpdatedAt.Offset);
        }

        [Fact]
        public async Task CreateAsync_WithPasswordHash_PersistsPasswordHash()
        {
            var created = await fixture.RoomRepository.CreateAsync("Secret Room", "hashed-password", TestContext.Current.CancellationToken);

            var fetched = await fixture.RoomRepository.GetByIdAsync(created.Id, TestContext.Current.CancellationToken);

            Assert.NotNull(fetched);
            Assert.Equal("hashed-password", fetched.PasswordHash);
        }

        [Fact]
        public async Task GetByIdAsync_NonExistingId_ReturnsNull()
        {
            var room = await fixture.RoomRepository.GetByIdAsync(Guid.NewGuid(), TestContext.Current.CancellationToken);

            Assert.Null(room);
        }

        [Fact]
        public async Task GetByInviteCodeAsync_ExistingInviteCode_ReturnsRoom()
        {
            var room = await fixture.RoomRepository.GetByInviteCodeAsync(_seededRoom.InviteCode, TestContext.Current.CancellationToken);

            Assert.NotNull(room);
            Assert.Equal(_seededRoom, room);
        }

        [Fact]
        public async Task GetByInviteCodeAsync_NonExistingInviteCode_ReturnsNull()
        {
            var room = await fixture.RoomRepository.GetByInviteCodeAsync("NONEXIST", TestContext.Current.CancellationToken);

            Assert.Null(room);
        }

        [Fact]
        public async Task UpdateTitleAsync_ExistingRoom_UpdatesTitleAndUpdatedAt()
        {
            await fixture.RoomRepository.UpdateTitleAsync(_seededRoom.Id, "Updated Room", TestContext.Current.CancellationToken);

            var updated = await fixture.RoomRepository.GetByIdAsync(_seededRoom.Id, TestContext.Current.CancellationToken);

            Assert.NotNull(updated);
            Assert.Equal("Updated Room", updated.Title);
            Assert.True(updated.UpdatedAt >= _seededRoom.UpdatedAt);
        }

        [Fact]
        public async Task UpdatePasswordHashAsync_ExistingRoom_SetsAndClearsPasswordHash()
        {
            await fixture.RoomRepository.UpdatePasswordHashAsync(_seededRoom.Id, "hash-1", TestContext.Current.CancellationToken);
            var withPassword = await fixture.RoomRepository.GetByIdAsync(_seededRoom.Id, TestContext.Current.CancellationToken);
            Assert.NotNull(withPassword);
            Assert.Equal("hash-1", withPassword.PasswordHash);

            await fixture.RoomRepository.UpdatePasswordHashAsync(_seededRoom.Id, null, TestContext.Current.CancellationToken);
            var cleared = await fixture.RoomRepository.GetByIdAsync(_seededRoom.Id, TestContext.Current.CancellationToken);
            Assert.NotNull(cleared);
            Assert.Null(cleared.PasswordHash);
        }

        [Fact]
        public async Task IncreaseVersionAsync_ExistingRoom_IncrementsVersion()
        {
            await fixture.RoomRepository.IncreaseVersionAsync(_seededRoom.Id, TestContext.Current.CancellationToken);

            var updated = await fixture.RoomRepository.GetByIdAsync(_seededRoom.Id, TestContext.Current.CancellationToken);

            Assert.NotNull(updated);
            Assert.Equal(_seededRoom.Version + 1, updated.Version);
        }
    }
}
