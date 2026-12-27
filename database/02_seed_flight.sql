-- TV3 Phase 1. Chạy sau 01_schema.sql và trước 03_seed_system.sql trên database phát triển.
-- Từ thư mục database, dùng SQL Server Express cục bộ:
-- sqlcmd -S "lpc:.\SQLEXPRESS" -E -C -I -b -f 65001 -d AirlineBooking -i 02_seed_flight.sql
-- Seed 10 sân bay, đảm bảo 2 hạng vé mặc định (HV1, HV2) và 13 chuyến bay mẫu
-- (gồm cặp VN101/HV1 có 10 ghế trống để 03_seed_system.sql ghép bộ số 10 ghế - 4 vé - 2 phiếu).

IF @@TRANCOUNT <> 0
BEGIN
    RAISERROR(N'Seed TV3 phải chạy trong phiên không có transaction đang mở.', 16, 1);
    RETURN;
END;

SET ANSI_NULLS, ANSI_PADDING, ANSI_WARNINGS, ARITHABORT, CONCAT_NULL_YIELDS_NULL, QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET IMPLICIT_TRANSACTIONS OFF;
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @SanBayMau TABLE (
    MaSanBay VARCHAR(10) COLLATE DATABASE_DEFAULT PRIMARY KEY,
    TenSanBay NVARCHAR(100) COLLATE DATABASE_DEFAULT NOT NULL,
    ThanhPho NVARCHAR(100) COLLATE DATABASE_DEFAULT NOT NULL,
    TrangThai BIT NOT NULL
);

INSERT INTO @SanBayMau (MaSanBay, TenSanBay, ThanhPho, TrangThai) VALUES
    ('SGN', N'Sân bay Tân Sơn Nhất', N'TP. Hồ Chí Minh', 1),
    ('HAN', N'Sân bay Nội Bài',      N'Hà Nội',          1),
    ('DAD', N'Sân bay Đà Nẵng',      N'Đà Nẵng',         1),
    ('CXR', N'Sân bay Cam Ranh',     N'Khánh Hòa',       1),
    ('PQC', N'Sân bay Phú Quốc',     N'Kiên Giang',      1),
    ('HPH', N'Sân bay Cát Bi',       N'Hải Phòng',       1),
    ('VII', N'Sân bay Vinh',         N'Nghệ An',         1),
    ('HUI', N'Sân bay Phú Bài',      N'Huế',             1),
    ('VCA', N'Sân bay Cần Thơ',      N'Cần Thơ',         1),
    ('DLI', N'Sân bay Liên Khương',  N'Lâm Đồng',        1);

DECLARE @HangVeMau TABLE (
    MaHangVe VARCHAR(10) COLLATE DATABASE_DEFAULT PRIMARY KEY,
    TenHangVe NVARCHAR(50) COLLATE DATABASE_DEFAULT NOT NULL,
    TiLeDonGia DECIMAL(5,2) NOT NULL,
    TrangThai BIT NOT NULL
);

INSERT INTO @HangVeMau (MaHangVe, TenHangVe, TiLeDonGia, TrangThai) VALUES
    ('HV1', N'Thương gia', 105.00, 1),
    ('HV2', N'Phổ thông', 100.00, 1);

DECLARE @HomNayDt DATETIME2(0) = CAST(CAST(SYSDATETIME() AS DATE) AS DATETIME2(0));

DECLARE @ChuyenBayMau TABLE (
    MaChuyenBay VARCHAR(10) COLLATE DATABASE_DEFAULT PRIMARY KEY,
    MaSanBayDi VARCHAR(10) COLLATE DATABASE_DEFAULT NOT NULL,
    MaSanBayDen VARCHAR(10) COLLATE DATABASE_DEFAULT NOT NULL,
    NgayGioKhoiHanh DATETIME2(0) NOT NULL,
    ThoiGianBay INT NOT NULL,
    DonGia DECIMAL(18,0) NOT NULL,
    DaXoa BIT NOT NULL
);

