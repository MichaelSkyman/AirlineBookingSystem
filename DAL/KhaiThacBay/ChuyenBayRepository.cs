using System.Data;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Enums;
using AirlineBooking.Common.Loi;
using AirlineBooking.DAL.Data;
using Microsoft.Data.SqlClient;

namespace AirlineBooking.DAL.KhaiThacBay;

public sealed class ChuyenBayRepository(IDbSession session) : IChuyenBayRepository
{
    public async Task<IReadOnlyList<TomTatChuyenBayDto>> DanhSachAsync(CancellationToken ct = default)
    {
        await using var cmd = await session.CreateCommandAsync(
            """
            SELECT
                cb.MaChuyenBay, cb.MaSanBayDi, cb.MaSanBayDen, cb.NgayGioKhoiHanh,
                cb.ThoiGianBay, cb.DonGia, cb.DaXoa,
                sbDi.TenSanBay, sbDen.TenSanBay,
                ISNULL(ghe.TongSoGhe, 0),
                ISNULL(ve.SoVe, 0),
                ISNULL(pd.SoPhieu, 0)
            FROM CHUYENBAY cb
            INNER JOIN SANBAY sbDi ON sbDi.MaSanBay = cb.MaSanBayDi
            INNER JOIN SANBAY sbDen ON sbDen.MaSanBay = cb.MaSanBayDen
            OUTER APPLY (
                SELECT SUM(ct.SoGhe) AS TongSoGhe
                FROM CT_HANGVE_CHUYENBAY ct
                WHERE ct.MaChuyenBay = cb.MaChuyenBay
            ) ghe
            OUTER APPLY (
                SELECT COUNT(*) AS SoVe
                FROM VE v
                WHERE v.MaChuyenBay = cb.MaChuyenBay
            ) ve
            OUTER APPLY (
                SELECT COUNT(*) AS SoPhieu
                FROM PHIEUDATCHO p
                WHERE p.MaChuyenBay = cb.MaChuyenBay AND p.TrangThai IN (@DangCho, @DaXuatVe)
            ) pd
            WHERE cb.DaXoa = 0
            ORDER BY cb.NgayGioKhoiHanh DESC, cb.MaChuyenBay ASC;
            """, ct);
        cmd.Parameters.Add("@DangCho", SqlDbType.TinyInt).Value = (byte)TrangThaiPhieuDat.DangCho;
        cmd.Parameters.Add("@DaXuatVe", SqlDbType.TinyInt).Value = (byte)TrangThaiPhieuDat.DaXuatVe;

        await using var doc = await cmd.ExecuteReaderAsync(ct);
        var ketQua = new List<TomTatChuyenBayDto>();
        while (await doc.ReadAsync(ct))
        {
            var cb = DocChuyenBay(doc);
            var soVe = doc.GetInt32(10);
            var soPhieu = doc.GetInt32(11);
            ketQua.Add(new TomTatChuyenBayDto(
                cb,
                doc.GetString(7),
                doc.GetString(8),
                doc.GetInt32(9),
                soVe,
                soPhieu,
                soVe == 0 && soPhieu == 0));
        }

        return ketQua;
    }

