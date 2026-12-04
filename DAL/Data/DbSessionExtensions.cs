using System.Data;

namespace AirlineBooking.DAL.Data;

public static class DbSessionExtensions
{
    /// <summary>Chạy một khối việc trong giao dịch: xong thì commit, có lỗi thì rollback rồi ném lại.</summary>
    public static async Task<T> ExecuteInTransactionAsync<T>(
        this IDbSession session,
        Func<CancellationToken, Task<T>> action,
        IsolationLevel isolationLevel = IsolationLevel.ReadCommitted,
        CancellationToken cancellationToken = default)
    {
        await session.BeginTransactionAsync(isolationLevel, cancellationToken);
        try
        {
            var result = await action(cancellationToken);
            await session.CommitAsync(cancellationToken);
            return result;
        }
        catch
        {
            try
            {
                await session.RollbackAsync(CancellationToken.None);
            }
            catch (Exception)
            {
                // Giữ nguyên lỗi gốc; giao dịch chưa commit vẫn bị hủy khi đóng kết nối.
            }

            throw;
        }
    }

    public static Task ExecuteInTransactionAsync(
        this IDbSession session,
        Func<CancellationToken, Task> action,
        IsolationLevel isolationLevel = IsolationLevel.ReadCommitted,
        CancellationToken cancellationToken = default) =>
        session.ExecuteInTransactionAsync(
            async ct =>
            {
                await action(ct);
                return true;
            },
            isolationLevel,
            cancellationToken);
}