INSERT INTO @ChuyenBayMau (MaChuyenBay, MaSanBayDi, MaSanBayDen, NgayGioKhoiHanh, ThoiGianBay, DonGia, DaXoa) VALUES
    -- Chuyến chuẩn để 03_seed_system.sql chọn cặp (VN101, HV1) có 10 ghế trống -> 4 vé + 2 phiếu chờ
    ('VN101', 'SGN', 'HAN', DATEADD(MINUTE,  8 * 60 + 0,  DATEADD(DAY,   3, @HomNayDt)), 125, 1500000, 0),
    -- Chuyến có 1 sân bay trung gian
    ('VN102', 'SGN', 'HAN', DATEADD(MINUTE, 13 * 60 + 30, DATEADD(DAY,   5, @HomNayDt)), 165, 1400000, 0),
    -- Chuyến có 2 sân bay trung gian (tối đa theo QĐ1)
    ('VN103', 'HAN', 'PQC', DATEADD(MINUTE,  9 * 60 + 15, DATEADD(DAY,   7, @HomNayDt)), 210, 2200000, 0),
    -- Các chuyến trong 30 ngày mặc định của BM4
    ('VN104', 'DAD', 'SGN', DATEADD(MINUTE, 15 * 60 + 45, DATEADD(DAY,   2, @HomNayDt)),  85, 1100000, 0),
    ('VN105', 'SGN', 'CXR', DATEADD(MINUTE, 10 * 60 + 20, DATEADD(DAY,   4, @HomNayDt)),  65,  900000, 0),
    ('VN106', 'HAN', 'DAD', DATEADD(MINUTE, 18 * 60 + 0,  DATEADD(DAY,  10, @HomNayDt)),  80, 1000000, 0),
    ('VN107', 'VCA', 'HAN', DATEADD(MINUTE,  7 * 60 + 0,  DATEADD(DAY,  14, @HomNayDt)), 145, 1700000, 0),
    -- Biên QĐ3: còn đúng 1 ngày trước ngày khởi hành (đặt giữ chỗ được)
    ('VN108', 'SGN', 'DLI', DATEADD(MINUTE, 19 * 60 + 30, DATEADD(DAY,   1, @HomNayDt)),  50,  800000, 0),
    -- Trong ngày hôm nay: chỉ bán vé trực tiếp trước giờ bay, không cho đặt giữ chỗ (QĐ3)
    ('VN109', 'HPH', 'SGN', DATEADD(MINUTE, 23 * 60 + 55, @HomNayDt),                    120, 1450000, 0),
    -- Ngoài khoảng 30 ngày mặc định của BM4
    ('VN110', 'HAN', 'CXR', DATEADD(MINUTE, 11 * 60 + 0,  DATEADD(DAY,  35, @HomNayDt)), 115, 1600000, 0),
    -- Đã khởi hành (0 vé): test chặn bán/đặt vé quá khứ và LEFT JOIN ở báo cáo BM5.1 / BM5.2
    ('VN111', 'SGN', 'HUI', DATEADD(MINUTE,  9 * 60 + 0,  DATEADD(DAY,  -1, @HomNayDt)),  85, 1300000, 0),
    ('VN112', 'DAD', 'VII', DATEADD(MINUTE, 14 * 60 + 0,  DATEADD(DAY, -35, @HomNayDt)),  75, 1100000, 0),
    -- Ít ghế (HV1 = 2, HV2 = 4): test hết chỗ và tranh chấp ghế cuối
    ('VN113', 'SGN', 'VCA', DATEADD(MINUTE, 16 * 60 + 0,  DATEADD(DAY,   6, @HomNayDt)),  45,  700000, 0);

DECLARE @TrungGianMau TABLE (
    MaChuyenBay VARCHAR(10) COLLATE DATABASE_DEFAULT NOT NULL,
    MaSanBay VARCHAR(10) COLLATE DATABASE_DEFAULT NOT NULL,
    ThuTuDung TINYINT NOT NULL,
    ThoiGianDung INT NOT NULL,
    GhiChu NVARCHAR(255) COLLATE DATABASE_DEFAULT NULL,
    PRIMARY KEY (MaChuyenBay, MaSanBay)
);

