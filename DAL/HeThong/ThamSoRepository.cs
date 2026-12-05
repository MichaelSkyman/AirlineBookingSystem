using System.Data;
using AirlineBooking.DAL.Data;

namespace AirlineBooking.DAL.HeThong;

public sealed class ThamSoRepository(IDbSession session) : IThamSoRepository
{
    public Task<int?> LayGiaTriAsync(string tenThamSo, CancellationToken ct = default) =>
        DocGiaTriAsync("SELECT GiaTri FROM THAMSO WHERE TenThamSo = @Ten;", tenThamSo, ct);

    public Task<int?> KhoaGiaTriAsync(string tenThamSo, CancellationToken ct = default)
    {
        if (!session.InTransaction)
        {
            throw new InvalidOperationException("Thao tác cần một giao dịch đang mở.");
        }

        return DocGiaTriAsync("SELECT GiaTri FROM THAMSO WITH (HOLDLOCK) WHERE TenThamSo = @Ten;", tenThamSo, ct);
    }

    private async Task<int?> DocGiaTriAsync(string sql, string tenThamSo, CancellationToken ct)
    {
        await using var cmd = await session.CreateCommandAsync(sql, ct);
        cmd.Parameters.Add("@Ten", SqlDbType.VarChar, 50).Value = tenThamSo;
        return await cmd.ExecuteScalarAsync(ct) is int giaTri ? giaTri : null;
    }
}
