using System.Data;
using AirlineBooking.Common.DTOs;
using AirlineBooking.DAL.Data;

namespace AirlineBooking.DAL.GiaoDich;

public sealed class VeRepository(IDbSession session) : IVeRepository
{
    public async Task<string?> MaVeTheoPhieuAsync(string maPhieuDat, CancellationToken ct = default)
    {
        await using var cmd = await session.CreateCommandAsync("SELECT MaVe FROM VE WHERE MaPhieuDat = @MaPhieuDat;", ct);
        cmd.Parameters.Add("@MaPhieuDat", SqlDbType.VarChar, 15).Value = maPhieuDat;
        return await cmd.ExecuteScalarAsync(ct) as string;
    }

    public async Task<VeDto?> LayAsync(string maVe, CancellationToken ct = default)
    {
        await using var cmd = await session.CreateCommandAsync(
            """
            SELECT MaVe, MaChuyenBay, MaHangVe, MaPhieuDat, HoTenHanhKhach, CMND, DienThoai, GiaTien, NgayBan, MaNguoiDung
            FROM VE WHERE MaVe = @MaVe;
            """, ct);
        cmd.Parameters.Add("@MaVe", SqlDbType.VarChar, 15).Value = maVe;
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct)
            ? new VeDto(reader.GetString(0), reader.GetString(1), reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetString(3), reader.GetString(4), reader.GetString(5),
                reader.GetString(6), reader.GetDecimal(7), reader.GetDateTime(8), reader.GetInt32(9))
            : null;
    }

    public async Task<VeDto> ThemAsync(
        DuLieuChungTu duLieu, string? maPhieuDat, DateTime thoiDiemUtc7, CancellationToken ct = default)
    {
        var (ma, thoiDiem) = await MaChungTuSql.CapMaVeAsync(session, thoiDiemUtc7, ct);
        await using var cmd = await session.CreateCommandAsync(
            """
            INSERT INTO VE (MaVe, MaChuyenBay, MaHangVe, MaPhieuDat, HoTenHanhKhach, CMND, DienThoai, GiaTien, NgayBan, MaNguoiDung)
            VALUES (@MaVe, @MaChuyenBay, @MaHangVe, @MaPhieuDat, @HoTen, @CMND, @DienThoai, @GiaTien, @NgayBan, @MaNguoiDung);
            """, ct);
        cmd.GanDuLieu(duLieu);
        cmd.Parameters.Add("@MaVe", SqlDbType.VarChar, 15).Value = ma;
        cmd.Parameters.Add("@MaPhieuDat", SqlDbType.VarChar, 15).Value = (object?)maPhieuDat ?? DBNull.Value;
        cmd.Parameters.Add("@NgayBan", SqlDbType.DateTime2).Value = thoiDiem;
        await cmd.ExecuteNonQueryAsync(ct);

        return new VeDto(ma, duLieu.MaChuyenBay, duLieu.MaHangVe, maPhieuDat, duLieu.HanhKhach.HoTenHanhKhach,
            duLieu.HanhKhach.CMND, duLieu.HanhKhach.DienThoai, duLieu.GiaTien, thoiDiem, duLieu.MaNguoiDung);
    }
}
