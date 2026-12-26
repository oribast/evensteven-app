using System.Data;
using System.Data.Common;

using EvenSteven.Infrastructure.Storage.ConnectionFactory;

namespace EvenSteven.Infrastructure.Storage.DbSession;

public sealed class DbSession(IDbConnectionFactory connectionFactory) : IDbSession, IAsyncDisposable
{
    private DbConnection? _connection;
    private DbTransaction? _transaction;

    public IDbTransaction? Transaction => _transaction;

    public async Task<DbConnection> GetConnectionAsync(CancellationToken ct)
    {
        _connection ??= await connectionFactory.CreateOpenedConnectionAsync(ct);

        return _connection;
    }

    public async Task BeginTransactionAsync(CancellationToken ct)
    {
        if (_transaction is not null)
        {
            throw new InvalidOperationException("Transaction is already started");
        }

        var connection = await GetConnectionAsync(ct);
        _transaction = await connection.BeginTransactionAsync(ct);
    }

    public async Task CommitAsync(CancellationToken ct)
    {
        if (_transaction is null)
        {
            throw new InvalidOperationException("No active transaction");
        }

        await _transaction.CommitAsync(ct);
        await _transaction.DisposeAsync();

        _transaction = null;
    }

    public async Task RollbackAsync(CancellationToken ct)
    {
        if (_transaction is null)
        {
            throw new InvalidOperationException("No active transaction");
        }

        await _transaction.RollbackAsync(ct);
        await _transaction.DisposeAsync();

        _transaction = null;
    }

    public async ValueTask DisposeAsync()
    {
        if (_transaction is not null)
        {
            await _transaction.RollbackAsync();
            await _transaction.DisposeAsync();

            _transaction = null;
        }

        if (_connection is not null)
        {
            await _connection.DisposeAsync();
            _connection = null;
        }
    }
}
