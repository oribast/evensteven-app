using EvenSteven.Shared.Models;
using Microsoft.Data.Sqlite;

namespace EvenSteven.RepositoryTests
{
    public class SqliteParticipantDeviceRepositoryTests(SqliteClassFixture fixture) : IAsyncLifetime, IClassFixture<SqliteClassFixture>
    {
        private Room _room1 = null!;
        private Room _room2 = null!;
        private Participant _alice = null!;
        private Participant _bob = null!;
        private Participant _aliceInRoom2 = null!;

        public async ValueTask InitializeAsync()
        {
            _room1 = await fixture.RoomRepository.CreateRoomAsync("Room 1");
            _room2 = await fixture.RoomRepository.CreateRoomAsync("Room 2");
            _alice = await fixture.ParticipantRepository.CreateParticipantAsync(_room1.Id, "Alice", ParticipantRole.Admin);
            _bob = await fixture.ParticipantRepository.CreateParticipantAsync(_room1.Id, "Bob");
            _aliceInRoom2 = await fixture.ParticipantRepository.CreateParticipantAsync(_room2.Id, "Alice", ParticipantRole.Admin);
        }

        public async ValueTask DisposeAsync()
        {
            await fixture.Database.ResetAsync();
        }

        [Fact]
        public async Task AddAsync_TwoDifferentDevicesForSameParticipant_AllowsBoth()
        {
            var hash1 = new string('1', 64);
            var hash2 = new string('2', 64);

            var d1 = await fixture.ParticipantDeviceRepository.AddAsync(_alice.Id, hash1, _room1.Id);
            var d2 = await fixture.ParticipantDeviceRepository.AddAsync(_alice.Id, hash2, _room1.Id);

            var devices = await fixture.ParticipantDeviceRepository.GetByParticipantIdAsync(_alice.Id);

            Assert.Equal(2, devices.Count);
            Assert.Contains(d1, devices);
            Assert.Contains(d2, devices);
            Assert.True(await fixture.ParticipantDeviceRepository.HasDevicesAsync(_alice.Id));
            Assert.Equal(TimeSpan.Zero, d1.CreatedAt.Offset);
        }

        [Fact]
        public async Task AddAsync_SameDeviceForTwoParticipantsInSameRoom_ThrowsSqliteException()
        {
            var sharedHash = new string('3', 64);
            await fixture.ParticipantDeviceRepository.AddAsync(_alice.Id, sharedHash, _room1.Id);

            await Assert.ThrowsAsync<SqliteException>(
                () => fixture.ParticipantDeviceRepository.AddAsync(_bob.Id, sharedHash, _room1.Id));
        }

        [Fact]
        public async Task AddAsync_SameDeviceInTwoDifferentRooms_AllowsBoth()
        {
            var sharedHash = new string('4', 64);

            var d1 = await fixture.ParticipantDeviceRepository.AddAsync(_alice.Id, sharedHash, _room1.Id);
            var d2 = await fixture.ParticipantDeviceRepository.AddAsync(_aliceInRoom2.Id, sharedHash, _room2.Id);

            var fetched1 = await fixture.ParticipantDeviceRepository.GetByRoomAndDeviceHashAsync(_room1.Id, sharedHash);
            var fetched2 = await fixture.ParticipantDeviceRepository.GetByRoomAndDeviceHashAsync(_room2.Id, sharedHash);

            Assert.Equal(d1, fetched1);
            Assert.Equal(d2, fetched2);
        }

        [Fact]
        public async Task DeleteByRoomAndDeviceHashAsync_RemovesOnlyMatchingDevice()
        {
            var hash1 = new string('5', 64);
            var hash2 = new string('6', 64);

            await fixture.ParticipantDeviceRepository.AddAsync(_alice.Id, hash1, _room1.Id);
            await fixture.ParticipantDeviceRepository.AddAsync(_alice.Id, hash2, _room1.Id);

            await fixture.ParticipantDeviceRepository.DeleteByRoomAndDeviceHashAsync(_room1.Id, hash1);

            Assert.Null(await fixture.ParticipantDeviceRepository.GetByRoomAndDeviceHashAsync(_room1.Id, hash1));
            Assert.NotNull(await fixture.ParticipantDeviceRepository.GetByRoomAndDeviceHashAsync(_room1.Id, hash2));
        }

        [Fact]
        public async Task DeleteByParticipantIdAsync_RemovesAllDevicesOfParticipant()
        {
            var hash1 = new string('7', 64);
            var hash2 = new string('8', 64);

            await fixture.ParticipantDeviceRepository.AddAsync(_alice.Id, hash1, _room1.Id);
            await fixture.ParticipantDeviceRepository.AddAsync(_alice.Id, hash2, _room1.Id);

            await fixture.ParticipantDeviceRepository.DeleteByParticipantIdAsync(_alice.Id);

            Assert.Empty(await fixture.ParticipantDeviceRepository.GetByParticipantIdAsync(_alice.Id));
            Assert.False(await fixture.ParticipantDeviceRepository.HasDevicesAsync(_alice.Id));
        }

        [Fact]
        public async Task DeleteParticipantByIdAsync_WithoutHistory_CascadesDeleteToParticipantDevices()
        {
            var hash = new string('9', 64);
            await fixture.ParticipantDeviceRepository.AddAsync(_bob.Id, hash, _room1.Id);

            await fixture.ParticipantRepository.DeleteParticipantByIdAsync(_bob.Id);

            Assert.Null(await fixture.ParticipantDeviceRepository.GetByRoomAndDeviceHashAsync(_room1.Id, hash));
            Assert.False(await fixture.ParticipantDeviceRepository.HasDevicesAsync(_bob.Id));
        }
    }
}
