using EvenSteven.Shared.Models;

namespace EvenSteven.RepositoryTests
{
    public class SqliteParticipantRepositoryTests(SqliteClassFixture fixture) : IAsyncLifetime, IClassFixture<SqliteClassFixture>
    {
        private Room _room = null!;
        private Participant _alice = null!;
        private Participant _bob = null!;

        public async ValueTask InitializeAsync()
        {
            _room = await fixture.RoomRepository.CreateAsync("Test Room");
            _alice = await fixture.ParticipantRepository.CreateAsync(_room.Id, "Alice", ParticipantRole.Admin);
            _bob = await fixture.ParticipantRepository.CreateAsync(_room.Id, "Bob");
        }

        public async ValueTask DisposeAsync()
        {
            await fixture.Database.ResetAsync();
        }

        [Fact]
        public async Task CreateAsync_ValidData_CreatesAndReturnsParticipant()
        {
            var charlie = await fixture.ParticipantRepository.CreateAsync(_room.Id, "Charlie", cancellationToken: TestContext.Current.CancellationToken);

            var fetched = await fixture.ParticipantRepository.GetByIdAsync(charlie.Id, TestContext.Current.CancellationToken);

            Assert.NotNull(fetched);
            Assert.Equal(charlie, fetched);
            Assert.Equal(ParticipantRole.Member, fetched.Role);
            Assert.Null(fetched.PairCode);
            Assert.Null(fetched.PairCodeExpiresAt);
            Assert.Equal(0, fetched.Balance);
            Assert.False(fetched.IsClaimed);
            Assert.False(fetched.IsDeleted);
            Assert.Equal(TimeSpan.Zero, fetched.CreatedAt.Offset);
        }

        [Fact]
        public async Task CreateAsync_WithAdminRole_PersistsAdminRole()
        {
            var fetched = await fixture.ParticipantRepository.GetByIdAsync(_alice.Id, TestContext.Current.CancellationToken);

            Assert.NotNull(fetched);
            Assert.Equal(ParticipantRole.Admin, fetched.Role);
        }

        [Fact]
        public async Task GetByIdAsync_NonExistingId_ReturnsNull()
        {
            var participant = await fixture.ParticipantRepository.GetByIdAsync(Guid.NewGuid(), TestContext.Current.CancellationToken);

            Assert.Null(participant);
        }

        [Fact]
        public async Task GetAllByRoomIdAsync_WithDevices_SetsIsClaimedCorrectly()
        {
            await fixture.ParticipantDeviceRepository.AddAsync(_alice.Id, new string('a', 64), _room.Id, TestContext.Current.CancellationToken);

            var participants = await fixture.ParticipantRepository.GetAllByRoomIdAsync(_room.Id, TestContext.Current.CancellationToken);

            var alice = participants.Single(p => p.Id == _alice.Id);
            var bob = participants.Single(p => p.Id == _bob.Id);

            Assert.True(alice.IsClaimed);
            Assert.False(bob.IsClaimed);
        }

        [Fact]
        public async Task GetByRoomAndDeviceHashAsync_ExistingDevice_ReturnsClaimedNonDeletedParticipant()
        {
            var tokenHash = new string('b', 64);
            await fixture.ParticipantDeviceRepository.AddAsync(_alice.Id, tokenHash, _room.Id, TestContext.Current.CancellationToken);

            var found = await fixture.ParticipantRepository.GetByRoomAndDeviceHashAsync(_room.Id, tokenHash, TestContext.Current.CancellationToken);
            var notFound = await fixture.ParticipantRepository.GetByRoomAndDeviceHashAsync(_room.Id, new string('c', 64), TestContext.Current.CancellationToken);

            Assert.NotNull(found);
            Assert.Equal(_alice.Id, found.Id);
            Assert.True(found.IsClaimed);
            Assert.Null(notFound);
        }

        [Fact]
        public async Task GetAllByRoomIdAsync_WithExpenses_CalculatesBalancesCorrectly()
        {
            var expense = await fixture.ExpenseRepository.CreateAsync(_room.Id, _alice.Id, _alice.Id, 1000, "Dinner", TestContext.Current.CancellationToken);
            await fixture.ExpenseRepository.CreateEntriesAsync(expense.Id, new Dictionary<Guid, long>
            {
                [_alice.Id] = 500,
                [_bob.Id] = 500
            }, TestContext.Current.CancellationToken);

            var revertedExpense = await fixture.ExpenseRepository.CreateAsync(_room.Id, _bob.Id, _bob.Id, 400, "Reverted", TestContext.Current.CancellationToken);
            await fixture.ExpenseRepository.CreateEntriesAsync(revertedExpense.Id, new Dictionary<Guid, long>
            {
                [_alice.Id] = 200,
                [_bob.Id] = 200
            }, TestContext.Current.CancellationToken);
            await fixture.ExpenseRepository.RevertByIdAsync(revertedExpense.Id, _bob.Id, TestContext.Current.CancellationToken);

            var participants = await fixture.ParticipantRepository.GetAllByRoomIdAsync(_room.Id, TestContext.Current.CancellationToken);

            var alice = participants.Single(p => p.Id == _alice.Id);
            var bob = participants.Single(p => p.Id == _bob.Id);

            Assert.Equal(500, alice.Balance);
            Assert.Equal(-500, bob.Balance);
        }

