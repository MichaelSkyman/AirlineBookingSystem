using System.Data;
using AirlineBooking.DAL.Data;

namespace AirlineBooking.DAL.GiaoDich;

public sealed class HuyPhieuQuaHanRepository(IDbSession session)
{
    public async Task<int> QuetAsync(int maNguoiDung, CancellationToken ct)
    {
        await using var command = await session.CreateCommandAsync("dbo.usp_HuyPhieuQuaHan", ct);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add("@MaNguoiDung", SqlDbType.Int).Value = maNguoiDung;

        return await command.ExecuteScalarAsync(ct) is int soPhieu
            ? soPhieu
            : throw new InvalidOperationException("Thủ tục hủy phiếu không trả về số phiếu đã hủy.");
    }
}
