using EvenSteven.Infrastructure.Storage.ConnectionFactory;
using EvenSteven.Infrastructure.Storage.Repositories;
using EvenSteven.Infrastructure.Storage.Repositories.Interfaces;

namespace EvenSteven.RepositoryTests
{
    public class SqliteClassFixture : IAsyncDisposable
    {
        public TestDatabase Database { get; }
        public IDbConnectionFactory ConnectionFactory { get; }
        public IRoomRepository RoomRepository { get; }
        public IParticipantRepository ParticipantRepository { get; }
        public IExpenseRepository ExpenseRepository { get; }

        public SqliteClassFixture()
        {
            Database = TestDatabase.Create();

            var connectionFactory = new SqliteConnectionFactory(Database.ConnectionString);

            ConnectionFactory = connectionFactory;
            RoomRepository = new SqliteRoomRepository(connectionFactory);
            ParticipantRepository = new SqliteParticipantRepository(connectionFactory);
            ExpenseRepository = new SqliteExpenseRepository(connectionFactory);
        }

        public ValueTask DisposeAsync()
        {
            GC.SuppressFinalize(this);
            return Database.DisposeAsync();
        }
    }
}
