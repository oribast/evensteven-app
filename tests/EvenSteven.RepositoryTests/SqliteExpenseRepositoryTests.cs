using EvenSteven.Infrastructure;
using EvenSteven.Shared.Models;

namespace EvenSteven.RepositoryTests
{
    public class SqliteExpenseRepositoryTests(SqliteClassFixture fixture) : IAsyncLifetime, IClassFixture<SqliteClassFixture>
    {
        private Room _room = null!;
        private Participant _alice = null!;
        private Participant _bob = null!;

        public async ValueTask InitializeAsync()
        {
            _room = await fixture.RoomRepository.CreateRoomAsync("Expense Test Room");
            _alice = await fixture.ParticipantRepository.CreateParticipantAsync(_room.Id, "Alice", ParticipantRole.Admin);
            _bob = await fixture.ParticipantRepository.CreateParticipantAsync(_room.Id, "Bob");
        }

        public async ValueTask DisposeAsync()
        {
            await fixture.Database.ResetAsync();
        }

        [Fact]
        public async Task CreateExpenseAsync_AndEntries_PopulatesExpenseWithEntries()
        {
            var expense = await fixture.ExpenseRepository.CreateExpenseAsync(_room.Id, _alice.Id, _bob.Id, 1001, "Pizza", TestContext.Current.CancellationToken);
            var shares = BasicAmountSplitter.SplitAmount([_alice.Id, _bob.Id], expense.Amount);
            await fixture.ExpenseRepository.CreateExpenseEntriesAsync(expense.Id, shares, TestContext.Current.CancellationToken);

            var fetched = await fixture.ExpenseRepository.GetExpenseByIdAsync(expense.Id, TestContext.Current.CancellationToken);

            Assert.NotNull(fetched);
            Assert.Equal(expense.Id, fetched.Id);
            Assert.Equal(_alice.Id, fetched.PayerId);
            Assert.Equal(_bob.Id, fetched.CreatedById);
            Assert.Equal(1001, fetched.Amount);
            Assert.Equal("Pizza", fetched.Note);
            Assert.False(fetched.IsReverted);
            Assert.Null(fetched.RevertedAt);
            Assert.Equal(TimeSpan.Zero, fetched.CreatedAt.Offset);
            Assert.Equal(2, fetched.Entries.Count);
            Assert.Equal(1001, fetched.Entries.Sum(e => e.Share));
        }

        [Fact]
        public async Task GetExpenseByIdAsync_NonExistingId_ReturnsNull()
        {
            var expense = await fixture.ExpenseRepository.GetExpenseByIdAsync(Guid.NewGuid(), TestContext.Current.CancellationToken);

            Assert.Null(expense);
        }

        [Fact]
        public async Task GetAllExpensesByRoomIdAsync_ReturnsExpensesWithTheirEntries()
        {
            var e1 = await fixture.ExpenseRepository.CreateExpenseAsync(_room.Id, _alice.Id, _alice.Id, 1000, "Lunch", TestContext.Current.CancellationToken);
            await fixture.ExpenseRepository.CreateExpenseEntriesAsync(e1.Id, new Dictionary<Guid, long>
            {
                [_alice.Id] = 500,
                [_bob.Id] = 500
            }, TestContext.Current.CancellationToken);

            var e2 = await fixture.ExpenseRepository.CreateExpenseAsync(_room.Id, _bob.Id, _alice.Id, 600, "Taxi", TestContext.Current.CancellationToken);
            await fixture.ExpenseRepository.CreateExpenseEntriesAsync(e2.Id, new Dictionary<Guid, long>
            {
                [_alice.Id] = 300,
                [_bob.Id] = 300
            }, TestContext.Current.CancellationToken);

            var expenses = await fixture.ExpenseRepository.GetAllExpensesByRoomIdAsync(_room.Id, TestContext.Current.CancellationToken);

            Assert.Equal(2, expenses.Count);
            Assert.All(expenses, e => Assert.Equal(2, e.Entries.Count));
        }

        [Fact]
        public async Task RevertExpenseByIdAsync_ActiveExpense_MarksReverted()
        {
            var expense = await fixture.ExpenseRepository.CreateExpenseAsync(_room.Id, _alice.Id, _alice.Id, 500, "Snacks", TestContext.Current.CancellationToken);

            await fixture.ExpenseRepository.RevertExpenseByIdAsync(expense.Id, _bob.Id, TestContext.Current.CancellationToken);

            var reverted = await fixture.ExpenseRepository.GetExpenseByIdAsync(expense.Id, TestContext.Current.CancellationToken);

            Assert.NotNull(reverted);
            Assert.True(reverted.IsReverted);
            Assert.Equal(_bob.Id, reverted.RevertedById);
            Assert.NotNull(reverted.RevertedAt);
            Assert.Equal(TimeSpan.Zero, reverted.RevertedAt.Value.Offset);
        }

        [Fact]
        public async Task ExpenseEntryQueries_ReturnExpectedEntries()
        {
            var expense = await fixture.ExpenseRepository.CreateExpenseAsync(_room.Id, _alice.Id, _alice.Id, 800, cancellationToken: TestContext.Current.CancellationToken);
            await fixture.ExpenseRepository.CreateExpenseEntriesAsync(expense.Id, new Dictionary<Guid, long>
            {
                [_alice.Id] = 400,
                [_bob.Id] = 400
            }, TestContext.Current.CancellationToken);

            var byExpense = await fixture.ExpenseRepository.GetAllExpenseEntriesByExpenseIdAsync(expense.Id, TestContext.Current.CancellationToken);
            Assert.Equal(2, byExpense.Count);

            var byId = await fixture.ExpenseRepository.GetExpenseEntryByIdAsync(byExpense[0].Id, TestContext.Current.CancellationToken);
            Assert.Equal(byExpense[0], byId);

            var byParticipant = await fixture.ExpenseRepository.GetAllExpenseEntriesByParticipantIdAsync(_bob.Id, TestContext.Current.CancellationToken);
            var participant = Assert.Single(byParticipant);
            Assert.Equal(400, participant.Share);
        }

        [Fact]
        public async Task GetExpenseEntryByIdAsync_NonExistingId_ReturnsNull()
        {
            var entry = await fixture.ExpenseRepository.GetExpenseEntryByIdAsync(Guid.NewGuid(), TestContext.Current.CancellationToken);

            Assert.Null(entry);
        }
    }
}
