using System.Data;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Enums;
using AirlineBooking.DAL.Data;
using Microsoft.Data.SqlClient;

namespace AirlineBooking.DAL.GiaoDich;

public sealed class SucChuaRepository(IDbSession session) : ISucChuaRepository
{
    private const string SqlHangConGhe = """
        SELECT MaHangVe, TenHangVe, TiLeDonGia, SoGheTrong
        FROM (
            SELECT h.MaHangVe, h.TenHangVe, h.TiLeDonGia,
                   c.SoGhe
                       - (SELECT COUNT_BIG(*) FROM VE v WHERE v.MaChuyenBay = c.MaChuyenBay AND v.MaHangVe = c.MaHangVe)
                       - (SELECT COUNT_BIG(*) FROM PHIEUDATCHO p
                          WHERE p.MaChuyenBay = c.MaChuyenBay AND p.MaHangVe = c.MaHangVe AND p.TrangThai = @DangCho) AS SoGheTrong
            FROM CT_HANGVE_CHUYENBAY c
            JOIN HANGVE h ON h.MaHangVe = c.MaHangVe
            WHERE c.MaChuyenBay = @MaChuyenBay
              AND (@MaHangVeBoQua IS NULL OR c.MaHangVe <> @MaHangVeBoQua)
              AND h.TrangThai = 1
        ) AS ds
        WHERE ds.SoGheTrong > 0
        ORDER BY ds.MaHangVe;
        """;

    public async Task<ChuyenVaHangConGhe?> DocHangConGheAsync(string maChuyenBay, CancellationToken ct)
    {
        const string sqlChuyen = """
            SELECT MaChuyenBay, MaSanBayDi, MaSanBayDen, NgayGioKhoiHanh, ThoiGianBay, DonGia, DaXoa
            FROM CHUYENBAY WHERE MaChuyenBay = @MaChuyenBay;
            """;
        await using var cmd = await session.CreateCommandAsync(sqlChuyen + "\n" + SqlHangConGhe, ct);
        ThemThamSoHangConGhe(cmd, maChuyenBay, null);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct))
        {
            return null;
        }

        var chuyen = DocChuyen(reader);
        await reader.NextResultAsync(ct);
        var hang = new List<HangVeDto>();
        while (await reader.ReadAsync(ct))
        {
            hang.Add(new HangVeDto(reader.GetString(0), reader.GetString(1), reader.GetDecimal(2), true));
        }
        return new ChuyenVaHangConGhe(chuyen, hang);
    }

    private static ChuyenBayDto DocChuyen(IDataRecord reader) =>
        new(reader.GetString(0), reader.GetString(1), reader.GetString(2),
            reader.GetDateTime(3), reader.GetInt32(4), reader.GetDecimal(5), reader.GetBoolean(6));

    private static HangVeDto DocHang(IDataRecord reader) =>
        new(reader.GetString(0), reader.GetString(1), reader.GetDecimal(2), reader.GetBoolean(3));

    public Task<SucChuaGiaoDich?> DocAsync(string maChuyenBay, string maHangVe, CancellationToken ct = default) =>
        DocCapAsync(maChuyenBay, maHangVe, coKhoa: false, ct);

    public Task<SucChuaGiaoDich?> KhoaVaDocAsync(string maChuyenBay, string maHangVe, CancellationToken ct = default)
    {
        session.YeuCauGiaoDich();
        return DocCapAsync(maChuyenBay, maHangVe, coKhoa: true, ct);
    }

    private async Task<SucChuaGiaoDich?> DocCapAsync(string maChuyenBay, string maHangVe, bool coKhoa, CancellationToken ct)
    {
        // Chỉ nội suy các lock hint cố định. Toàn bộ giá trị đầu vào dùng tham số SQL.
        var khoaChuyen = coKhoa ? "WITH (UPDLOCK, HOLDLOCK, INDEX(PK_CHUYENBAY))" : "";
        var khoaDanhMuc = coKhoa ? "WITH (HOLDLOCK)" : "";
        // BM1 khóa chuyến trước khi kiểm tra vé/phiếu. Cùng lấy U ngay từ đầu để tránh
        // giữ S trên chuyến khi INSERT phải chờ khóa khoảng của BM1.
        var khoaGhi = coKhoa ? "WITH (UPDLOCK, HOLDLOCK)" : "";
        await using var cmd = await session.CreateCommandAsync(
            $"""
            SELECT MaChuyenBay, MaSanBayDi, MaSanBayDen, NgayGioKhoiHanh, ThoiGianBay, DonGia, DaXoa
            FROM CHUYENBAY {khoaChuyen}
            WHERE MaChuyenBay = @MaChuyenBay;

            SELECT MaHangVe, TenHangVe, TiLeDonGia, TrangThai
            FROM HANGVE {khoaDanhMuc}
            WHERE MaHangVe = @MaHangVe;

            DECLARE @SoGhe int;
            SELECT @SoGhe = SoGhe
            FROM CT_HANGVE_CHUYENBAY {khoaGhi}
            WHERE MaChuyenBay = @MaChuyenBay AND MaHangVe = @MaHangVe;

            SELECT @SoGhe, @SoGhe
                - (SELECT COUNT_BIG(*) FROM VE WHERE MaChuyenBay = @MaChuyenBay AND MaHangVe = @MaHangVe)
                - (SELECT COUNT_BIG(*) FROM PHIEUDATCHO
                   WHERE MaChuyenBay = @MaChuyenBay AND MaHangVe = @MaHangVe AND TrangThai = @DangCho)
            WHERE @SoGhe IS NOT NULL;
            """, ct);
        cmd.Parameters.Add("@MaChuyenBay", SqlDbType.VarChar, 10).Value = maChuyenBay;
        cmd.Parameters.Add("@MaHangVe", SqlDbType.VarChar, 10).Value = maHangVe;
        cmd.Parameters.Add("@DangCho", SqlDbType.TinyInt).Value = (byte)TrangThaiPhieuDat.DangCho;

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct))
        {
            return null;
        }

        var chuyenBay = DocChuyen(reader);

        await reader.NextResultAsync(ct);
        if (!await reader.ReadAsync(ct))
        {
            return null;
        }

        var hangVe = DocHang(reader);

        await reader.NextResultAsync(ct);
        return await reader.ReadAsync(ct)
            ? new SucChuaGiaoDich(chuyenBay, hangVe, reader.GetInt32(0), reader.GetInt64(1))
            : null;
    }

    public async Task<IReadOnlyList<HangVeConGheDto>> DocHangConGheAsync(
        string maChuyenBay, string maHangVeBoQua, CancellationToken ct = default)
    {
        await using var cmd = await session.CreateCommandAsync(SqlHangConGhe, ct);
        ThemThamSoHangConGhe(cmd, maChuyenBay, maHangVeBoQua);

        var ketQua = new List<HangVeConGheDto>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            ketQua.Add(new HangVeConGheDto(
                reader.GetString(0), reader.GetString(1), reader.GetDecimal(2), reader.GetInt64(3)));
        }

        return ketQua;
    }

    private static void ThemThamSoHangConGhe(SqlCommand cmd, string maChuyenBay, string? maHangVeBoQua)
    {
        cmd.Parameters.Add("@MaChuyenBay", SqlDbType.VarChar, 10).Value = maChuyenBay;
        cmd.Parameters.Add("@MaHangVeBoQua", SqlDbType.VarChar, 10).Value = (object?)maHangVeBoQua ?? DBNull.Value;
        cmd.Parameters.Add("@DangCho", SqlDbType.TinyInt).Value = (byte)TrangThaiPhieuDat.DangCho;
    }
}
