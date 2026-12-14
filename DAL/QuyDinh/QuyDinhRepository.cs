using System.Data;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Loi;
using AirlineBooking.DAL.Data;
using Microsoft.Data.SqlClient;

namespace AirlineBooking.DAL.QuyDinh;

public sealed class QuyDinhRepository(IDbSession session) : IQuyDinhRepository
{
    public async Task<IReadOnlyList<ThamSoDto>> LayTatCaThamSoAsync(
        bool khoaCapNhat = false, CancellationToken ct = default)
    {
        if (khoaCapNhat)
        {
            YeuCauGiaoDich();
        }

        var goiY = khoaCapNhat ? " WITH (UPDLOCK, HOLDLOCK)" : "";
        await using var cmd = await session.CreateCommandAsync(
            $"SELECT TenThamSo, GiaTri, MoTa, RowVersion FROM THAMSO{goiY} ORDER BY TenThamSo;", ct);
        await using var doc = await cmd.ExecuteReaderAsync(ct);
        var ketQua = new List<ThamSoDto>();
        while (await doc.ReadAsync(ct))
        {
            ketQua.Add(new ThamSoDto(
                doc.GetString(0),
                doc.GetInt32(1),
                doc.IsDBNull(2) ? null : doc.GetString(2),
                (byte[])doc.GetValue(3)));
        }

        return ketQua;
    }

    public async Task<bool> CapNhatThamSoAsync(
        string tenThamSo, int giaTriMoi, byte[] rowVersionCu, CancellationToken ct = default)
    {
        YeuCauGiaoDich();
        await using var cmd = await session.CreateCommandAsync(
            """
            UPDATE THAMSO
            SET GiaTri = @GiaTri
            WHERE TenThamSo = @Ten AND RowVersion = @RowVersion;
            """, ct);
        cmd.Parameters.Add("@Ten", SqlDbType.VarChar, 50).Value = tenThamSo;
        cmd.Parameters.Add("@GiaTri", SqlDbType.Int).Value = giaTriMoi;
        cmd.Parameters.Add("@RowVersion", SqlDbType.Binary, 8).Value = rowVersionCu;
        return await cmd.ExecuteNonQueryAsync(ct) == 1;
    }

    public async Task<IReadOnlyList<SanBayQuanLyDto>> LayDanhSachSanBayAsync(
        bool khoa = false, CancellationToken ct = default)
    {
        if (khoa)
        {
            YeuCauGiaoDich();
        }

        var goiY = khoa ? " WITH (UPDLOCK, HOLDLOCK)" : "";
        await using var cmd = await session.CreateCommandAsync(
            $"""
            SELECT sb.MaSanBay, sb.TenSanBay, sb.ThanhPho, sb.TrangThai,
                CASE WHEN EXISTS (SELECT 1 FROM CHUYENBAY cb WHERE cb.MaSanBayDi = sb.MaSanBay OR cb.MaSanBayDen = sb.MaSanBay)
                       OR EXISTS (SELECT 1 FROM CT_SANBAYTRUNGGIAN tg WHERE tg.MaSanBay = sb.MaSanBay)
                     THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END
            FROM SANBAY sb{goiY}
            ORDER BY sb.TrangThai DESC, sb.ThanhPho, sb.TenSanBay;
            """, ct);
        await using var doc = await cmd.ExecuteReaderAsync(ct);
        var ketQua = new List<SanBayQuanLyDto>();
        while (await doc.ReadAsync(ct))
        {
            ketQua.Add(DocSanBay(doc));
        }

        return ketQua;
    }

    public async Task<SanBayQuanLyDto?> KhoaSanBayAsync(string maSanBay, CancellationToken ct = default)
    {
        YeuCauGiaoDich();
        await using var cmd = await session.CreateCommandAsync(
            """
            SELECT sb.MaSanBay, sb.TenSanBay, sb.ThanhPho, sb.TrangThai,
                CASE WHEN EXISTS (SELECT 1 FROM CHUYENBAY cb WITH (HOLDLOCK) WHERE cb.MaSanBayDi = sb.MaSanBay OR cb.MaSanBayDen = sb.MaSanBay)
                       OR EXISTS (SELECT 1 FROM CT_SANBAYTRUNGGIAN tg WITH (HOLDLOCK) WHERE tg.MaSanBay = sb.MaSanBay)
                     THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END
            FROM SANBAY sb WITH (UPDLOCK, HOLDLOCK)
            WHERE sb.MaSanBay = @Ma;
            """, ct);
        cmd.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = maSanBay;
        await using var doc = await cmd.ExecuteReaderAsync(ct);
        return await doc.ReadAsync(ct) ? DocSanBay(doc) : null;
    }

