using System.Data;
using Microsoft.Data.SqlClient;

namespace AirlineBooking.DAL.Data;

/// <summary>
/// Một kết nối và tối đa một giao dịch dùng chung cho mọi repository trong cùng request.
/// Service mở/đóng giao dịch; repository chỉ tạo lệnh bằng CreateCommandAsync.
/// </summary>
public interface IDbSession : IAsyncDisposable, IDisposable
{
    bool InTransaction { get; }

    /// <summary>Tạo lệnh đã gắn sẵn kết nối và giao dịch hiện hành (nếu có).</summary>
    Task<SqlCommand> CreateCommandAsync(string sql, CancellationToken cancellationToken = default);

    Task BeginTransactionAsync(
        IsolationLevel isolationLevel = IsolationLevel.ReadCommitted,
        CancellationToken cancellationToken = default);

    Task CommitAsync(CancellationToken cancellationToken = default);

    /// <summary>Hủy giao dịch. Không làm gì nếu không có giao dịch.</summary>
    Task RollbackAsync(CancellationToken cancellationToken = default);
}
