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
            _alice = await fixture.ParticipantRepository.CreateParticipantAsync(_room.Id, "Alice");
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
            Assert.Equal(0, fetched.Balance);
            Assert.False(fetched.IsDeleted);
        }

        [Fact]
        public async Task GetParticipantByIdAsync_NonExistingId_ReturnsNull()
        {
            var participant = await fixture.ParticipantRepository.GetParticipantByIdAsync(Guid.NewGuid());

            Assert.Null(participant);
        }

        [Fact]
        public async Task GetParticipantsByRoomIdAsync_WithExpenses_CalculatesBalancesCorrectly()
        {
            var expense = await fixture.ExpenseRepository.CreateExpenseAsync(_room.Id, _alice.Id, 1000, "Dinner");
            await fixture.ExpenseRepository.CreateExpenseEntriesAsync(expense.Id, new Dictionary<Guid, long>
            {
                [_alice.Id] = 500,
                [_bob.Id] = 500
            });

            var revertedExpense = await fixture.ExpenseRepository.CreateExpenseAsync(_room.Id, _bob.Id, 400, "Reverted");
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
            var expense = await fixture.ExpenseRepository.CreateExpenseAsync(_room.Id, _alice.Id, 500, "Coffee");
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
    }
}
