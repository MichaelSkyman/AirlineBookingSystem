using System.Data;
using AirlineBooking.Common.HeThong;
using AirlineBooking.DAL.Data;

namespace AirlineBooking.DAL.HeThong;

public sealed class NhatKyRepository(IDbSession session) : INhatKyRepository
{
    public async Task ThemAsync(BanGhiNhatKy banGhi, CancellationToken ct = default)
    {
        await using var cmd = await session.CreateCommandAsync(
            """
            INSERT INTO NHATKY (MaNguoiDung, ThoiDiem, HanhDong, DoiTuong, GiaTriCu, GiaTriMoi)
            VALUES (@MaNguoiDung, @ThoiDiem, @HanhDong, @DoiTuong, @GiaTriCu, @GiaTriMoi);
            """, ct);
        cmd.Parameters.Add("@MaNguoiDung", SqlDbType.Int).Value = (object?)banGhi.MaNguoiDung ?? DBNull.Value;
        cmd.Parameters.Add("@ThoiDiem", SqlDbType.DateTime2).Value = banGhi.ThoiDiem;
        cmd.Parameters.Add("@HanhDong", SqlDbType.NVarChar, 100).Value = banGhi.HanhDong;
        cmd.Parameters.Add("@DoiTuong", SqlDbType.NVarChar, 100).Value = banGhi.DoiTuong;
        cmd.Parameters.Add("@GiaTriCu", SqlDbType.NVarChar, -1).Value = (object?)banGhi.GiaTriCu ?? DBNull.Value;
        cmd.Parameters.Add("@GiaTriMoi", SqlDbType.NVarChar, -1).Value = (object?)banGhi.GiaTriMoi ?? DBNull.Value;
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
