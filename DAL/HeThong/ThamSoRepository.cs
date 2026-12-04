using System.Data;
using AirlineBooking.DAL.Data;

namespace AirlineBooking.DAL.HeThong;

public sealed class ThamSoRepository(IDbSession session) : IThamSoRepository
{
    public async Task<int?> LayGiaTriAsync(string tenThamSo, CancellationToken ct = default)
    {
        await using var cmd = await session.CreateCommandAsync(
            "SELECT GiaTri FROM THAMSO WHERE TenThamSo = @Ten;", ct);
        cmd.Parameters.Add("@Ten", SqlDbType.VarChar, 50).Value = tenThamSo;
        return await cmd.ExecuteScalarAsync(ct) is int giaTri ? giaTri : null;
    }
}
