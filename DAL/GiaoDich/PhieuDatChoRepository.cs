using System.Data;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Enums;
using AirlineBooking.DAL.Data;

namespace AirlineBooking.DAL.GiaoDich;

public sealed class PhieuDatChoRepository(IDbSession session) : IPhieuDatChoRepository
{
    private const string CotPhieu = """
        SELECT MaPhieuDat, MaChuyenBay, MaHangVe, HoTenHanhKhach, CMND, DienThoai, GiaTien, NgayDat, TrangThai, MaNguoiDung
        FROM PHIEUDATCHO
        """;

    public Task<PhieuDatChoDto?> LayAsync(string maPhieuDat, CancellationToken ct = default) =>
        DocAsync(CotPhieu + " WHERE MaPhieuDat = @MaPhieuDat;", maPhieuDat, ct);

    public async Task<IReadOnlyList<PhieuDatChoDto>> TimTheoHanhKhachAsync(
        string? cmnd, string? dienThoai, CancellationToken ct = default)
    {
        await using var cmd = await session.CreateCommandAsync(CotPhieu + "\n" + """
             WHERE (@CMND IS NULL OR CMND = @CMND)
               AND (@DienThoai IS NULL OR DienThoai = @DienThoai)
             ORDER BY NgayDat DESC, MaPhieuDat DESC
             OPTION (RECOMPILE);
             """, ct);
        cmd.Parameters.Add("@CMND", SqlDbType.VarChar, 12).Value = (object?)cmnd ?? DBNull.Value;
        cmd.Parameters.Add("@DienThoai", SqlDbType.VarChar, 10).Value = (object?)dienThoai ?? DBNull.Value;
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        var ds = new List<PhieuDatChoDto>();
        while (await reader.ReadAsync(ct))
        {
            ds.Add(DocPhieu(reader));
        }
        return ds;
    }

    public Task<PhieuDatChoDto?> LayDeSuaAsync(string maPhieuDat, CancellationToken ct = default)
    {
        session.YeuCauGiaoDich();
        return DocAsync(CotPhieu + " WITH (UPDLOCK, HOLDLOCK) WHERE MaPhieuDat = @MaPhieuDat;", maPhieuDat, ct);
    }

    public async Task<PhieuDatChoDto> ThemAsync(DuLieuChungTu duLieu, DateTime thoiDiemUtc7, CancellationToken ct = default)
    {
        var (ma, thoiDiem) = await MaChungTuSql.CapMaPhieuAsync(session, thoiDiemUtc7, ct);
        await using var cmd = await session.CreateCommandAsync(
            """
            INSERT INTO PHIEUDATCHO (MaPhieuDat, MaChuyenBay, MaHangVe, HoTenHanhKhach, CMND, DienThoai, GiaTien, NgayDat, TrangThai, MaNguoiDung)
            VALUES (@MaPhieuDat, @MaChuyenBay, @MaHangVe, @HoTen, @CMND, @DienThoai, @GiaTien, @NgayDat, @DangCho, @MaNguoiDung);
            """, ct);
        cmd.GanDuLieu(duLieu);
        cmd.Parameters.Add("@MaPhieuDat", SqlDbType.VarChar, 15).Value = ma;
        cmd.Parameters.Add("@NgayDat", SqlDbType.DateTime2).Value = thoiDiem;
        cmd.Parameters.Add("@DangCho", SqlDbType.TinyInt).Value = (byte)TrangThaiPhieuDat.DangCho;
        await cmd.ExecuteNonQueryAsync(ct);

        return new PhieuDatChoDto(ma, duLieu.MaChuyenBay, duLieu.MaHangVe, duLieu.HanhKhach.HoTenHanhKhach,
            duLieu.HanhKhach.CMND, duLieu.HanhKhach.DienThoai, duLieu.GiaTien, thoiDiem,
            TrangThaiPhieuDat.DangCho, duLieu.MaNguoiDung);
    }

    public async Task<bool> ChuyenTuDangChoAsync(string maPhieuDat, TrangThaiPhieuDat trangThaiMoi, CancellationToken ct = default)
    {
        session.YeuCauGiaoDich();
        if (trangThaiMoi is not (TrangThaiPhieuDat.DaXuatVe or TrangThaiPhieuDat.DaHuy))
        {
            throw new ArgumentOutOfRangeException(nameof(trangThaiMoi));
        }

        await using var cmd = await session.CreateCommandAsync(
            """
            UPDATE PHIEUDATCHO SET TrangThai = @TrangThaiMoi
            WHERE MaPhieuDat = @MaPhieuDat AND TrangThai = @DangCho;
            """, ct);
        cmd.Parameters.Add("@MaPhieuDat", SqlDbType.VarChar, 15).Value = maPhieuDat;
        cmd.Parameters.Add("@TrangThaiMoi", SqlDbType.TinyInt).Value = (byte)trangThaiMoi;
        cmd.Parameters.Add("@DangCho", SqlDbType.TinyInt).Value = (byte)TrangThaiPhieuDat.DangCho;
        return await cmd.ExecuteNonQueryAsync(ct) == 1;
    }

    private async Task<PhieuDatChoDto?> DocAsync(string sql, string maPhieuDat, CancellationToken ct)
    {
        await using var cmd = await session.CreateCommandAsync(sql, ct);
        cmd.Parameters.Add("@MaPhieuDat", SqlDbType.VarChar, 15).Value = maPhieuDat;
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? DocPhieu(reader) : null;
    }

    private static PhieuDatChoDto DocPhieu(System.Data.Common.DbDataReader reader) =>
        new(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
            reader.GetString(4), reader.GetString(5), reader.GetDecimal(6), reader.GetDateTime(7),
            (TrangThaiPhieuDat)reader.GetByte(8), reader.GetInt32(9));
}
