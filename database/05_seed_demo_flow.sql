-- Chạy tùy chọn trên CSDL demo đã nạp 01–04. Chỉ thêm dữ liệu cho nhóm mã DMSE201–DMSE205.
SET ANSI_NULLS, ANSI_PADDING, ANSI_WARNINGS, ARITHABORT, CONCAT_NULL_YIELDS_NULL, QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET NOCOUNT, XACT_ABORT ON;

DECLARE @Lich TABLE (
    MaChuyenBay VARCHAR(10) PRIMARY KEY,
    SanBayDi VARCHAR(10) NOT NULL,
    SanBayDen VARCHAR(10) NOT NULL,
    NgayThem INT NOT NULL,
    PhutKhoiHanh INT NOT NULL,
    ThoiGianBay INT NOT NULL,
    DonGia DECIMAL(18,0) NOT NULL,
    GheH1 INT NOT NULL,
    GheH2 INT NOT NULL
);
INSERT INTO @Lich VALUES
    ('DMSE201', 'SGN', 'HAN', 0,  9 * 60,      125, 1600000, 8, 12),
    ('DMSE202', 'HAN', 'DAD', 1, 14 * 60 + 30,  80, 1300000, 6, 16),
    ('DMSE203', 'DAD', 'PQC', 2, 10 * 60 + 15, 100, 1150000, 5, 12),
    ('DMSE204', 'SGN', 'CXR', 3, 13 * 60 + 20,  60,  950000, 4,  9),
    ('DMSE205', 'HPH', 'SGN', 4, 18 * 60 + 10, 120, 1450000, 6, 10);

BEGIN TRANSACTION;

DECLARE @TrangThaiKhoa INT;
EXEC @TrangThaiKhoa = sys.sp_getapplock
    @Resource = N'AirlineBooking:SeedDemoFlow', @LockMode = 'Exclusive',
    @LockOwner = 'Transaction', @LockTimeout = 10000;
IF @TrangThaiKhoa < 0
    THROW 50130, N'Không lấy được khóa để nạp dữ liệu demo.', 1;

DECLARE @SoChuyenDaCo INT = (
    SELECT COUNT(*) FROM dbo.CHUYENBAY AS cb JOIN @Lich AS l ON l.MaChuyenBay = cb.MaChuyenBay
);
IF @SoChuyenDaCo = (SELECT COUNT(*) FROM @Lich)
BEGIN
    COMMIT TRANSACTION;
    PRINT N'Bộ mã chuyến demo đã tồn tại. Không ghi thêm dữ liệu.';
    RETURN;
END;
IF @SoChuyenDaCo > 0
    THROW 50131, N'Một phần mã chuyến demo đã tồn tại. Dừng để giữ nguyên dữ liệu cũ.', 1;

DECLARE @MaNguoiDung INT = (
    SELECT MaNguoiDung FROM dbo.NGUOIDUNG WHERE TenDangNhap = 'tv4.demo.banve' AND TrangThai = 1
);
IF @MaNguoiDung IS NULL
    THROW 50132, N'Cần tài khoản bán vé mẫu hoạt động từ 03_seed_system.sql.', 1;

IF EXISTS (
    SELECT 1 FROM @Lich AS l
    LEFT JOIN dbo.SANBAY AS di ON di.MaSanBay = l.SanBayDi AND di.TrangThai = 1
    LEFT JOIN dbo.SANBAY AS den ON den.MaSanBay = l.SanBayDen AND den.TrangThai = 1
    WHERE di.MaSanBay IS NULL OR den.MaSanBay IS NULL
) OR (SELECT COUNT(*) FROM dbo.HANGVE WHERE MaHangVe IN ('HV1', 'HV2') AND TrangThai = 1) <> 2
    THROW 50133, N'Cần các sân bay và hạng vé mẫu đang hoạt động.', 1;

DECLARE @ThoiGianBayToiThieu INT = (
    SELECT GiaTri FROM dbo.THAMSO WHERE TenThamSo = 'ThoiGianBayToiThieu'
);
IF @ThoiGianBayToiThieu IS NULL OR EXISTS (SELECT 1 FROM @Lich WHERE ThoiGianBay < @ThoiGianBayToiThieu)
    THROW 50134, N'Lịch mẫu không đáp ứng thời gian bay tối thiểu đang cấu hình.', 1;

DECLARE @SoNgayDat INT = (SELECT GiaTri FROM dbo.THAMSO WHERE TenThamSo = 'SoNgayDatVeTruocToiThieu');
DECLARE @SoNgayHuy INT = (SELECT GiaTri FROM dbo.THAMSO WHERE TenThamSo = 'SoNgayHuyPhieuTruocKhoiHanh');
IF @SoNgayDat IS NULL OR @SoNgayHuy IS NULL OR @SoNgayDat <= @SoNgayHuy
    THROW 50135, N'Kiểm tra lại quy định hạn đặt và hạn hủy trước khi nạp mẫu.', 1;

