using System.Data;
using Microsoft.Data.SqlClient;

namespace AirlineBooking.DAL.Data;

/// <summary>
/// Đăng ký theo phạm vi request (Scoped). Không dùng chung một thể hiện cho nhiều luồng song song.
/// Giao dịch chưa Commit sẽ bị rollback khi phiên bị hủy (SA-1).
/// </summary>
public sealed class DbSession : IDbSession
{
    private readonly string _connectionString;
    private SqlConnection? _connection;
    private SqlTransaction? _transaction;
    private bool _disposed;

    public DbSession(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _connectionString = connectionString;
    }

    public bool InTransaction => _transaction is not null;

    public async Task<SqlCommand> CreateCommandAsync(string sql, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);
        var connection = await GetOpenConnectionAsync(cancellationToken);

        // Nếu SQL Server đã tự hủy giao dịch (deadlock, XACT_ABORT) thì không được chạy tiếp,
        // vì lệnh mới sẽ tự commit ngoài giao dịch.
        if (_transaction is { Connection: null })
        {
            throw new InvalidOperationException("Giao dịch đã bị máy chủ CSDL hủy. Hãy rollback và làm lại.");
        }

        var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Transaction = _transaction;
        return command;
    }

    public async Task BeginTransactionAsync(
        IsolationLevel isolationLevel = IsolationLevel.ReadCommitted,
        CancellationToken cancellationToken = default)
    {
        if (_transaction is not null)
        {
            throw new InvalidOperationException("Đang có giao dịch mở, không hỗ trợ giao dịch lồng nhau.");
        }

        var connection = await GetOpenConnectionAsync(cancellationToken);
        _transaction = (SqlTransaction)await connection.BeginTransactionAsync(isolationLevel, cancellationToken);
    }

    public async Task CommitAsync(CancellationToken cancellationToken = default)
    {
        var transaction = _transaction
            ?? throw new InvalidOperationException("Không có giao dịch để commit.");
        try
        {
            await transaction.CommitAsync(cancellationToken);
        }
        finally
        {
            _transaction = null;
            await transaction.DisposeAsync();
        }
    }

    public async Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        var transaction = _transaction;
        if (transaction is null)
        {
            return;
        }

        try
        {
            if (transaction.Connection is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }
        }
        finally
        {
            _transaction = null;
            await transaction.DisposeAsync();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _transaction?.Dispose(); // Dispose giao dịch chưa commit sẽ rollback.
        _transaction = null;
        _connection?.Dispose();
        _connection = null;
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_transaction is not null)
        {
            await _transaction.DisposeAsync();
            _transaction = null;
        }

        if (_connection is not null)
        {
            await _connection.DisposeAsync();
            _connection = null;
        }
    }

    private async Task<SqlConnection> GetOpenConnectionAsync(CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (_connection is { State: ConnectionState.Open })
        {
            return _connection;
        }

        if (_transaction is not null)
        {
            throw new InvalidOperationException("Mất kết nối khi đang có giao dịch.");
        }

        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }

        _connection = new SqlConnection(_connectionString);
        await _connection.OpenAsync(cancellationToken);
        return _connection;
    }
}
