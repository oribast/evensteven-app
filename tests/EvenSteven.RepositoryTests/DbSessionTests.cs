using System.Data;
using EvenSteven.Infrastructure;
using EvenSteven.Infrastructure.Storage.DbSession;
using EvenSteven.Infrastructure.Storage.Repositories;

namespace EvenSteven.RepositoryTests
{
    public class DbSessionTests(SqliteClassFixture fixture) : IAsyncLifetime, IClassFixture<SqliteClassFixture>
    {
        public ValueTask InitializeAsync() => ValueTask.CompletedTask;

        public async ValueTask DisposeAsync()
        {
            await fixture.Database.ResetAsync();
        }

        [Fact]
        public async Task GetConnectionAsync_CalledMultipleTimes_ReturnsSameOpenConnectionWithoutTransaction()
        {
            await using var session = new DbSession(fixture.ConnectionFactory);

            var conn1 = await session.GetConnectionAsync(CancellationToken.None);
            var conn2 = await session.GetConnectionAsync(CancellationToken.None);

            Assert.Same(conn1, conn2);
            Assert.Equal(ConnectionState.Open, conn1.State);
            Assert.Null(session.Transaction);
        }

        [Fact]
        public async Task CommitAsync_MultipleRepositoryOperations_PersistsAllChangesAtomically()
        {
            Guid roomId;
            Guid expenseId;

            await using (var session = new DbSession(fixture.ConnectionFactory))
            {
                var roomRepo = new SqliteRoomRepository(session);
                var participantRepo = new SqliteParticipantRepository(session);
                var deviceRepo = new SqliteParticipantDeviceRepository(session);
                var expenseRepo = new SqliteExpenseRepository(session);

                await session.BeginTransactionAsync(CancellationToken.None);
                Assert.NotNull(session.Transaction);

                var room = await roomRepo.CreateRoomAsync("Atomic Room");
                var alice = await participantRepo.CreateParticipantAsync(room.Id, "Alice", Shared.Models.ParticipantRole.Admin);
                var bob = await participantRepo.CreateParticipantAsync(room.Id, "Bob");
                await deviceRepo.AddAsync(alice.Id, new string('a', 64), room.Id);
                var expense = await expenseRepo.CreateExpenseAsync(room.Id, alice.Id, alice.Id, 1000, "Dinner");
                var shares = BasicAmountSplitter.SplitAmount([alice.Id, bob.Id], expense.Amount);
                await expenseRepo.CreateExpenseEntriesAsync(expense.Id, shares);
                await roomRepo.IncreaseRoomVersionAsync(room.Id);

                await session.CommitAsync(CancellationToken.None);
                Assert.Null(session.Transaction);

                roomId = room.Id;
                expenseId = expense.Id;
            }

            await using var verifySession = new DbSession(fixture.ConnectionFactory);
            var verifyRoom = await new SqliteRoomRepository(verifySession).GetRoomByIdAsync(roomId);
            var verifyExpense = await new SqliteExpenseRepository(verifySession).GetExpenseByIdAsync(expenseId);

            Assert.NotNull(verifyRoom);
            Assert.Equal(2, verifyRoom.Version);
            Assert.NotNull(verifyExpense);
            Assert.Equal(2, verifyExpense.Entries.Count);
        }

        [Fact]
        public async Task RollbackAsync_ActiveTransaction_DiscardsAllChanges()
        {
            Guid roomId;

            await using (var session = new DbSession(fixture.ConnectionFactory))
            {
                var roomRepo = new SqliteRoomRepository(session);
                var participantRepo = new SqliteParticipantRepository(session);

                await session.BeginTransactionAsync(CancellationToken.None);

                var room = await roomRepo.CreateRoomAsync("Rolled Back Room");
                await participantRepo.CreateParticipantAsync(room.Id, "Alice");
                roomId = room.Id;

                await session.RollbackAsync(CancellationToken.None);
                Assert.Null(session.Transaction);
            }

            await using var verifySession = new DbSession(fixture.ConnectionFactory);
            var fetched = await new SqliteRoomRepository(verifySession).GetRoomByIdAsync(roomId);

            Assert.Null(fetched);
        }

        [Fact]
        public async Task DisposeAsync_UncommittedTransaction_RollsBackChangesAutomatically()
        {
            Guid roomId;

            await using (var session = new DbSession(fixture.ConnectionFactory))
            {
                var roomRepo = new SqliteRoomRepository(session);

                await session.BeginTransactionAsync(CancellationToken.None);
                var room = await roomRepo.CreateRoomAsync("Uncommitted Room");
                roomId = room.Id;
            }

            await using var verifySession = new DbSession(fixture.ConnectionFactory);
            var fetched = await new SqliteRoomRepository(verifySession).GetRoomByIdAsync(roomId);

            Assert.Null(fetched);
        }

        [Fact]
        public async Task BeginTransactionAsync_WhenAlreadyStarted_ThrowsInvalidOperationException()
        {
            await using var session = new DbSession(fixture.ConnectionFactory);
            await session.BeginTransactionAsync(CancellationToken.None);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => session.BeginTransactionAsync(CancellationToken.None));
        }

        [Fact]
        public async Task CommitAndRollback_WithoutActiveTransaction_ThrowInvalidOperationException()
        {
            await using var session = new DbSession(fixture.ConnectionFactory);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => session.CommitAsync(CancellationToken.None));
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => session.RollbackAsync(CancellationToken.None));
        }
    }
}
