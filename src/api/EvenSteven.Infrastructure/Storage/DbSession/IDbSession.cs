using System.Data;
using System.Data.Common;

namespace EvenSteven.Infrastructure.Storage.DbSession
{
    public interface IDbSession
    {
        IDbTransaction? Transaction { get; }

        Task<DbConnection> GetConnectionAsync(CancellationToken ct);
        Task BeginTransactionAsync(CancellationToken ct);
        Task CommitAsync(CancellationToken ct);
        Task RollbackAsync(CancellationToken ct);
    }
}