    public async Task ThemSanBayAsync(SanBayDto sanBay, CancellationToken ct = default)
    {
        YeuCauGiaoDich();
        await using var cmd = await session.CreateCommandAsync(
            """
            INSERT INTO SANBAY (MaSanBay, TenSanBay, ThanhPho, TrangThai)
            VALUES (@Ma, @Ten, @ThanhPho, @TrangThai);
            """, ct);
        GanThamSoSanBay(cmd, sanBay);
        try
        {
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (SqlException e) when (e.Number is 2601 or 2627)
        {
            throw new XungDotException("Mã sân bay hoặc tên sân bay đã tồn tại.");
        }
    }

    public async Task CapNhatSanBayAsync(SanBayDto sanBay, CancellationToken ct = default)
    {
        YeuCauGiaoDich();
        await using var cmd = await session.CreateCommandAsync(
            """
            UPDATE SANBAY
            SET TenSanBay = @Ten, ThanhPho = @ThanhPho, TrangThai = @TrangThai
            WHERE MaSanBay = @Ma;
            """, ct);
        GanThamSoSanBay(cmd, sanBay);
        try
        {
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (SqlException e) when (e.Number is 2601 or 2627)
        {
            throw new XungDotException("Tên sân bay đã tồn tại.");
        }
    }

    public async Task XoaSanBayAsync(string maSanBay, CancellationToken ct = default)
    {
        YeuCauGiaoDich();
        await using var cmd = await session.CreateCommandAsync(
            "DELETE FROM SANBAY WHERE MaSanBay = @Ma;", ct);
        cmd.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = maSanBay;
        try
        {
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (SqlException e) when (e.Number == 547)
        {
            throw new DuLieuKhongHopLeException(
                "Không thể xóa sân bay đang được tham chiếu; chỉ có thể chuyển sang ngừng sử dụng.", "BR-6.4");
        }
    }

    public async Task<IReadOnlyList<HangVeQuanLyDto>> LayDanhSachHangVeAsync(
        bool khoa = false, CancellationToken ct = default)
    {
        if (khoa)
        {
            YeuCauGiaoDich();
        }

        var goiY = khoa ? " WITH (UPDLOCK, HOLDLOCK)" : "";
        await using var cmd = await session.CreateCommandAsync(
            $"""
            SELECT hv.MaHangVe, hv.TenHangVe, hv.TiLeDonGia, hv.TrangThai,
                CASE WHEN EXISTS (SELECT 1 FROM CT_HANGVE_CHUYENBAY ct WHERE ct.MaHangVe = hv.MaHangVe)
                       OR EXISTS (SELECT 1 FROM VE v WHERE v.MaHangVe = hv.MaHangVe)
                       OR EXISTS (SELECT 1 FROM PHIEUDATCHO p WHERE p.MaHangVe = hv.MaHangVe)
                     THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END
            FROM HANGVE hv{goiY}
            ORDER BY hv.TrangThai DESC, hv.MaHangVe;
            """, ct);
        await using var doc = await cmd.ExecuteReaderAsync(ct);
        var ketQua = new List<HangVeQuanLyDto>();
        while (await doc.ReadAsync(ct))
        {
            ketQua.Add(DocHangVe(doc));
        }

        return ketQua;
    }

    public async Task<HangVeQuanLyDto?> KhoaHangVeAsync(string maHangVe, CancellationToken ct = default)
    {
        YeuCauGiaoDich();
        await using var cmd = await session.CreateCommandAsync(
            """
            SELECT hv.MaHangVe, hv.TenHangVe, hv.TiLeDonGia, hv.TrangThai,
                CASE WHEN EXISTS (SELECT 1 FROM CT_HANGVE_CHUYENBAY ct WITH (HOLDLOCK) WHERE ct.MaHangVe = hv.MaHangVe)
                       OR EXISTS (SELECT 1 FROM VE v WITH (HOLDLOCK) WHERE v.MaHangVe = hv.MaHangVe)
                       OR EXISTS (SELECT 1 FROM PHIEUDATCHO p WITH (HOLDLOCK) WHERE p.MaHangVe = hv.MaHangVe)
                     THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END
            FROM HANGVE hv WITH (UPDLOCK, HOLDLOCK)
            WHERE hv.MaHangVe = @Ma;
            """, ct);
        cmd.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = maHangVe;
        await using var doc = await cmd.ExecuteReaderAsync(ct);
        return await doc.ReadAsync(ct) ? DocHangVe(doc) : null;
    }

    public async Task ThemHangVeAsync(HangVeDto hangVe, CancellationToken ct = default)
    {
        YeuCauGiaoDich();
        await using var cmd = await session.CreateCommandAsync(
            """
            INSERT INTO HANGVE (MaHangVe, TenHangVe, TiLeDonGia, TrangThai)
            VALUES (@Ma, @Ten, @TiLe, @TrangThai);
            """, ct);
        GanThamSoHangVe(cmd, hangVe);
        try
        {
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (SqlException e) when (e.Number is 2601 or 2627)
        {
            throw new XungDotException("Mã hạng vé hoặc tên hạng vé đã tồn tại.");
        }
    }

    public async Task CapNhatHangVeAsync(HangVeDto hangVe, CancellationToken ct = default)
    {
        YeuCauGiaoDich();
        await using var cmd = await session.CreateCommandAsync(
            """
            UPDATE HANGVE
            SET TenHangVe = @Ten, TiLeDonGia = @TiLe, TrangThai = @TrangThai
            WHERE MaHangVe = @Ma;
            """, ct);
        GanThamSoHangVe(cmd, hangVe);
        try
        {
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (SqlException e) when (e.Number is 2601 or 2627)
        {
            throw new XungDotException("Tên hạng vé đã tồn tại.");
        }
    }

    public async Task XoaHangVeAsync(string maHangVe, CancellationToken ct = default)
    {
        YeuCauGiaoDich();
        await using var cmd = await session.CreateCommandAsync(
            "DELETE FROM HANGVE WHERE MaHangVe = @Ma;", ct);
        cmd.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = maHangVe;
        try
        {
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (SqlException e) when (e.Number == 547)
        {
            throw new DuLieuKhongHopLeException(
                "Không thể xóa hạng vé đang được tham chiếu; chỉ có thể chuyển sang ngừng sử dụng.", "BR-6.4");
        }
    }

    private static SanBayQuanLyDto DocSanBay(SqlDataReader doc) => new(
        doc.GetString(0),
        doc.GetString(1),
        doc.GetString(2),
        doc.GetBoolean(3),
        doc.GetBoolean(4));

    private static HangVeQuanLyDto DocHangVe(SqlDataReader doc) => new(
        doc.GetString(0),
        doc.GetString(1),
        doc.GetDecimal(2),
        doc.GetBoolean(3),
        doc.GetBoolean(4));

    private static void GanThamSoSanBay(SqlCommand cmd, SanBayDto sb)
    {
        cmd.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = sb.MaSanBay;
        cmd.Parameters.Add("@Ten", SqlDbType.NVarChar, 100).Value = sb.TenSanBay;
        cmd.Parameters.Add("@ThanhPho", SqlDbType.NVarChar, 100).Value = sb.ThanhPho;
        cmd.Parameters.Add("@TrangThai", SqlDbType.Bit).Value = sb.TrangThai;
    }

    private static void GanThamSoHangVe(SqlCommand cmd, HangVeDto hv)
    {
        cmd.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = hv.MaHangVe;
        cmd.Parameters.Add("@Ten", SqlDbType.NVarChar, 50).Value = hv.TenHangVe;
        var pTiLe = cmd.Parameters.Add("@TiLe", SqlDbType.Decimal);
        pTiLe.Precision = 5;
        pTiLe.Scale = 2;
        pTiLe.Value = hv.TiLeDonGia;
        cmd.Parameters.Add("@TrangThai", SqlDbType.Bit).Value = hv.TrangThai;
    }

    private void YeuCauGiaoDich()
    {
        if (!session.InTransaction)
        {
            throw new InvalidOperationException("Thao tác cần một giao dịch đang mở.");
        }
    }
}