DECLARE @HomNay DATETIME2(0) = CONVERT(date, DATEADD(hour, 7, SYSUTCDATETIME()));
DECLARE @NgayDau INT = CASE WHEN @SoNgayDat > 2 THEN @SoNgayDat ELSE 2 END;
DECLARE @NgayChungTu DATETIME2(0) = DATEADD(hour, -14, @HomNay); -- 10:00 ngày hôm trước, giờ Việt Nam.
DECLARE @MaNgay CHAR(8) = CONVERT(CHAR(8), @NgayChungTu, 112);

INSERT INTO dbo.CHUYENBAY (MaChuyenBay, MaSanBayDi, MaSanBayDen, NgayGioKhoiHanh, ThoiGianBay, DonGia)
SELECT MaChuyenBay, SanBayDi, SanBayDen,
       DATEADD(minute, PhutKhoiHanh, DATEADD(day, @NgayDau + NgayThem, @HomNay)), ThoiGianBay, DonGia
FROM @Lich;

INSERT INTO dbo.CT_HANGVE_CHUYENBAY (MaChuyenBay, MaHangVe, SoGhe)
SELECT l.MaChuyenBay, h.MaHangVe, h.SoGhe
FROM @Lich AS l CROSS APPLY (VALUES ('HV1', l.GheH1), ('HV2', l.GheH2)) AS h(MaHangVe, SoGhe);

-- Trạng thái phiếu 1 = đang giữ, 2 = đã xuất, 3 = đã hủy. NULL là vé bán thẳng.
DECLARE @ChungTu TABLE (
    SoMau CHAR(5) PRIMARY KEY,
    MaChuyenBay VARCHAR(10) NOT NULL,
    MaHangVe VARCHAR(10) NOT NULL,
    TrangThaiPhieu TINYINT NULL
);
INSERT INTO @ChungTu VALUES
    ('98201', 'DMSE201', 'HV2', NULL), ('98202', 'DMSE201', 'HV2', 1),
    ('98203', 'DMSE202', 'HV1', NULL), ('98204', 'DMSE202', 'HV2', 2),
    ('98205', 'DMSE203', 'HV2', NULL), ('98206', 'DMSE203', 'HV2', 1),
    ('98207', 'DMSE204', 'HV1', NULL), ('98208', 'DMSE204', 'HV1', 1),
    ('98209', 'DMSE205', 'HV2', 3);

DECLARE @ChungTuCoGia TABLE (
    SoMau CHAR(5) PRIMARY KEY,
    MaChuyenBay VARCHAR(10) NOT NULL,
    MaHangVe VARCHAR(10) NOT NULL,
    TrangThaiPhieu TINYINT NULL,
    HoTen NVARCHAR(100) NOT NULL,
    CMND VARCHAR(12) NOT NULL,
    DienThoai VARCHAR(10) NOT NULL,
    GiaTien DECIMAL(18,0) NOT NULL
);
INSERT INTO @ChungTuCoGia
SELECT ct.SoMau, ct.MaChuyenBay, ct.MaHangVe, ct.TrangThaiPhieu,
       N'Khách demo SE104 ' + RIGHT(ct.SoMau, 2), '0000000' + ct.SoMau, '09000' + ct.SoMau,
       ROUND(l.DonGia * h.TiLeDonGia / 100, 0)
FROM @ChungTu AS ct
JOIN @Lich AS l ON l.MaChuyenBay = ct.MaChuyenBay
JOIN dbo.HANGVE AS h ON h.MaHangVe = ct.MaHangVe;

INSERT INTO dbo.PHIEUDATCHO (MaPhieuDat, MaChuyenBay, MaHangVe, HoTenHanhKhach, CMND, DienThoai,
                            GiaTien, NgayDat, TrangThai, MaNguoiDung)
SELECT 'PD' + @MaNgay + SoMau, MaChuyenBay, MaHangVe, HoTen, CMND, DienThoai,
       GiaTien, @NgayChungTu, TrangThaiPhieu, @MaNguoiDung
FROM @ChungTuCoGia WHERE TrangThaiPhieu IS NOT NULL;

INSERT INTO dbo.VE (MaVe, MaChuyenBay, MaHangVe, MaPhieuDat, HoTenHanhKhach, CMND, DienThoai,
                   GiaTien, NgayBan, MaNguoiDung)
SELECT 'VE' + @MaNgay + SoMau, MaChuyenBay, MaHangVe,
       CASE WHEN TrangThaiPhieu = 2 THEN 'PD' + @MaNgay + SoMau END,
       HoTen, CMND, DienThoai, GiaTien, @NgayChungTu, @MaNguoiDung
FROM @ChungTuCoGia WHERE TrangThaiPhieu IS NULL OR TrangThaiPhieu = 2;

COMMIT TRANSACTION;

SELECT cb.MaChuyenBay, cb.NgayGioKhoiHanh FROM dbo.CHUYENBAY AS cb
JOIN @Lich AS l ON l.MaChuyenBay = cb.MaChuyenBay ORDER BY cb.NgayGioKhoiHanh;