    public async Task<ChiTietChuyenBayDto?> LayChiTietAsync(string maChuyenBay, CancellationToken ct = default)
    {
        await using var cmd = await session.CreateCommandAsync(
            """
            SELECT
                cb.MaChuyenBay, cb.MaSanBayDi, cb.MaSanBayDen, cb.NgayGioKhoiHanh,
                cb.ThoiGianBay, cb.DonGia, cb.DaXoa,
                sbDi.TenSanBay, sbDen.TenSanBay,
                CASE WHEN EXISTS (SELECT 1 FROM VE v WHERE v.MaChuyenBay = cb.MaChuyenBay)
                       OR EXISTS (SELECT 1 FROM PHIEUDATCHO p WHERE p.MaChuyenBay = cb.MaChuyenBay AND p.TrangThai IN (@DangCho, @DaXuatVe))
                     THEN CAST(0 AS BIT)
                     ELSE CAST(1 AS BIT)
                END
            FROM CHUYENBAY cb
            INNER JOIN SANBAY sbDi ON sbDi.MaSanBay = cb.MaSanBayDi
            INNER JOIN SANBAY sbDen ON sbDen.MaSanBay = cb.MaSanBayDen
            WHERE cb.MaChuyenBay = @Ma AND cb.DaXoa = 0;

            SELECT MaChuyenBay, MaSanBay, ThuTuDung, ThoiGianDung, GhiChu
            FROM CT_SANBAYTRUNGGIAN
            WHERE MaChuyenBay = @Ma
            ORDER BY ThuTuDung ASC;

            SELECT MaChuyenBay, MaHangVe, SoGhe
            FROM CT_HANGVE_CHUYENBAY
            WHERE MaChuyenBay = @Ma
            ORDER BY MaHangVe ASC;
            """, ct);
        cmd.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = maChuyenBay;
        cmd.Parameters.Add("@DangCho", SqlDbType.TinyInt).Value = (byte)TrangThaiPhieuDat.DangCho;
        cmd.Parameters.Add("@DaXuatVe", SqlDbType.TinyInt).Value = (byte)TrangThaiPhieuDat.DaXuatVe;

        await using var doc = await cmd.ExecuteReaderAsync(ct);
        if (!await doc.ReadAsync(ct))
        {
            return null;
        }

        var chuyenBay = DocChuyenBay(doc);
        var tenDi = doc.GetString(7);
        var tenDen = doc.GetString(8);
        var coTheSuaXoa = doc.GetBoolean(9);

        var trungGian = new List<ChiTietSanBayTrungGianDto>();
        if (await doc.NextResultAsync(ct))
        {
            while (await doc.ReadAsync(ct))
            {
                trungGian.Add(new ChiTietSanBayTrungGianDto(
                    doc.GetString(0),
                    doc.GetString(1),
                    doc.GetByte(2),
                    doc.GetInt32(3),
                    doc.IsDBNull(4) ? null : doc.GetString(4)));
            }
        }

        var hangVe = new List<ChiTietHangVeChuyenBayDto>();
        if (await doc.NextResultAsync(ct))
        {
            while (await doc.ReadAsync(ct))
            {
                hangVe.Add(new ChiTietHangVeChuyenBayDto(
                    doc.GetString(0),
                    doc.GetString(1),
                    doc.GetInt32(2)));
            }
        }

        return new ChiTietChuyenBayDto(chuyenBay, tenDi, tenDen, trungGian, hangVe, coTheSuaXoa);
    }

    public async Task<IReadOnlyList<SanBayDto>> LaySanBayHoatDongAsync(bool khoaDoc = false, CancellationToken ct = default)
    {
        if (khoaDoc)
        {
            YeuCauGiaoDich();
        }

        var goiY = khoaDoc ? " WITH (HOLDLOCK)" : "";
        await using var cmd = await session.CreateCommandAsync(
            $"""
            SELECT MaSanBay, TenSanBay, ThanhPho, TrangThai
            FROM SANBAY{goiY}
            WHERE TrangThai = 1
            ORDER BY ThanhPho, TenSanBay;
            """, ct);
        await using var doc = await cmd.ExecuteReaderAsync(ct);
        var ketQua = new List<SanBayDto>();
        while (await doc.ReadAsync(ct))
        {
            ketQua.Add(new SanBayDto(doc.GetString(0), doc.GetString(1), doc.GetString(2), doc.GetBoolean(3)));
        }

        return ketQua;
    }

    public async Task<IReadOnlyList<HangVeDto>> LayHangVeHoatDongAsync(bool khoaDoc = false, CancellationToken ct = default)
    {
        if (khoaDoc)
        {
            YeuCauGiaoDich();
        }

        var goiY = khoaDoc ? " WITH (HOLDLOCK)" : "";
        await using var cmd = await session.CreateCommandAsync(
            $"""
            SELECT MaHangVe, TenHangVe, TiLeDonGia, TrangThai
            FROM HANGVE{goiY}
            WHERE TrangThai = 1
            ORDER BY MaHangVe;
            """, ct);
        await using var doc = await cmd.ExecuteReaderAsync(ct);
        var ketQua = new List<HangVeDto>();
        while (await doc.ReadAsync(ct))
        {
            ketQua.Add(new HangVeDto(doc.GetString(0), doc.GetString(1), doc.GetDecimal(2), doc.GetBoolean(3)));
        }

        return ketQua;
    }

