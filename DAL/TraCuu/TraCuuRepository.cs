using System.Data;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Enums;
using AirlineBooking.Common.HangSo;
using AirlineBooking.DAL.Data;

namespace AirlineBooking.DAL.TraCuu;

public sealed class TraCuuRepository(IDbSession session) : ITraCuuRepository
{
    public async Task<IReadOnlyList<SanBayDto>> LayDanhSachSanBayHoatDongAsync(CancellationToken ct = default)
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
    }

    public async Task<IReadOnlyList<HangVeDto>> LayDanhSachHangVeHoatDongAsync(CancellationToken ct = default)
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
    }

    public async Task<KetQuaPhanTrang<KetQuaTraCuuChuyenBay>> TraCuuChuyenBayAsync(
        DieuKienTraCuuChuyenBay dieuKien,
        CancellationToken ct = default)
    {
        const string sql =
            """
            SELECT COUNT(*)
            FROM CHUYENBAY cb
            WHERE cb.DaXoa = 0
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
              );

            SELECT
                cb.MaChuyenBay,
                cb.MaSanBayDi,
                sbDi.TenSanBay AS TenSanBayDi,
                cb.MaSanBayDen,
                sbDen.TenSanBay AS TenSanBayDen,
                cb.NgayGioKhoiHanh,
                cb.ThoiGianBay,
                cb.DonGia,
                ISNULL(ghe.TongSoGhe, 0) AS TongSoGhe,
                ISNULL(ve.SoVeDaBan, 0) AS SoGheDaBan,
                ISNULL(pd.SoGheDangDat, 0) AS SoGheDangDat,
                ISNULL(ghe.TongSoGhe, 0) - ISNULL(ve.SoVeDaBan, 0) - ISNULL(pd.SoGheDangDat, 0) AS SoGheTrong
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
            ORDER BY cb.NgayGioKhoiHanh ASC, cb.MaChuyenBay ASC
            OFFSET @BoQua ROWS FETCH NEXT @KichThuocTrang ROWS ONLY;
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
        var boQua = (trang - 1) * kichThuoc;

        cmd.Parameters.Add("@MaSanBayDi", SqlDbType.VarChar, 10).Value = (object?)maSanBayDi ?? DBNull.Value;
        cmd.Parameters.Add("@MaSanBayDen", SqlDbType.VarChar, 10).Value = (object?)maSanBayDen ?? DBNull.Value;
        cmd.Parameters.Add("@TuNgay", SqlDbType.DateTime2).Value = (object?)tuNgay ?? DBNull.Value;
        cmd.Parameters.Add("@DenNgaySau", SqlDbType.DateTime2).Value = (object?)denNgaySau ?? DBNull.Value;
        cmd.Parameters.Add("@MaHangVe", SqlDbType.VarChar, 10).Value = (object?)maHangVe ?? DBNull.Value;
        cmd.Parameters.Add("@TrangThaiDangCho", SqlDbType.TinyInt).Value = (byte)TrangThaiPhieuDat.DangCho;
        cmd.Parameters.Add("@BoQua", SqlDbType.Int).Value = boQua;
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
    }
}
