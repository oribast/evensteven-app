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
            _room = await fixture.RoomRepository.CreateRoomAsync("Test Room");
            _alice = await fixture.ParticipantRepository.CreateParticipantAsync(_room.Id, "Alice", ParticipantRole.Admin);
            _bob = await fixture.ParticipantRepository.CreateParticipantAsync(_room.Id, "Bob");
        }

        public async ValueTask DisposeAsync()
        {
            await fixture.Database.ResetAsync();
        }

        [Fact]
        public async Task CreateParticipantAsync_ValidData_CreatesAndReturnsParticipant()
        {
            var charlie = await fixture.ParticipantRepository.CreateParticipantAsync(_room.Id, "Charlie");

            var fetched = await fixture.ParticipantRepository.GetParticipantByIdAsync(charlie.Id);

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
        public async Task CreateParticipantAsync_WithAdminRole_PersistsAdminRole()
        {
            var fetched = await fixture.ParticipantRepository.GetParticipantByIdAsync(_alice.Id);

            Assert.NotNull(fetched);
            Assert.Equal(ParticipantRole.Admin, fetched.Role);
        }

        [Fact]
        public async Task GetParticipantByIdAsync_NonExistingId_ReturnsNull()
        {
            var participant = await fixture.ParticipantRepository.GetParticipantByIdAsync(Guid.NewGuid());

            Assert.Null(participant);
        }

        [Fact]
        public async Task GetParticipantsByRoomIdAsync_WithDevices_SetsIsClaimedCorrectly()
        {
            await fixture.ParticipantDeviceRepository.AddAsync(_alice.Id, new string('a', 64), _room.Id);

            var participants = await fixture.ParticipantRepository.GetParticipantsByRoomIdAsync(_room.Id);

            var alice = participants.Single(p => p.Id == _alice.Id);
            var bob = participants.Single(p => p.Id == _bob.Id);

            Assert.True(alice.IsClaimed);
            Assert.False(bob.IsClaimed);
        }

        [Fact]
        public async Task GetParticipantByRoomAndDeviceHashAsync_ReturnsClaimedNonDeletedParticipant()
        {
            var tokenHash = new string('b', 64);
            await fixture.ParticipantDeviceRepository.AddAsync(_alice.Id, tokenHash, _room.Id);

            var found = await fixture.ParticipantRepository.GetParticipantByRoomAndDeviceHashAsync(_room.Id, tokenHash);
            var notFound = await fixture.ParticipantRepository.GetParticipantByRoomAndDeviceHashAsync(_room.Id, new string('c', 64));

            Assert.NotNull(found);
            Assert.Equal(_alice.Id, found.Id);
            Assert.True(found.IsClaimed);
            Assert.Null(notFound);
        }

        [Fact]
        public async Task GetParticipantsByRoomIdAsync_WithExpenses_CalculatesBalancesCorrectly()
        {
            var expense = await fixture.ExpenseRepository.CreateExpenseAsync(_room.Id, _alice.Id, _alice.Id, 1000, "Dinner");
            await fixture.ExpenseRepository.CreateExpenseEntriesAsync(expense.Id, new Dictionary<Guid, long>
            {
                [_alice.Id] = 500,
                [_bob.Id] = 500
            });

            var revertedExpense = await fixture.ExpenseRepository.CreateExpenseAsync(_room.Id, _bob.Id, _bob.Id, 400, "Reverted");
            await fixture.ExpenseRepository.CreateExpenseEntriesAsync(revertedExpense.Id, new Dictionary<Guid, long>
            {
                [_alice.Id] = 200,
                [_bob.Id] = 200
            });
            await fixture.ExpenseRepository.RevertExpenseByIdAsync(revertedExpense.Id, _bob.Id);

            var participants = await fixture.ParticipantRepository.GetParticipantsByRoomIdAsync(_room.Id);

            var alice = participants.Single(p => p.Id == _alice.Id);
            var bob = participants.Single(p => p.Id == _bob.Id);

            Assert.Equal(500, alice.Balance);
            Assert.Equal(-500, bob.Balance);
        }

        [Fact]
        public async Task PairCode_SetValidateExpireAndClear_WorksAsExpected()
        {
            var now = DateTimeOffset.UtcNow;
            var expiresAt = now.AddMinutes(5);

            await fixture.ParticipantRepository.SetPairCodeAsync(_alice.Id, "123456", expiresAt);

            var valid = await fixture.ParticipantRepository.ValidatePairCodeAsync(_room.Id, _alice.Id, "123456", now);
            Assert.NotNull(valid);
            Assert.Equal("123456", valid.PairCode);
            Assert.Equal(expiresAt, valid.PairCodeExpiresAt);
            Assert.Equal(TimeSpan.Zero, valid.PairCodeExpiresAt!.Value.Offset);

            var wrongCode = await fixture.ParticipantRepository.ValidatePairCodeAsync(_room.Id, _alice.Id, "654321", now);
            Assert.Null(wrongCode);

            var wrongParticipant = await fixture.ParticipantRepository.ValidatePairCodeAsync(_room.Id, _bob.Id, "123456", now);
            Assert.Null(wrongParticipant);

            var wrongRoom = await fixture.ParticipantRepository.ValidatePairCodeAsync(Guid.NewGuid(), _alice.Id, "123456", now);
            Assert.Null(wrongRoom);

            var expired = await fixture.ParticipantRepository.ValidatePairCodeAsync(_room.Id, _alice.Id, "123456", expiresAt.AddSeconds(1));
            Assert.Null(expired);

            await fixture.ParticipantRepository.ClearPairCodeAsync(_alice.Id);
            var cleared = await fixture.ParticipantRepository.GetParticipantByIdAsync(_alice.Id);
            Assert.NotNull(cleared);
            Assert.Null(cleared.PairCode);
            Assert.Null(cleared.PairCodeExpiresAt);
        }

        [Fact]
        public async Task UpdateParticipantNameAsync_ExistingParticipant_UpdatesName()
        {
            await fixture.ParticipantRepository.UpdateParticipantNameAsync(_alice.Id, "Alice Updated");

            var updated = await fixture.ParticipantRepository.GetParticipantByIdAsync(_alice.Id);

            Assert.NotNull(updated);
            Assert.Equal("Alice Updated", updated.Name);
        }

        [Fact]
        public async Task DeleteParticipantByIdAsync_WithoutHistory_HardDeletesParticipant()
        {
            await fixture.ParticipantRepository.DeleteParticipantByIdAsync(_bob.Id);

            var deleted = await fixture.ParticipantRepository.GetParticipantByIdAsync(_bob.Id);

            Assert.Null(deleted);
        }

        [Fact]
        public async Task DeleteParticipantByIdAsync_WithHistory_SoftDeletesParticipant()
        {
            var expense = await fixture.ExpenseRepository.CreateExpenseAsync(_room.Id, _alice.Id, _alice.Id, 500, "Coffee");
            await fixture.ExpenseRepository.CreateExpenseEntriesAsync(expense.Id, new Dictionary<Guid, long>
            {
                [_alice.Id] = 250,
                [_bob.Id] = 250
            });

            await fixture.ParticipantRepository.DeleteParticipantByIdAsync(_bob.Id);

            var softDeleted = await fixture.ParticipantRepository.GetParticipantByIdAsync(_bob.Id);

            Assert.NotNull(softDeleted);
            Assert.True(softDeleted.IsDeleted);
        }

        [Fact]
        public async Task DeleteParticipantByIdAsync_WhenOnlyCreatedBy_SoftDeletesParticipant()
        {
            await fixture.ExpenseRepository.CreateExpenseAsync(_room.Id, _alice.Id, _bob.Id, 300, "Entered by Bob");

            await fixture.ParticipantRepository.DeleteParticipantByIdAsync(_bob.Id);

            var softDeleted = await fixture.ParticipantRepository.GetParticipantByIdAsync(_bob.Id);

            Assert.NotNull(softDeleted);
            Assert.True(softDeleted.IsDeleted);
        }
    }
}
