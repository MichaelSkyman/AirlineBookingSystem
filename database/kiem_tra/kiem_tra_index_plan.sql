-- Kiểm tra estimated Execution Plan các truy vấn đại diện 4.4/4.5 (TV2 Phase 3).
-- Không ép INDEX/FORCESEEK: SQL Server có thể chọn Scan trên dữ liệu nhỏ hoặc lọc rộng.
-- Test TraCuuHieuNangSqlTests chạy script này trên DB riêng với 10.000 chuyến.
-- Chạy: sqlcmd -I -b -f 65001 -d AirlineBooking -i kiem_tra/kiem_tra_index_plan.sql
SET NOCOUNT ON;
GO
SET SHOWPLAN_TEXT ON;
GO

-- 1. Tra cứu có sân bay đi + đến + khoảng ngày (kỳ vọng dùng IX_CHUYENBAY_TraCuu, IX_VE_ChuyenBay_HangVe, IX_PHIEUDATCHO_ChuyenBay_HangVe_TrangThai)
DECLARE @MaSanBayDi VARCHAR(10) = 'SGN',
        @MaSanBayDen VARCHAR(10) = 'HAN',
        @TuNgay DATETIME2(0) = '2026-12-01',
        @DenNgaySau DATETIME2(0) = '2027-01-01',
        @MaHangVe VARCHAR(10) = 'HV1',
        @TrangThaiDangCho TINYINT = 1;

SELECT
    cb.MaChuyenBay,
    ISNULL(ghe.TongSoGhe, 0) - ISNULL(ve.SoVeDaBan, 0) - ISNULL(pd.SoGheDangDat, 0) AS SoGheTrong
FROM CHUYENBAY cb
OUTER APPLY (
    SELECT SUM(ct.SoGhe) AS TongSoGhe
    FROM CT_HANGVE_CHUYENBAY ct
    WHERE ct.MaChuyenBay = cb.MaChuyenBay AND ct.MaHangVe = @MaHangVe
) ghe
OUTER APPLY (
    SELECT COUNT(*) AS SoVeDaBan
    FROM VE v
    WHERE v.MaChuyenBay = cb.MaChuyenBay AND v.MaHangVe = @MaHangVe
) ve
OUTER APPLY (
    SELECT COUNT(*) AS SoGheDangDat
    FROM PHIEUDATCHO p
    WHERE p.MaChuyenBay = cb.MaChuyenBay AND p.TrangThai = @TrangThaiDangCho AND p.MaHangVe = @MaHangVe
) pd
WHERE cb.DaXoa = 0
  AND cb.MaSanBayDi = @MaSanBayDi
  AND cb.MaSanBayDen = @MaSanBayDen
  AND cb.NgayGioKhoiHanh >= @TuNgay
  AND cb.NgayGioKhoiHanh < @DenNgaySau
ORDER BY cb.NgayGioKhoiHanh ASC, cb.MaChuyenBay ASC
OPTION (RECOMPILE);
GO

-- 2. Báo cáo tháng (kỳ vọng dùng IX_CHUYENBAY_KhoiHanh + IX_VE_ChuyenBay_HangVe)
DECLARE @DauThang DATETIME2(0) = '2026-12-01',
        @DauThangSau DATETIME2(0) = '2027-01-01';

SELECT
    cb.MaChuyenBay,
    COUNT(v.MaVe) AS SoVe,
    ISNULL(SUM(v.GiaTien), 0) AS DoanhThu
FROM CHUYENBAY cb
LEFT JOIN VE v ON v.MaChuyenBay = cb.MaChuyenBay
WHERE cb.DaXoa = 0
  AND cb.NgayGioKhoiHanh >= @DauThang
  AND cb.NgayGioKhoiHanh < @DauThangSau
GROUP BY cb.MaChuyenBay, cb.NgayGioKhoiHanh
ORDER BY cb.NgayGioKhoiHanh ASC, cb.MaChuyenBay ASC
OPTION (RECOMPILE);
GO

SET SHOWPLAN_TEXT OFF;
GO
