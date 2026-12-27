-- TV4 Phase 1. Chạy sau schema và dữ liệu chuyến bay trên database phát triển.
-- Từ thư mục database, dùng SQL Server Express cục bộ:
-- sqlcmd -S "lpc:.\SQLEXPRESS" -E -C -I -b -f 65001 -x -d AirlineBooking -i 03_seed_system.sql
-- Seed tự chọn cặp chuyến/hạng đủ 6 ghế trống, ưu tiên cặp trống có 10 ghế.
-- Khi chạy lại, cặp chuyến/hạng được lấy từ các giao dịch demo đã tồn tại.
-- Tài khoản demo công khai, chỉ dùng cho môi trường phát triển cục bộ.
-- Username                 Password phát triển
-- tv4.demo.banve           Tv4DemoBanVe2026!
-- tv4.demo.dieuhanh        Tv4DemoDieuHanh2026!
-- tv4.demo.quanly          Tv4DemoQuanLy2026!
-- tv4.demo.quantri         Tv4DemoQuanTri2026!

IF @@TRANCOUNT <> 0
BEGIN
    RAISERROR(N'Seed TV4 phải chạy trong phiên không có transaction đang mở.', 16, 1);
    RETURN;
END;

SET ANSI_NULLS, ANSI_PADDING, ANSI_WARNINGS, ARITHABORT, CONCAT_NULL_YIELDS_NULL, QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET IMPLICIT_TRANSACTIONS OFF;
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @TaiKhoanDemo TABLE (
    TenDangNhap VARCHAR(50) COLLATE DATABASE_DEFAULT PRIMARY KEY,
    MatKhauBam VARCHAR(255) NOT NULL,
    HoTen NVARCHAR(100) NOT NULL,
    VaiTro NVARCHAR(30) NOT NULL
);

