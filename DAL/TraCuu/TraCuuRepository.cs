using System.Data;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Enums;
using AirlineBooking.Common.HangSo;
using AirlineBooking.Common.HeThong;
using AirlineBooking.Common.Loi;
using AirlineBooking.DAL.Data;
using Microsoft.Data.SqlClient;

namespace AirlineBooking.DAL.TraCuu;

public sealed class TraCuuRepository(IDbSession session) : ITraCuuRepository
{
    public Task<int> LaySoNgayDatVeTruocAsync(CancellationToken ct = default) => XuLyTimeoutAsync(async () =>
    {
        await using var cmd = await session.CreateCommandAsync("SELECT GiaTri FROM THAMSO WHERE TenThamSo = @Ten;", ct);
        cmd.CommandTimeout = HangSoChung.TraCuu.ThoiGianChoTruyVanGiay;
        cmd.Parameters.Add("@Ten", SqlDbType.VarChar, 100).Value = TenThamSo.SoNgayDatVeTruocToiThieu;
        var giaTri = await cmd.ExecuteScalarAsync(ct);
        return giaTri is int soNgay && soNgay >= 0 ? soNgay
            : throw new InvalidOperationException("Thiếu hoặc sai quy định số ngày đặt vé trước tối thiểu.");
    });

    public Task<ChiTietTraCuuDto?> LayChiTietAsync(string maChuyenBay, CancellationToken ct = default) =>
        XuLyTimeoutAsync<ChiTietTraCuuDto?>(async () =>
    {
        var tim = await TraCuuChuyenBayAsync(new(MaChuyenBay: maChuyenBay, BaoGomDaKhoiHanh: true), ct);
        var chuyenBay = tim.DanhSach.SingleOrDefault();
        if (chuyenBay is null) return null;

        await using var cmd = await session.CreateCommandAsync("""
            SELECT ct.MaHangVe, h.TenHangVe, h.TrangThai, ct.SoGhe,
                   (SELECT COUNT(*) FROM VE v WHERE v.MaChuyenBay = ct.MaChuyenBay AND v.MaHangVe = ct.MaHangVe),
                   (SELECT COUNT(*) FROM PHIEUDATCHO p WHERE p.MaChuyenBay = ct.MaChuyenBay AND p.MaHangVe = ct.MaHangVe AND p.TrangThai = 1),
                   ROUND(@DonGia * h.TiLeDonGia / 100, 0)
            FROM CT_HANGVE_CHUYENBAY ct JOIN HANGVE h ON h.MaHangVe = ct.MaHangVe
            WHERE ct.MaChuyenBay = @Ma ORDER BY ct.MaHangVe;

            SELECT ct.MaSanBay, s.TenSanBay, ct.ThuTuDung, ct.ThoiGianDung, ct.GhiChu
            FROM CT_SANBAYTRUNGGIAN ct JOIN SANBAY s ON s.MaSanBay = ct.MaSanBay
            WHERE ct.MaChuyenBay = @Ma ORDER BY ct.ThuTuDung;
            """, ct);
        cmd.CommandTimeout = HangSoChung.TraCuu.ThoiGianChoTruyVanGiay;
        cmd.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = maChuyenBay;
        var gia = cmd.Parameters.Add("@DonGia", SqlDbType.Decimal);
        gia.Precision = 18;
        gia.Scale = 0;
        gia.Value = chuyenBay.DonGia;
        await using var doc = await cmd.ExecuteReaderAsync(ct);
        var hangVes = new List<HangVeTraCuuDto>();
        while (await doc.ReadAsync(ct))
            hangVes.Add(new(doc.GetString(0), doc.GetString(1), doc.GetBoolean(2), doc.GetInt32(3),
                doc.GetInt32(4), doc.GetInt32(5), doc.GetDecimal(6)));
        var trungGian = new List<SanBayTrungGianTraCuuDto>();
        if (await doc.NextResultAsync(ct))
            while (await doc.ReadAsync(ct))
                trungGian.Add(new(doc.GetString(0), doc.GetString(1), doc.GetByte(2), doc.GetInt32(3),
                    doc.IsDBNull(4) ? null : doc.GetString(4)));
        return new(chuyenBay, hangVes, trungGian);
    });

    public Task<IReadOnlyList<SanBayDto>> LayDanhSachSanBayHoatDongAsync(CancellationToken ct = default) =>
        XuLyTimeoutAsync<IReadOnlyList<SanBayDto>>(async () =>
    {
        await using var cmd = await session.CreateCommandAsync(
            """
            SELECT MaSanBay, TenSanBay, ThanhPho, TrangThai
            FROM SANBAY
            WHERE TrangThai = 1
            ORDER BY ThanhPho, TenSanBay;
            """, ct);
        cmd.CommandTimeout = HangSoChung.TraCuu.ThoiGianChoTruyVanGiay;

        await using var doc = await cmd.ExecuteReaderAsync(ct);
        var ketQua = new List<SanBayDto>();
        while (await doc.ReadAsync(ct))
        {
            ketQua.Add(new SanBayDto(
                doc.GetString(0),
                doc.GetString(1),
                doc.GetString(2),
                doc.GetBoolean(3)));
        }

        return ketQua;
    });

