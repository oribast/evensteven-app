using EvenSteven.Infrastructure.Storage.ConnectionFactory;
using EvenSteven.Infrastructure.Storage.DbSession;
using EvenSteven.Infrastructure.Storage.Repositories;
using EvenSteven.Infrastructure.Storage.Repositories.Interfaces;

namespace EvenSteven.RepositoryTests
{
    public class SqliteClassFixture : IAsyncDisposable
    {
        public TestDatabase Database { get; }
        public IDbConnectionFactory ConnectionFactory { get; }
        public DbSession DbSession { get; }
        public IRoomRepository RoomRepository { get; }
        public IParticipantRepository ParticipantRepository { get; }
        public IParticipantDeviceRepository ParticipantDeviceRepository { get; }
        public IExpenseRepository ExpenseRepository { get; }

        public SqliteClassFixture()
        {
            Database = TestDatabase.Create();

            var connectionFactory = new SqliteConnectionFactory(Database.ConnectionString);
            var dbSession = new DbSession(connectionFactory);

            ConnectionFactory = connectionFactory;
            DbSession = dbSession;
            RoomRepository = new SqliteRoomRepository(dbSession);
            ParticipantRepository = new SqliteParticipantRepository(dbSession);
            ParticipantDeviceRepository = new SqliteParticipantDeviceRepository(dbSession);
            ExpenseRepository = new SqliteExpenseRepository(dbSession);
        }

        public async ValueTask DisposeAsync()
        {
            GC.SuppressFinalize(this);
            await DbSession.DisposeAsync();
            await Database.DisposeAsync();
        }
    }
}