        [Fact]
        public async Task ValidatePairCodeAsync_SetExpiredAndCleared_MatchesExpectedState()
        {
            var now = DateTimeOffset.UtcNow;
            var expiresAt = now.AddMinutes(5);

            await fixture.ParticipantRepository.SetPairCodeAsync(_alice.Id, "123456", expiresAt, TestContext.Current.CancellationToken);

            var valid = await fixture.ParticipantRepository.ValidatePairCodeAsync(_room.Id, "123456", now, TestContext.Current.CancellationToken);
            Assert.NotNull(valid);
            Assert.Equal(_alice.Id, valid.Id);
            Assert.Equal("123456", valid.PairCode);
            Assert.Equal(expiresAt, valid.PairCodeExpiresAt);
            Assert.Equal(TimeSpan.Zero, valid.PairCodeExpiresAt!.Value.Offset);

            var wrongCode = await fixture.ParticipantRepository.ValidatePairCodeAsync(_room.Id, "654321", now, TestContext.Current.CancellationToken);
            Assert.Null(wrongCode);

            var wrongRoom = await fixture.ParticipantRepository.ValidatePairCodeAsync(Guid.NewGuid(), "123456", now, TestContext.Current.CancellationToken);
            Assert.Null(wrongRoom);

            var expired = await fixture.ParticipantRepository.ValidatePairCodeAsync(_room.Id, "123456", expiresAt.AddSeconds(1), TestContext.Current.CancellationToken);
            Assert.Null(expired);

            await fixture.ParticipantRepository.ClearPairCodeAsync(_alice.Id, TestContext.Current.CancellationToken);
            var cleared = await fixture.ParticipantRepository.GetByIdAsync(_alice.Id, TestContext.Current.CancellationToken);
            Assert.NotNull(cleared);
            Assert.Null(cleared.PairCode);
            Assert.Null(cleared.PairCodeExpiresAt);
        }

        [Fact]
        public async Task UpdateNameAsync_ExistingParticipant_UpdatesName()
        {
            await fixture.ParticipantRepository.UpdateNameAsync(_alice.Id, "Alice Updated", TestContext.Current.CancellationToken);

            var updated = await fixture.ParticipantRepository.GetByIdAsync(_alice.Id, TestContext.Current.CancellationToken);

            Assert.NotNull(updated);
            Assert.Equal("Alice Updated", updated.Name);
        }

        [Fact]
        public async Task DeleteByIdAsync_WithoutHistory_HardDeletesParticipant()
        {
            await fixture.ParticipantRepository.DeleteByIdAsync(_bob.Id, TestContext.Current.CancellationToken);

            var deleted = await fixture.ParticipantRepository.GetByIdAsync(_bob.Id, TestContext.Current.CancellationToken);

            Assert.Null(deleted);
        }

        [Fact]
        public async Task DeleteByIdAsync_WithHistory_SoftDeletesParticipant()
        {
            var expense = await fixture.ExpenseRepository.CreateAsync(_room.Id, _alice.Id, _alice.Id, 500, "Coffee", TestContext.Current.CancellationToken);
            await fixture.ExpenseRepository.CreateEntriesAsync(expense.Id, new Dictionary<Guid, long>
            {
                [_alice.Id] = 250,
                [_bob.Id] = 250
            }, TestContext.Current.CancellationToken);

            await fixture.ParticipantRepository.DeleteByIdAsync(_bob.Id, TestContext.Current.CancellationToken);

            var softDeleted = await fixture.ParticipantRepository.GetByIdAsync(_bob.Id, TestContext.Current.CancellationToken);

            Assert.NotNull(softDeleted);
            Assert.True(softDeleted.IsDeleted);
        }

        [Fact]
        public async Task DeleteByIdAsync_WhenOnlyCreatedBy_SoftDeletesParticipant()
        {
            await fixture.ExpenseRepository.CreateAsync(_room.Id, _alice.Id, _bob.Id, 300, "Entered by Bob", TestContext.Current.CancellationToken);

            await fixture.ParticipantRepository.DeleteByIdAsync(_bob.Id, TestContext.Current.CancellationToken);

            var softDeleted = await fixture.ParticipantRepository.GetByIdAsync(_bob.Id, TestContext.Current.CancellationToken);

            Assert.NotNull(softDeleted);
            Assert.True(softDeleted.IsDeleted);
        }
    }
}
