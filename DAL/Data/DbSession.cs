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

    // Trong runner thử, cả Web con và BLL đều xác minh trên chính kết nối vừa mở.
    private static async Task KiemTraDichThuAsync(SqlConnection connection, CancellationToken ct)
    {
        var cs = new SqlConnectionStringBuilder(connection.ConnectionString);
        const string prefix = "AirlineBookingTv4Test_";
        if (!cs.InitialCatalog.StartsWith(prefix, StringComparison.Ordinal)
            || !Guid.TryParseExact(cs.InitialCatalog[prefix.Length..], "N", out _)
            || cs.DataSource != Environment.GetEnvironmentVariable("AIRLINE_TEST_SERVER")
            || cs.ConnectRetryCount != 0 || cs.Pooling)
            throw new InvalidOperationException("Từ chối catalog ngoài fixture.");
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT CONVERT(nvarchar(128),SERVERPROPERTY('ServerName')),DB_NAME(),CONVERT(int,DB_ID()),create_date FROM sys.databases WHERE database_id=DB_ID() AND database_id>4";
        await using var r = await cmd.ExecuteReaderAsync(ct);
        if (!await r.ReadAsync(ct) || !string.Equals(r.GetString(0), Environment.GetEnvironmentVariable("AIRLINE_TEST_INSTANCE"), StringComparison.OrdinalIgnoreCase)
            || r.GetString(1) != cs.InitialCatalog || cs.ApplicationName != $"TV4Fixture:{r.GetString(1)}:{r.GetInt32(2)}:{r.GetDateTime(3).Ticks}")
            throw new InvalidOperationException("Không xác nhận được định danh fixture.");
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
        try
        {
            await _connection.OpenAsync(cancellationToken);
            if (Environment.GetEnvironmentVariable("AIRLINE_TEST_RUN") != null)
                await KiemTraDichThuAsync(_connection, cancellationToken);
        }
        catch
        {
            await _connection.DisposeAsync();
            _connection = null;
            throw;
        }
        return _connection;
    }
}