    public async Task<bool> TonTaiMaAsync(string maChuyenBay, bool khoa = false, CancellationToken ct = default)
    {
        if (khoa)
        {
            YeuCauGiaoDich();
        }

        var goiY = khoa ? " WITH (UPDLOCK, HOLDLOCK)" : "";
        await using var cmd = await session.CreateCommandAsync(
            $"SELECT CASE WHEN EXISTS (SELECT 1 FROM CHUYENBAY{goiY} WHERE MaChuyenBay = @Ma) THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END;",
            ct);
        cmd.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = maChuyenBay;
        return (bool)(await cmd.ExecuteScalarAsync(ct))!;
    }

    public async Task<TrangThaiSuaXoaChuyenBay> KhoaVaKiemTraSuaXoaAsync(string maChuyenBay, CancellationToken ct = default)
    {
        YeuCauGiaoDich();
        await using var cmd = await session.CreateCommandAsync(
            """
            SELECT DaXoa
            FROM CHUYENBAY WITH (UPDLOCK, HOLDLOCK, INDEX(PK_CHUYENBAY))
            WHERE MaChuyenBay = @Ma;

            SELECT CASE WHEN EXISTS (SELECT 1 FROM VE WITH (HOLDLOCK) WHERE MaChuyenBay = @Ma)
                          OR EXISTS (SELECT 1 FROM PHIEUDATCHO WITH (HOLDLOCK) WHERE MaChuyenBay = @Ma AND TrangThai IN (@DangCho, @DaXuatVe))
                        THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END;
            """, ct);
        cmd.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = maChuyenBay;
        cmd.Parameters.Add("@DangCho", SqlDbType.TinyInt).Value = (byte)TrangThaiPhieuDat.DangCho;
        cmd.Parameters.Add("@DaXuatVe", SqlDbType.TinyInt).Value = (byte)TrangThaiPhieuDat.DaXuatVe;

        await using var doc = await cmd.ExecuteReaderAsync(ct);
        if (!await doc.ReadAsync(ct))
        {
            return TrangThaiSuaXoaChuyenBay.KhongTonTai;
        }

        if (doc.GetBoolean(0))
        {
            return TrangThaiSuaXoaChuyenBay.DaXoa;
        }

        await doc.NextResultAsync(ct);
        if (await doc.ReadAsync(ct) && doc.GetBoolean(0))
        {
            return TrangThaiSuaXoaChuyenBay.DaPhatSinhGiaoDich;
        }

        return TrangThaiSuaXoaChuyenBay.ChoPhep;
    }

