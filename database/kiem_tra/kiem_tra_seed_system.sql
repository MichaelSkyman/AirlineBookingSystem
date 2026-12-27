-- TV4: chỉ đọc trên DB demo mới sau 00–04, trước giao dịch đầu tiên.
-- Chạy lại sau khi chạy lặp 02 và 03. Không dùng làm kiểm tra dữ liệu vận hành.
SET NOCOUNT ON;
DECLARE @luc DATETIME2(7) = DATEADD(HOUR, 7, SYSUTCDATETIME()),
        @bay DATETIME2(0), @ghe INT, @ve INT, @cho INT, @dat INT, @huy INT;

SELECT @bay = c.NgayGioKhoiHanh, @ghe = ct.SoGhe
FROM dbo.CHUYENBAY c
JOIN dbo.CT_HANGVE_CHUYENBAY ct ON c.MaChuyenBay = ct.MaChuyenBay
JOIN dbo.HANGVE h ON h.MaHangVe = ct.MaHangVe
WHERE c.MaChuyenBay = 'VN101' AND h.MaHangVe = 'HV1' AND c.DaXoa = 0 AND h.TrangThai = 1;
SELECT @dat = GiaTri FROM dbo.THAMSO WHERE TenThamSo = 'SoNgayDatVeTruocToiThieu';
SELECT @huy = GiaTri FROM dbo.THAMSO WHERE TenThamSo = 'SoNgayHuyPhieuTruocKhoiHanh';
IF @bay IS NULL OR @bay <= @luc OR @dat IS NULL OR @huy IS NULL OR @dat <= @huy
   OR DATEDIFF(DAY, @luc, @bay) < @dat
    THROW 50201, N'VN101/HV1 không còn phù hợp để demo bán và đặt. Kiểm tra QĐ3 và tạo DB mới.', 1;

SELECT @ve = COUNT(*) FROM dbo.VE WHERE MaChuyenBay = 'VN101' AND MaHangVe = 'HV1';
SELECT @cho = COUNT(*) FROM dbo.PHIEUDATCHO WHERE MaChuyenBay = 'VN101' AND MaHangVe = 'HV1' AND TrangThai = 1;
IF @ghe <> 10 OR @ve <> 4 OR @cho <> 2 OR (SELECT COUNT(*) FROM dbo.VE) <> 4
   OR (SELECT COUNT(*) FROM dbo.PHIEUDATCHO) <> 4
   OR (SELECT COUNT(*) FROM dbo.PHIEUDATCHO WHERE TrangThai = 3) <> 1
   OR (SELECT COUNT(*) FROM dbo.PHIEUDATCHO WHERE TrangThai = 2) <> 1
    THROW 50202, N'Sai bộ dữ liệu VN101/HV1 hoặc trạng thái phiếu.', 1;

IF EXISTS (SELECT 1 FROM dbo.VE WHERE SUBSTRING(MaVe, 3, 8) <> CONVERT(CHAR(8), NgayBan, 112) OR NgayBan > @luc)
   OR EXISTS (SELECT 1 FROM dbo.PHIEUDATCHO WHERE SUBSTRING(MaPhieuDat, 3, 8) <> CONVERT(CHAR(8), NgayDat, 112)
              OR NgayDat > @luc OR MaChuyenBay <> 'VN101' OR MaHangVe <> 'HV1')
    THROW 50203, N'Ngày mã chứng từ hoặc cặp chuyến–hạng không khớp.', 1;

IF EXISTS (
    SELECT 1 FROM dbo.PHIEUDATCHO p LEFT JOIN dbo.VE v ON v.MaPhieuDat = p.MaPhieuDat
    WHERE (p.TrangThai = 2 AND v.MaVe IS NULL) OR (p.TrangThai <> 2 AND v.MaVe IS NOT NULL)
       OR p.GiaTien <> v.GiaTien OR p.NgayDat > v.NgayBan
)
    THROW 50204, N'Sai liên kết, giá hoặc thời điểm xuất vé.', 1;

-- Kiểm tra đúng mã và trạng thái TV5 sử dụng, kể cả khi tổng số dòng vẫn đúng.
IF EXISTS (
    SELECT MaPhieuDat, TrangThai FROM dbo.PHIEUDATCHO
    EXCEPT
    SELECT * FROM (VALUES ('PD2026120599104', 2), ('PD2026120599105', 1),
                          ('PD2026120599106', 1), ('PD2026120599107', 3)) AS Mau(Ma, TrangThai)
) OR EXISTS (
    SELECT MaVe, MaPhieuDat FROM dbo.VE
    EXCEPT
    SELECT * FROM (VALUES ('VE2026120599101', NULL), ('VE2026120599102', NULL),
                          ('VE2026120599103', NULL), ('VE2026120599104', 'PD2026120599104')) AS Mau(Ma, Phieu)
)
    THROW 50205, N'Sai mã hoặc trạng thái chứng từ mẫu TV4/TV5.', 1;

SELECT @luc AS GioVietNam, @bay AS KhoiHanh, @ghe AS SoGhe, @ve AS SoVe, @cho AS SoPhieuCho,
       @ghe - @ve - @cho AS SoGheTrong;