    public Task<IReadOnlyList<HangVeDto>> LayDanhSachHangVeHoatDongAsync(CancellationToken ct = default) =>
        XuLyTimeoutAsync<IReadOnlyList<HangVeDto>>(async () =>
    {
        await using var cmd = await session.CreateCommandAsync(
            """
            SELECT MaHangVe, TenHangVe, TiLeDonGia, TrangThai
            FROM HANGVE
            WHERE TrangThai = 1
            ORDER BY MaHangVe;
            """, ct);
        cmd.CommandTimeout = HangSoChung.TraCuu.ThoiGianChoTruyVanGiay;

        await using var doc = await cmd.ExecuteReaderAsync(ct);
        var ketQua = new List<HangVeDto>();
        while (await doc.ReadAsync(ct))
        {
            ketQua.Add(new HangVeDto(
                doc.GetString(0),
                doc.GetString(1),
                doc.GetDecimal(2),
                doc.GetBoolean(3)));
        }

        return ketQua;
    });

    public Task<KetQuaPhanTrang<KetQuaTraCuuChuyenBay>> TraCuuChuyenBayAsync(
        DieuKienTraCuuChuyenBay dieuKien,
        CancellationToken ct = default) => XuLyTimeoutAsync(async () =>
    {
        // Cùng một mệnh đề lọc cho COUNT và dữ liệu trang, kể cả cờ còn ghế.
        const string nguon =
            """
            FROM CHUYENBAY cb
            INNER JOIN SANBAY sbDi ON sbDi.MaSanBay = cb.MaSanBayDi
            INNER JOIN SANBAY sbDen ON sbDen.MaSanBay = cb.MaSanBayDen
            OUTER APPLY (
                SELECT SUM(ct.SoGhe) AS TongSoGhe
                FROM CT_HANGVE_CHUYENBAY ct
                WHERE ct.MaChuyenBay = cb.MaChuyenBay
                  AND (@MaHangVe IS NULL OR ct.MaHangVe = @MaHangVe)
            ) ghe
            OUTER APPLY (
                SELECT COUNT(*) AS SoVeDaBan
                FROM VE v
                WHERE v.MaChuyenBay = cb.MaChuyenBay
                  AND (@MaHangVe IS NULL OR v.MaHangVe = @MaHangVe)
            ) ve
            OUTER APPLY (
                SELECT COUNT(*) AS SoGheDangDat
                FROM PHIEUDATCHO p
                WHERE p.MaChuyenBay = cb.MaChuyenBay
                  AND p.TrangThai = @TrangThaiDangCho
                  AND (@MaHangVe IS NULL OR p.MaHangVe = @MaHangVe)
            ) pd
            WHERE cb.DaXoa = 0
              AND (@MaChuyenBay IS NULL OR cb.MaChuyenBay = @MaChuyenBay)
              AND (@KhoiHanhSau IS NULL OR cb.NgayGioKhoiHanh > @KhoiHanhSau)
              AND (@ChiConGhe = 0 OR ISNULL(ghe.TongSoGhe, 0) - ve.SoVeDaBan - pd.SoGheDangDat > 0)
              AND (@MaSanBayDi IS NULL OR cb.MaSanBayDi = @MaSanBayDi)
              AND (@MaSanBayDen IS NULL OR cb.MaSanBayDen = @MaSanBayDen)
              AND (@TuNgay IS NULL OR cb.NgayGioKhoiHanh >= @TuNgay)
              AND (@DenNgaySau IS NULL OR cb.NgayGioKhoiHanh < @DenNgaySau)
              AND (
                  @MaHangVe IS NULL
                  OR EXISTS (
                      SELECT 1
                      FROM CT_HANGVE_CHUYENBAY hv
                      WHERE hv.MaChuyenBay = cb.MaChuyenBay
                        AND hv.MaHangVe = @MaHangVe
                  )
              )
            """;
        var sql = $"""
            SELECT COUNT(*) {nguon} OPTION (RECOMPILE);
            SELECT cb.MaChuyenBay, cb.MaSanBayDi, sbDi.TenSanBay, cb.MaSanBayDen, sbDen.TenSanBay,
                cb.NgayGioKhoiHanh, cb.ThoiGianBay, cb.DonGia,
                ISNULL(ghe.TongSoGhe, 0), ve.SoVeDaBan, pd.SoGheDangDat,
                ISNULL(ghe.TongSoGhe, 0) - ve.SoVeDaBan - pd.SoGheDangDat
            {nguon}
            ORDER BY cb.NgayGioKhoiHanh ASC, cb.MaChuyenBay ASC
            OFFSET @BoQua ROWS FETCH NEXT @KichThuocTrang ROWS ONLY OPTION (RECOMPILE);
            """;

        await using var cmd = await session.CreateCommandAsync(sql, ct);
        cmd.CommandTimeout = HangSoChung.TraCuu.ThoiGianChoTruyVanGiay;

        var maSanBayDi = string.IsNullOrWhiteSpace(dieuKien.MaSanBayDi) ? null : dieuKien.MaSanBayDi.Trim().ToUpperInvariant();
        var maSanBayDen = string.IsNullOrWhiteSpace(dieuKien.MaSanBayDen) ? null : dieuKien.MaSanBayDen.Trim().ToUpperInvariant();
        var maHangVe = string.IsNullOrWhiteSpace(dieuKien.MaHangVe) ? null : dieuKien.MaHangVe.Trim().ToUpperInvariant();
        DateTime? tuNgay = dieuKien.TuNgay?.Date;
        DateTime? denNgaySau = dieuKien.DenNgay?.Date.AddDays(1);

        var trang = Math.Max(1, dieuKien.Trang);
        var kichThuoc = dieuKien.KichThuocTrang <= 0 ? HangSoChung.TraCuu.SoDongMoiTrang : dieuKien.KichThuocTrang;
        var boQua = ((long)trang - 1) * kichThuoc;

        cmd.Parameters.Add("@MaSanBayDi", SqlDbType.VarChar, 10).Value = (object?)maSanBayDi ?? DBNull.Value;
        cmd.Parameters.Add("@MaSanBayDen", SqlDbType.VarChar, 10).Value = (object?)maSanBayDen ?? DBNull.Value;
        cmd.Parameters.Add("@TuNgay", SqlDbType.DateTime2).Value = (object?)tuNgay ?? DBNull.Value;
        cmd.Parameters.Add("@DenNgaySau", SqlDbType.DateTime2).Value = (object?)denNgaySau ?? DBNull.Value;
        cmd.Parameters.Add("@MaHangVe", SqlDbType.VarChar, 10).Value = (object?)maHangVe ?? DBNull.Value;
        cmd.Parameters.Add("@TrangThaiDangCho", SqlDbType.TinyInt).Value = (byte)TrangThaiPhieuDat.DangCho;
        cmd.Parameters.Add("@MaChuyenBay", SqlDbType.VarChar, 10).Value = (object?)dieuKien.MaChuyenBay ?? DBNull.Value;
        cmd.Parameters.Add("@KhoiHanhSau", SqlDbType.DateTime2).Value = (object?)dieuKien.KhoiHanhSau ?? DBNull.Value;
        cmd.Parameters.Add("@ChiConGhe", SqlDbType.Bit).Value = dieuKien.ChiConGhe;
        cmd.Parameters.Add("@BoQua", SqlDbType.BigInt).Value = boQua;
        cmd.Parameters.Add("@KichThuocTrang", SqlDbType.Int).Value = kichThuoc;

        await using var doc = await cmd.ExecuteReaderAsync(ct);
        var tongSoDong = 0;
        if (await doc.ReadAsync(ct))
        {
            tongSoDong = doc.GetInt32(0);
        }

        var danhSach = new List<KetQuaTraCuuChuyenBay>();
        if (await doc.NextResultAsync(ct))
        {
            while (await doc.ReadAsync(ct))
            {
                danhSach.Add(new KetQuaTraCuuChuyenBay(
                    doc.GetString(0),
                    doc.GetString(1),
                    doc.GetString(2),
                    doc.GetString(3),
                    doc.GetString(4),
                    doc.GetDateTime(5),
                    doc.GetInt32(6),
                    doc.GetDecimal(7),
                    doc.GetInt32(8),
                    doc.GetInt32(9),
                    doc.GetInt32(10),
                    doc.GetInt32(11)));
            }
        }

        return new KetQuaPhanTrang<KetQuaTraCuuChuyenBay>(danhSach, tongSoDong, trang, kichThuoc);
    });

    private static async Task<T> XuLyTimeoutAsync<T>(Func<Task<T>> truyVan)
    {
        try
        {
            return await truyVan();
        }
        catch (SqlException loi) when (loi.Number == -2)
        {
            throw new DuLieuKhongHopLeException("Tra cứu quá 10 giây. Vui lòng thử lại sau hoặc thu hẹp điều kiện tìm kiếm.", "BR-4.5");
        }
    }
}