INSERT INTO @TrungGianMau (MaChuyenBay, MaSanBay, ThuTuDung, ThoiGianDung, GhiChu) VALUES
    ('VN102', 'DAD', 1, 15, N'Dừng đón khách miền Trung'),
    ('VN103', 'DAD', 1, 15, N'Chặng dừng thứ nhất'),
    ('VN103', 'SGN', 2, 20, N'Chặng dừng thứ hai'),
    ('VN107', 'DAD', 1, 15, N'Tiếp nhiên liệu tại Đà Nẵng');

DECLARE @HangVeChuyenBayMau TABLE (
    MaChuyenBay VARCHAR(10) COLLATE DATABASE_DEFAULT NOT NULL,
    MaHangVe VARCHAR(10) COLLATE DATABASE_DEFAULT NOT NULL,
    SoGhe INT NOT NULL,
    PRIMARY KEY (MaChuyenBay, MaHangVe)
);

INSERT INTO @HangVeChuyenBayMau (MaChuyenBay, MaHangVe, SoGhe) VALUES
    ('VN101', 'HV1', 10), ('VN101', 'HV2', 30),
    ('VN102', 'HV1', 12), ('VN102', 'HV2', 40),
    ('VN103', 'HV1', 16), ('VN103', 'HV2', 48),
    ('VN104', 'HV1',  8), ('VN104', 'HV2', 24),
    ('VN105', 'HV1', 10), ('VN105', 'HV2', 25),
    ('VN106', 'HV1', 12), ('VN106', 'HV2', 36),
    ('VN107', 'HV1',  8), ('VN107', 'HV2', 30),
    ('VN108', 'HV1',  6), ('VN108', 'HV2', 18),
    ('VN109', 'HV1',  6), ('VN109', 'HV2', 20),
    ('VN110', 'HV1', 10), ('VN110', 'HV2', 30),
    ('VN111', 'HV1', 10), ('VN111', 'HV2', 30),
    ('VN112', 'HV1',  8), ('VN112', 'HV2', 20),
    ('VN113', 'HV1',  2), ('VN113', 'HV2',  4);