INSERT INTO @TaiKhoanDemo (TenDangNhap, MatKhauBam, HoTen, VaiTro) VALUES
    ('tv4.demo.banve',     '$2a$11$hTcNw3GntjMG4IIFi14JveBN0SNkcbM7Ta3oxbUxGTbQ4gBT76sem', N'Demo bán vé',      N'NhanVienBanVe'),
    ('tv4.demo.dieuhanh', '$2a$11$Ym7.rhIcKlYMkHyPxU99xuMkdkOJwLNhxyNqQD1JkaZfOVo8gh24q', N'Demo điều hành',   N'NhanVienDieuHanh'),
    ('tv4.demo.quanly',    '$2a$11$ZtCdCyEWzumLSbmpC.BCyOJxMygIGnKI1nvn3LGOiKie.HQkNH.Vy', N'Demo quản lý',     N'QuanLy'),
    ('tv4.demo.quantri',   '$2a$11$0H0gx0DLPgZZ0BlvdnyjN.pTierjjYa0ZboSVmXhcWri1kjpnekwG', N'Demo quản trị',    N'QuanTriHeThong');

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @KetQuaKhoa INT;
    EXEC @KetQuaKhoa = sys.sp_getapplock
        @Resource = N'AirlineBooking.database.03_seed_system',
        @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
    IF @KetQuaKhoa < 0
        THROW 50039, N'Không thể lấy khóa chạy seed TV4. Hãy chạy lại sau khi phiên seed khác kết thúc.', 1;

    DECLARE @ThamSoThieu VARCHAR(50);
    SELECT TOP (1) @ThamSoThieu = YeuCau.TenThamSo
    FROM (VALUES
        ('SoSanBayToiDa'),
        ('ThoiGianBayToiThieu'),
        ('SoSanBayTrungGianToiDa'),
        ('ThoiGianDungToiThieu'),
        ('ThoiGianDungToiDa'),
        ('SoNgayDatVeTruocToiThieu'),
        ('SoNgayHuyPhieuTruocKhoiHanh'),
        ('RateLimitTaiKhoanMoiPhut'),
        ('RateLimitIPMoiPhut')
    ) AS YeuCau(TenThamSo)
    WHERE NOT EXISTS (
        SELECT 1
        FROM dbo.THAMSO AS ThamSo WITH (HOLDLOCK)
        WHERE ThamSo.TenThamSo = YeuCau.TenThamSo
    )
    ORDER BY YeuCau.TenThamSo;

    IF @ThamSoThieu IS NOT NULL
    BEGIN
        DECLARE @LoiThamSo NVARCHAR(2048) = CONCAT(N'Thiếu khóa THAMSO bắt buộc: ', @ThamSoThieu);
        THROW 50031, @LoiThamSo, 1;
    END;

    DECLARE @TaiKhoanXungDot VARCHAR(50);
    SELECT TOP (1) @TaiKhoanXungDot = Demo.TenDangNhap
    FROM @TaiKhoanDemo AS Demo
    INNER JOIN dbo.NGUOIDUNG AS NguoiDung WITH (UPDLOCK, HOLDLOCK)
        ON NguoiDung.TenDangNhap = Demo.TenDangNhap
    WHERE NguoiDung.VaiTro COLLATE Latin1_General_100_BIN2 <> Demo.VaiTro COLLATE Latin1_General_100_BIN2
        OR DATALENGTH(NguoiDung.VaiTro) <> DATALENGTH(Demo.VaiTro)
    ORDER BY Demo.TenDangNhap;

    IF @TaiKhoanXungDot IS NOT NULL
    BEGIN
        DECLARE @LoiTaiKhoan NVARCHAR(2048) = CONCAT(N'Username demo đã tồn tại với vai trò khác: ', @TaiKhoanXungDot);
        THROW 50032, @LoiTaiKhoan, 1;
    END;

    INSERT INTO dbo.NGUOIDUNG (TenDangNhap, MatKhauBam, HoTen, VaiTro, TrangThai)
    SELECT Demo.TenDangNhap, Demo.MatKhauBam, Demo.HoTen, Demo.VaiTro, 1
    FROM @TaiKhoanDemo AS Demo
    WHERE NOT EXISTS (
        SELECT 1
        FROM dbo.NGUOIDUNG AS NguoiDung WITH (UPDLOCK, HOLDLOCK)
        WHERE NguoiDung.TenDangNhap = Demo.TenDangNhap
    );

    DECLARE @MaNguoiDung INT;
    SELECT @MaNguoiDung = MaNguoiDung
    FROM dbo.NGUOIDUNG
    WHERE TenDangNhap = 'tv4.demo.banve';

    -- Mã giao dịch cố định để chạy lại. Dữ liệu hành khách chỉ dùng cho demo.
    DECLARE @GiaoDichDemo TABLE (
        MaVe VARCHAR(15) COLLATE DATABASE_DEFAULT NULL,
        MaPhieuDat VARCHAR(15) COLLATE DATABASE_DEFAULT NULL,
        TrangThai TINYINT NULL,
        HoTenHanhKhach NVARCHAR(100) NOT NULL,
        CMND VARCHAR(12) NOT NULL,
        DienThoai VARCHAR(10) NOT NULL
    );
    INSERT INTO @GiaoDichDemo (MaVe, MaPhieuDat, TrangThai, HoTenHanhKhach, CMND, DienThoai) VALUES
        ('VE2026120599101', NULL,              NULL, N'Hành khách demo TV4 1', '000000009101', '0900009101'),
        ('VE2026120599102', NULL,              NULL, N'Hành khách demo TV4 2', '000000009102', '0900009102'),
        ('VE2026120599103', NULL,              NULL, N'Hành khách demo TV4 3', '000000009103', '0900009103'),
        ('VE2026120599104', 'PD2026120599104', 2,    N'Hành khách demo TV4 4', '000000009104', '0900009104'),
        (NULL,              'PD2026120599105', 1,    N'Hành khách demo TV4 5', '000000009105', '0900009105'),
        (NULL,              'PD2026120599106', 1,    N'Hành khách demo TV4 6', '000000009106', '0900009106'),
        (NULL,              'PD2026120599107', 3,    N'Hành khách demo TV4 7', '000000009107', '0900009107');

    DECLARE @MaChuyenBay VARCHAR(10), @MaHangVe VARCHAR(10);
    DECLARE @CapDaCo TABLE (MaChuyenBay VARCHAR(10), MaHangVe VARCHAR(10));
    INSERT INTO @CapDaCo (MaChuyenBay, MaHangVe)
    SELECT Ve.MaChuyenBay, Ve.MaHangVe
    FROM @GiaoDichDemo AS Demo
    JOIN dbo.VE AS Ve WITH (UPDLOCK, HOLDLOCK) ON Ve.MaVe = Demo.MaVe
    UNION
    SELECT Phieu.MaChuyenBay, Phieu.MaHangVe
    FROM @GiaoDichDemo AS Demo
    JOIN dbo.PHIEUDATCHO AS Phieu WITH (UPDLOCK, HOLDLOCK) ON Phieu.MaPhieuDat = Demo.MaPhieuDat;

    IF (SELECT COUNT(*) FROM @CapDaCo) > 1
        THROW 50034, N'Mã giao dịch demo đã nằm trên nhiều cặp chuyến bay và hạng vé.', 1;

    SELECT @MaChuyenBay = MaChuyenBay, @MaHangVe = MaHangVe FROM @CapDaCo;
    -- Hiệu lực chuyến dùng giờ Việt Nam hiện tại, độc lập múi giờ máy chạy SQL.
    DECLARE @HienTai DATETIME2(7) = DATEADD(HOUR, 7, SYSUTCDATETIME());
    DECLARE @SoNgayDatToiThieu INT = (
        SELECT GiaTri FROM dbo.THAMSO WITH (HOLDLOCK) WHERE TenThamSo = 'SoNgayDatVeTruocToiThieu'
    );

    IF @MaChuyenBay IS NULL
    BEGIN
        SELECT TOP (1) @MaChuyenBay = ChiTiet.MaChuyenBay, @MaHangVe = ChiTiet.MaHangVe
        FROM dbo.CT_HANGVE_CHUYENBAY AS ChiTiet
        JOIN dbo.CHUYENBAY AS ChuyenBay ON ChuyenBay.MaChuyenBay = ChiTiet.MaChuyenBay
        JOIN dbo.HANGVE AS HangVe ON HangVe.MaHangVe = ChiTiet.MaHangVe
        CROSS APPLY (
            SELECT COUNT_BIG(*) AS SoVe FROM dbo.VE AS Ve
            WHERE Ve.MaChuyenBay = ChiTiet.MaChuyenBay AND Ve.MaHangVe = ChiTiet.MaHangVe
        ) AS VeDaBan
        CROSS APPLY (
            SELECT COUNT_BIG(*) AS SoPhieu FROM dbo.PHIEUDATCHO AS Phieu
            WHERE Phieu.MaChuyenBay = ChiTiet.MaChuyenBay AND Phieu.MaHangVe = ChiTiet.MaHangVe
                AND Phieu.TrangThai = 1
        ) AS PhieuCho
        WHERE ChuyenBay.DaXoa = 0 AND HangVe.TrangThai = 1 AND ChuyenBay.NgayGioKhoiHanh > @HienTai
            AND DATEDIFF(DAY, @HienTai, ChuyenBay.NgayGioKhoiHanh) >= @SoNgayDatToiThieu
            AND ChiTiet.SoGhe - VeDaBan.SoVe - PhieuCho.SoPhieu >= 6
            AND TRY_CONVERT(DECIMAL(18,0), ChuyenBay.DonGia * HangVe.TiLeDonGia / 100) > 0
        ORDER BY CASE WHEN ChiTiet.SoGhe = 10 AND VeDaBan.SoVe + PhieuCho.SoPhieu = 0 THEN 0 ELSE 1 END,
                 ChuyenBay.NgayGioKhoiHanh, ChiTiet.MaChuyenBay, ChiTiet.MaHangVe;
    END;

    -- Kiểm tra lại cặp đã chọn dưới khóa trước khi sử dụng sức chứa và giá.
    DECLARE @SoGhe INT, @KhoiHanh DATETIME2(0), @DonGia DECIMAL(18,0), @TiLeDonGia DECIMAL(5,2);
    DECLARE @DaXoa BIT, @HangVeHoatDong BIT;
    SELECT @SoGhe = ChiTiet.SoGhe, @KhoiHanh = ChuyenBay.NgayGioKhoiHanh,
           @DonGia = ChuyenBay.DonGia, @TiLeDonGia = HangVe.TiLeDonGia,
           @DaXoa = ChuyenBay.DaXoa, @HangVeHoatDong = HangVe.TrangThai
    FROM dbo.CT_HANGVE_CHUYENBAY AS ChiTiet WITH (UPDLOCK, HOLDLOCK)
    JOIN dbo.CHUYENBAY AS ChuyenBay WITH (HOLDLOCK) ON ChuyenBay.MaChuyenBay = ChiTiet.MaChuyenBay
    JOIN dbo.HANGVE AS HangVe WITH (HOLDLOCK) ON HangVe.MaHangVe = ChiTiet.MaHangVe
    WHERE ChiTiet.MaChuyenBay = @MaChuyenBay AND ChiTiet.MaHangVe = @MaHangVe;

    IF @SoGhe IS NULL
        THROW 50033, N'Không có cặp chuyến bay và hạng vé phù hợp để seed TV4.', 1;

    IF EXISTS (
        SELECT 1
        FROM @GiaoDichDemo AS Demo
        JOIN dbo.PHIEUDATCHO AS Phieu WITH (UPDLOCK, HOLDLOCK) ON Phieu.MaPhieuDat = Demo.MaPhieuDat
        WHERE EXISTS (
            SELECT Phieu.MaChuyenBay, Phieu.MaHangVe, Phieu.TrangThai, Phieu.MaNguoiDung,
                   Phieu.HoTenHanhKhach, Phieu.CMND, Phieu.DienThoai
            EXCEPT
            SELECT @MaChuyenBay, @MaHangVe, Demo.TrangThai, @MaNguoiDung,
                   Demo.HoTenHanhKhach, Demo.CMND, Demo.DienThoai
        )
    ) OR EXISTS (
        SELECT 1
        FROM @GiaoDichDemo AS Demo
        JOIN dbo.VE AS Ve WITH (UPDLOCK, HOLDLOCK) ON Ve.MaVe = Demo.MaVe
        LEFT JOIN dbo.PHIEUDATCHO AS Phieu ON Phieu.MaPhieuDat = Ve.MaPhieuDat
        WHERE EXISTS (
            SELECT Ve.MaChuyenBay, Ve.MaHangVe, Ve.MaPhieuDat, Ve.MaNguoiDung,
                   Ve.HoTenHanhKhach, Ve.CMND, Ve.DienThoai
            EXCEPT
            SELECT @MaChuyenBay, @MaHangVe, Demo.MaPhieuDat, @MaNguoiDung,
                   Demo.HoTenHanhKhach, Demo.CMND, Demo.DienThoai
        )
        OR Ve.GiaTien <> Phieu.GiaTien OR Ve.NgayBan < Phieu.NgayDat
    ) OR EXISTS (
        SELECT 1
        FROM @GiaoDichDemo AS Demo
        JOIN dbo.VE AS Ve WITH (UPDLOCK, HOLDLOCK) ON Ve.MaPhieuDat = Demo.MaPhieuDat
        WHERE Demo.MaVe IS NULL OR Ve.MaVe <> Demo.MaVe
    )
        THROW 50034, N'Mã vé hoặc phiếu demo đã có dữ liệu hoặc liên kết xung đột.', 1;

    DECLARE @SoVeMoi INT = (
        SELECT COUNT(*) FROM @GiaoDichDemo AS Demo
        WHERE Demo.MaVe IS NOT NULL AND NOT EXISTS (
            SELECT 1 FROM dbo.VE WITH (UPDLOCK, HOLDLOCK) WHERE MaVe = Demo.MaVe
        )
    );
    DECLARE @SoPhieuMoi INT, @SoPhieuChoMoi INT;
    SELECT @SoPhieuMoi = COUNT(*),
           @SoPhieuChoMoi = COALESCE(SUM(CASE WHEN Demo.TrangThai = 1 THEN 1 ELSE 0 END), 0)
    FROM @GiaoDichDemo AS Demo
    WHERE Demo.MaPhieuDat IS NOT NULL AND NOT EXISTS (
        SELECT 1 FROM dbo.PHIEUDATCHO WITH (UPDLOCK, HOLDLOCK) WHERE MaPhieuDat = Demo.MaPhieuDat
    );

    IF @SoVeMoi + @SoPhieuMoi > 0
    BEGIN
        SET @HienTai = DATEADD(HOUR, 7, SYSUTCDATETIME());
        IF @DaXoa = 1 OR @HangVeHoatDong = 0 OR @KhoiHanh <= @HienTai
            THROW 50035, N'Chuyến phải còn hiệu lực và chưa khởi hành, hạng vé phải đang hoạt động.', 1;

        IF @SoPhieuChoMoi > 0 AND DATEDIFF(DAY, @HienTai, @KhoiHanh) < @SoNgayDatToiThieu
            THROW 50038, N'Chuyến bay không đủ thời gian đặt chỗ tối thiểu cho phiếu demo.', 1;

        DECLARE @SoVeHienCo BIGINT = (
            SELECT COUNT_BIG(*) FROM dbo.VE WITH (UPDLOCK, HOLDLOCK)
            WHERE MaChuyenBay = @MaChuyenBay AND MaHangVe = @MaHangVe
        );
        DECLARE @SoPhieuChoHienCo BIGINT = (
            SELECT COUNT_BIG(*) FROM dbo.PHIEUDATCHO WITH (UPDLOCK, HOLDLOCK)
            WHERE MaChuyenBay = @MaChuyenBay AND MaHangVe = @MaHangVe AND TrangThai = 1
        );
        IF @SoGhe - @SoVeHienCo - @SoPhieuChoHienCo < @SoVeMoi + @SoPhieuChoMoi
            THROW 50036, N'Cặp chuyến bay và hạng vé không còn đủ ghế cho dữ liệu demo.', 1;

        DECLARE @GiaMoi DECIMAL(18,0) = TRY_CONVERT(DECIMAL(18,0), @DonGia * @TiLeDonGia / 100);
        IF (@GiaMoi IS NULL OR @GiaMoi <= 0) AND (
            @SoPhieuMoi > 0 OR EXISTS (
                SELECT 1 FROM @GiaoDichDemo AS Demo
                WHERE Demo.MaVe IS NOT NULL AND Demo.MaPhieuDat IS NULL AND NOT EXISTS (
                    SELECT 1 FROM dbo.VE WHERE MaVe = Demo.MaVe
                )
            )
        )
            THROW 50037, N'Giá từ chuyến bay và hạng vé ngoài phạm vi GiaTien.', 1;

        -- Fixture lịch sử: giữ nguyên 8 mã cho TV5. Ngày địa phương lấy từ yyyyMMdd
        -- trong mã, dùng đầu ngày UTC+7. Không sửa thời điểm hoặc giá của dòng cũ.
        -- Không trộn ngày lịch sử cũ với mã mới, hoặc tạo lại cùng hành khách
        -- demo dưới mã khác. Bộ cũ đầy đủ vẫn được giữ nguyên để đối chiếu.
        IF EXISTS (
            SELECT 1 FROM @GiaoDichDemo AS Demo
            JOIN dbo.PHIEUDATCHO AS Phieu ON Phieu.MaPhieuDat = Demo.MaPhieuDat
            WHERE CONVERT(CHAR(8), Phieu.NgayDat, 112) <> SUBSTRING(Demo.MaPhieuDat, 3, 8)
        ) OR EXISTS (
            SELECT 1 FROM @GiaoDichDemo AS Demo
            JOIN dbo.VE AS Ve ON Ve.MaVe = Demo.MaVe
            WHERE CONVERT(CHAR(8), Ve.NgayBan, 112) <> SUBSTRING(Demo.MaVe, 3, 8)
        ) OR EXISTS (
            SELECT 1 FROM @GiaoDichDemo AS Demo
            JOIN dbo.PHIEUDATCHO AS Phieu ON Phieu.CMND = Demo.CMND AND Phieu.HoTenHanhKhach = Demo.HoTenHanhKhach
            WHERE Demo.MaPhieuDat IS NOT NULL AND Phieu.MaNguoiDung = @MaNguoiDung
              AND NOT EXISTS (SELECT 1 FROM dbo.PHIEUDATCHO WHERE MaPhieuDat = Demo.MaPhieuDat)
        ) OR EXISTS (
            SELECT 1 FROM @GiaoDichDemo AS Demo
            JOIN dbo.VE AS Ve ON Ve.CMND = Demo.CMND AND Ve.HoTenHanhKhach = Demo.HoTenHanhKhach
            WHERE Demo.MaVe IS NOT NULL AND Ve.MaNguoiDung = @MaNguoiDung
              AND NOT EXISTS (SELECT 1 FROM dbo.VE WHERE MaVe = Demo.MaVe)
        )
            THROW 50034, N'Bộ demo chưa đủ và có ngày hoặc mã xung đột. Hãy tạo database demo mới.', 1;

        INSERT INTO dbo.PHIEUDATCHO (MaPhieuDat, MaChuyenBay, MaHangVe, HoTenHanhKhach,
                                    CMND, DienThoai, GiaTien, NgayDat, TrangThai, MaNguoiDung)
        SELECT Demo.MaPhieuDat, @MaChuyenBay, @MaHangVe, Demo.HoTenHanhKhach,
               Demo.CMND, Demo.DienThoai, @GiaMoi,
               CONVERT(DATETIME2(0), SUBSTRING(Demo.MaPhieuDat, 3, 8), 112), Demo.TrangThai, @MaNguoiDung
        FROM @GiaoDichDemo AS Demo
        WHERE Demo.MaPhieuDat IS NOT NULL AND NOT EXISTS (
            SELECT 1 FROM dbo.PHIEUDATCHO WHERE MaPhieuDat = Demo.MaPhieuDat
        );

        INSERT INTO dbo.VE (MaVe, MaChuyenBay, MaHangVe, MaPhieuDat, HoTenHanhKhach,
                           CMND, DienThoai, GiaTien, NgayBan, MaNguoiDung)
        SELECT Demo.MaVe, @MaChuyenBay, @MaHangVe, Demo.MaPhieuDat, Demo.HoTenHanhKhach,
               Demo.CMND, Demo.DienThoai, COALESCE(Phieu.GiaTien, @GiaMoi),
               COALESCE(Phieu.NgayDat, CONVERT(DATETIME2(0), SUBSTRING(Demo.MaVe, 3, 8), 112)),
               @MaNguoiDung
        FROM @GiaoDichDemo AS Demo
        LEFT JOIN dbo.PHIEUDATCHO AS Phieu ON Phieu.MaPhieuDat = Demo.MaPhieuDat
        WHERE Demo.MaVe IS NOT NULL AND NOT EXISTS (
            SELECT 1 FROM dbo.VE WHERE MaVe = Demo.MaVe
        );
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