    public async Task ThemAsync(
        ChuyenBayDto chuyenBay,
        IReadOnlyList<ChiTietHangVeChuyenBayDto> hangVe,
        IReadOnlyList<ChiTietSanBayTrungGianDto> trungGian,
        CancellationToken ct = default)
    {
        YeuCauGiaoDich();
        await using var cmd = await session.CreateCommandAsync(
            """
            INSERT INTO CHUYENBAY (MaChuyenBay, MaSanBayDi, MaSanBayDen, NgayGioKhoiHanh, ThoiGianBay, DonGia, DaXoa)
            VALUES (@Ma, @Di, @Den, @NgayGio, @ThoiGianBay, @DonGia, 0);
            """, ct);
        GanThamSoChuyenBay(cmd, chuyenBay);
        try
        {
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (SqlException e) when (e.Number is 2601 or 2627)
        {
            throw new XungDotException("Mã chuyến bay đã tồn tại.", "BR-1.1");
        }

        foreach (var hv in hangVe)
        {
            await ThemHangVeChuyenBayAsync(hv, ct);
        }

        foreach (var tg in trungGian)
        {
            await ThemTrungGianAsync(tg, ct);
        }
    }

    public async Task CapNhatAsync(
        ChuyenBayDto chuyenBay,
        IReadOnlyList<ChiTietHangVeChuyenBayDto> hangVe,
        IReadOnlyList<ChiTietSanBayTrungGianDto> trungGian,
        CancellationToken ct = default)
    {
        YeuCauGiaoDich();
        await using (var cmd = await session.CreateCommandAsync(
            """
            UPDATE CHUYENBAY
            SET MaSanBayDi = @Di,
                MaSanBayDen = @Den,
                NgayGioKhoiHanh = @NgayGio,
                ThoiGianBay = @ThoiGianBay,
                DonGia = @Gia
            WHERE MaChuyenBay = @Ma AND DaXoa = 0;
            """, ct))
        {
            cmd.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = chuyenBay.MaChuyenBay;
            cmd.Parameters.Add("@Di", SqlDbType.VarChar, 10).Value = chuyenBay.MaSanBayDi;
            cmd.Parameters.Add("@Den", SqlDbType.VarChar, 10).Value = chuyenBay.MaSanBayDen;
            cmd.Parameters.Add("@NgayGio", SqlDbType.DateTime2).Value = chuyenBay.NgayGioKhoiHanh;
            cmd.Parameters.Add("@ThoiGianBay", SqlDbType.Int).Value = chuyenBay.ThoiGianBay;
            cmd.Parameters.Add("@Gia", SqlDbType.Decimal).Value = chuyenBay.DonGia;
            await cmd.ExecuteNonQueryAsync(ct);
        }

        await using (var xoaTg = await session.CreateCommandAsync(
            "DELETE FROM CT_SANBAYTRUNGGIAN WHERE MaChuyenBay = @Ma;", ct))
        {
            xoaTg.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = chuyenBay.MaChuyenBay;
            await xoaTg.ExecuteNonQueryAsync(ct);
        }

        foreach (var tg in trungGian)
        {
            await ThemTrungGianAsync(tg, ct);
        }

        await DongBoHangVeChuyenBayAsync(chuyenBay.MaChuyenBay, hangVe, ct);
    }

    public async Task XoaMemAsync(string maChuyenBay, CancellationToken ct = default)
    {
        YeuCauGiaoDich();
        await using var cmd = await session.CreateCommandAsync(
            "UPDATE CHUYENBAY SET DaXoa = 1 WHERE MaChuyenBay = @Ma AND DaXoa = 0;", ct);
        cmd.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = maChuyenBay;
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private async Task DongBoHangVeChuyenBayAsync(
        string maChuyenBay,
        IReadOnlyList<ChiTietHangVeChuyenBayDto> hangVeMoi,
        CancellationToken ct)
    {
        var hienCo = new HashSet<string>(StringComparer.Ordinal);
        await using (var docCmd = await session.CreateCommandAsync(
            "SELECT MaHangVe FROM CT_HANGVE_CHUYENBAY WITH (UPDLOCK, HOLDLOCK) WHERE MaChuyenBay = @Ma;", ct))
        {
            docCmd.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = maChuyenBay;
            await using var doc = await docCmd.ExecuteReaderAsync(ct);
            while (await doc.ReadAsync(ct))
            {
                hienCo.Add(doc.GetString(0));
            }
        }

        var moiMap = hangVeMoi.ToDictionary(x => x.MaHangVe, x => x, StringComparer.Ordinal);
        foreach (var hv in hangVeMoi)
        {
            if (hienCo.Contains(hv.MaHangVe))
            {
                await using var capNhat = await session.CreateCommandAsync(
                    "UPDATE CT_HANGVE_CHUYENBAY SET SoGhe = @SoGhe WHERE MaChuyenBay = @Ma AND MaHangVe = @Hv;", ct);
                capNhat.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = hv.MaChuyenBay;
                capNhat.Parameters.Add("@Hv", SqlDbType.VarChar, 10).Value = hv.MaHangVe;
                capNhat.Parameters.Add("@SoGhe", SqlDbType.Int).Value = hv.SoGhe;
                await capNhat.ExecuteNonQueryAsync(ct);
            }
            else
            {
                await ThemHangVeChuyenBayAsync(hv, ct);
            }
        }

        foreach (var maCu in hienCo)
        {
            if (moiMap.ContainsKey(maCu))
            {
                continue;
            }

            // Nếu từng có phiếu đã hủy (TrangThai = 3) tham chiếu hạng cũ, giữ dòng với SoGhe = 0 để toàn vẹn FK.
            await using var kiemTraFk = await session.CreateCommandAsync(
                """
                IF EXISTS (SELECT 1 FROM PHIEUDATCHO WITH (HOLDLOCK) WHERE MaChuyenBay = @Ma AND MaHangVe = @Hv)
                    UPDATE CT_HANGVE_CHUYENBAY SET SoGhe = 0 WHERE MaChuyenBay = @Ma AND MaHangVe = @Hv;
                ELSE
                    DELETE FROM CT_HANGVE_CHUYENBAY WHERE MaChuyenBay = @Ma AND MaHangVe = @Hv;
                """, ct);
            kiemTraFk.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = maChuyenBay;
            kiemTraFk.Parameters.Add("@Hv", SqlDbType.VarChar, 10).Value = maCu;
            await kiemTraFk.ExecuteNonQueryAsync(ct);
        }
    }

    private async Task ThemHangVeChuyenBayAsync(ChiTietHangVeChuyenBayDto hv, CancellationToken ct)
    {
        await using var cmd = await session.CreateCommandAsync(
            """
            INSERT INTO CT_HANGVE_CHUYENBAY (MaChuyenBay, MaHangVe, SoGhe)
            VALUES (@Ma, @Hv, @SoGhe);
            """, ct);
        cmd.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = hv.MaChuyenBay;
        cmd.Parameters.Add("@Hv", SqlDbType.VarChar, 10).Value = hv.MaHangVe;
        cmd.Parameters.Add("@SoGhe", SqlDbType.Int).Value = hv.SoGhe;
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private async Task ThemTrungGianAsync(ChiTietSanBayTrungGianDto tg, CancellationToken ct)
    {
        await using var cmd = await session.CreateCommandAsync(
            """
            INSERT INTO CT_SANBAYTRUNGGIAN (MaChuyenBay, MaSanBay, ThuTuDung, ThoiGianDung, GhiChu)
            VALUES (@Ma, @Sb, @ThuTu, @ThoiGianDung, @GhiChu);
            """, ct);
        cmd.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = tg.MaChuyenBay;
        cmd.Parameters.Add("@Sb", SqlDbType.VarChar, 10).Value = tg.MaSanBay;
        cmd.Parameters.Add("@ThuTu", SqlDbType.TinyInt).Value = tg.ThuTuDung;
        cmd.Parameters.Add("@ThoiGianDung", SqlDbType.Int).Value = tg.ThoiGianDung;
        cmd.Parameters.Add("@GhiChu", SqlDbType.NVarChar, 255).Value = (object?)tg.GhiChu ?? DBNull.Value;
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static void GanThamSoChuyenBay(SqlCommand cmd, ChuyenBayDto cb)
    {
        cmd.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = cb.MaChuyenBay;
        cmd.Parameters.Add("@Di", SqlDbType.VarChar, 10).Value = cb.MaSanBayDi;
        cmd.Parameters.Add("@Den", SqlDbType.VarChar, 10).Value = cb.MaSanBayDen;
        cmd.Parameters.Add("@NgayGio", SqlDbType.DateTime2).Value = cb.NgayGioKhoiHanh;
        cmd.Parameters.Add("@ThoiGianBay", SqlDbType.Int).Value = cb.ThoiGianBay;
        cmd.Parameters.Add("@DonGia", SqlDbType.Decimal).Value = cb.DonGia;
    }

    private static ChuyenBayDto DocChuyenBay(SqlDataReader doc) => new(
        doc.GetString(0),
        doc.GetString(1),
        doc.GetString(2),
        doc.GetDateTime(3),
        doc.GetInt32(4),
        doc.GetDecimal(5),
        doc.GetBoolean(6));

    private void YeuCauGiaoDich()
    {
        if (!session.InTransaction)
        {
            throw new InvalidOperationException("Thao tác cần một giao dịch đang mở.");
        }
    }
}