DECLARE @ChuyenBayMoi TABLE (
    MaChuyenBay VARCHAR(10) COLLATE DATABASE_DEFAULT PRIMARY KEY
);

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @KetQuaKhoa INT;
    EXEC @KetQuaKhoa = sys.sp_getapplock
        @Resource = N'AirlineBooking.database.02_seed_flight',
        @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
    IF @KetQuaKhoa < 0
        THROW 50029, N'Không thể lấy khóa chạy seed TV3. Hãy chạy lại sau khi phiên seed khác kết thúc.', 1;

    DECLARE @ThamSoThieu VARCHAR(50);
    SELECT TOP (1) @ThamSoThieu = YeuCau.TenThamSo
    FROM (VALUES
        ('SoSanBayToiDa'),
        ('ThoiGianBayToiThieu'),
        ('SoSanBayTrungGianToiDa'),
        ('ThoiGianDungToiThieu'),
        ('ThoiGianDungToiDa')
    ) AS YeuCau(TenThamSo)
    WHERE NOT EXISTS (
        SELECT 1
        FROM dbo.THAMSO AS ThamSo WITH (HOLDLOCK)
        WHERE ThamSo.TenThamSo = YeuCau.TenThamSo
    )
    ORDER BY YeuCau.TenThamSo;

    IF @ThamSoThieu IS NOT NULL
    BEGIN
        DECLARE @LoiThamSo NVARCHAR(2048) = CONCAT(N'Thiếu khóa THAMSO QĐ1 bắt buộc: ', @ThamSoThieu);
        THROW 50021, @LoiThamSo, 1;
    END;

    DECLARE @SanBayXungDot VARCHAR(10);
    SELECT TOP (1) @SanBayXungDot = Mau.MaSanBay
    FROM @SanBayMau AS Mau
    INNER JOIN dbo.SANBAY AS Sb WITH (UPDLOCK, HOLDLOCK)
        ON Sb.TenSanBay = Mau.TenSanBay
    WHERE Sb.MaSanBay <> Mau.MaSanBay
    ORDER BY Mau.MaSanBay;

    IF @SanBayXungDot IS NOT NULL
    BEGIN
        DECLARE @LoiSanBay NVARCHAR(2048) = CONCAT(N'Tên sân bay mẫu đã thuộc mã sân bay khác: ', @SanBayXungDot);
        THROW 50022, @LoiSanBay, 1;
    END;

    INSERT INTO dbo.SANBAY (MaSanBay, TenSanBay, ThanhPho, TrangThai)
    SELECT Mau.MaSanBay, Mau.TenSanBay, Mau.ThanhPho, Mau.TrangThai
    FROM @SanBayMau AS Mau
    WHERE NOT EXISTS (
        SELECT 1
        FROM dbo.SANBAY AS Sb WITH (UPDLOCK, HOLDLOCK)
        WHERE Sb.MaSanBay = Mau.MaSanBay
    );

    DECLARE @HangVeXungDot VARCHAR(10);
    SELECT TOP (1) @HangVeXungDot = Mau.MaHangVe
    FROM @HangVeMau AS Mau
    INNER JOIN dbo.HANGVE AS Hv WITH (UPDLOCK, HOLDLOCK)
        ON Hv.TenHangVe = Mau.TenHangVe
    WHERE Hv.MaHangVe <> Mau.MaHangVe
    ORDER BY Mau.MaHangVe;

    IF @HangVeXungDot IS NOT NULL
    BEGIN
        DECLARE @LoiHangVe NVARCHAR(2048) = CONCAT(N'Tên hạng vé mẫu đã thuộc mã hạng vé khác: ', @HangVeXungDot);
        THROW 50023, @LoiHangVe, 1;
    END;

    INSERT INTO dbo.HANGVE (MaHangVe, TenHangVe, TiLeDonGia, TrangThai)
    SELECT Mau.MaHangVe, Mau.TenHangVe, Mau.TiLeDonGia, Mau.TrangThai
    FROM @HangVeMau AS Mau
    WHERE NOT EXISTS (
        SELECT 1
        FROM dbo.HANGVE AS Hv WITH (UPDLOCK, HOLDLOCK)
        WHERE Hv.MaHangVe = Mau.MaHangVe
    );

    INSERT INTO dbo.CHUYENBAY (MaChuyenBay, MaSanBayDi, MaSanBayDen, NgayGioKhoiHanh, ThoiGianBay, DonGia, DaXoa)
    OUTPUT INSERTED.MaChuyenBay INTO @ChuyenBayMoi (MaChuyenBay)
    SELECT Mau.MaChuyenBay, Mau.MaSanBayDi, Mau.MaSanBayDen, Mau.NgayGioKhoiHanh, Mau.ThoiGianBay, Mau.DonGia, Mau.DaXoa
    FROM @ChuyenBayMau AS Mau
    WHERE NOT EXISTS (
        SELECT 1
        FROM dbo.CHUYENBAY AS Cb WITH (UPDLOCK, HOLDLOCK)
        WHERE Cb.MaChuyenBay = Mau.MaChuyenBay
    );

    INSERT INTO dbo.CT_SANBAYTRUNGGIAN (MaChuyenBay, MaSanBay, ThuTuDung, ThoiGianDung, GhiChu)
    SELECT Tg.MaChuyenBay, Tg.MaSanBay, Tg.ThuTuDung, Tg.ThoiGianDung, Tg.GhiChu
    FROM @TrungGianMau AS Tg
    INNER JOIN @ChuyenBayMoi AS Moi ON Moi.MaChuyenBay = Tg.MaChuyenBay;

    INSERT INTO dbo.CT_HANGVE_CHUYENBAY (MaChuyenBay, MaHangVe, SoGhe)
    SELECT HvCb.MaChuyenBay, HvCb.MaHangVe, HvCb.SoGhe
    FROM @HangVeChuyenBayMau AS HvCb
    INNER JOIN @ChuyenBayMoi AS Moi ON Moi.MaChuyenBay = HvCb.MaChuyenBay;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
