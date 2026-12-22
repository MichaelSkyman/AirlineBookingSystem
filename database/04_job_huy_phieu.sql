SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
CREATE OR ALTER PROCEDURE dbo.usp_HuyPhieuQuaHan
    @MaNguoiDung int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @soNgay int, @soNgayDaChon int, @maChuyenBay varchar(10);
    DECLARE @luc datetime2(7) = DATEADD(hour, 7, SYSUTCDATETIME());
    DECLARE @chuyenDenHan TABLE (MaChuyenBay varchar(10) PRIMARY KEY);
    DECLARE @daHuy TABLE (MaPhieuDat varchar(15) PRIMARY KEY);

    BEGIN TRY
        SELECT @soNgayDaChon = GiaTri FROM dbo.THAMSO
        WHERE TenThamSo = 'SoNgayHuyPhieuTruocKhoiHanh';
        IF @soNgayDaChon IS NULL OR @soNgayDaChon < 0
            THROW 50101, N'Thiếu hoặc sai tham số số ngày hủy phiếu.', 1;

        INSERT @chuyenDenHan (MaChuyenBay)
        SELECT c.MaChuyenBay
        FROM dbo.CHUYENBAY AS c
        WHERE DATEDIFF(day, @luc, c.NgayGioKhoiHanh) <= @soNgayDaChon
          AND EXISTS (SELECT 1 FROM dbo.PHIEUDATCHO AS p
                      WHERE p.MaChuyenBay = c.MaChuyenBay AND p.TrangThai = 1);

        BEGIN TRANSACTION;
        -- Khóa cùng khóa chính với BM1–BM3 trước khi đọc lại cấu hình hoặc cập nhật phiếu.
        DECLARE chuyen CURSOR LOCAL FAST_FORWARD FOR
            SELECT MaChuyenBay FROM @chuyenDenHan ORDER BY MaChuyenBay;
        OPEN chuyen;
        FETCH NEXT FROM chuyen INTO @maChuyenBay;
        WHILE @@FETCH_STATUS = 0
        BEGIN
            DECLARE @maDaKhoa varchar(10);
            SELECT @maDaKhoa = MaChuyenBay
            FROM dbo.CHUYENBAY WITH (UPDLOCK, HOLDLOCK, INDEX(PK_CHUYENBAY))
            WHERE MaChuyenBay = @maChuyenBay;
            FETCH NEXT FROM chuyen INTO @maChuyenBay;
        END;
        CLOSE chuyen;
        DEALLOCATE chuyen;

        SELECT @soNgay = GiaTri FROM dbo.THAMSO WITH (HOLDLOCK)
        WHERE TenThamSo = 'SoNgayHuyPhieuTruocKhoiHanh';
        IF @soNgay IS NULL OR @soNgay < 0
            THROW 50101, N'Thiếu hoặc sai tham số số ngày hủy phiếu.', 1;
        IF @soNgay <> @soNgayDaChon
            THROW 50102, N'Quy định hủy phiếu vừa thay đổi. Hãy chạy lại tác vụ.', 1;

        UPDATE p
        SET TrangThai = 3
        OUTPUT inserted.MaPhieuDat INTO @daHuy
        FROM @chuyenDenHan AS ds
        JOIN dbo.CHUYENBAY AS c ON c.MaChuyenBay = ds.MaChuyenBay
        JOIN dbo.PHIEUDATCHO AS p ON p.MaChuyenBay = ds.MaChuyenBay
        WHERE p.TrangThai = 1
          AND DATEDIFF(day, @luc, c.NgayGioKhoiHanh) <= @soNgay
        OPTION (FORCE ORDER, LOOP JOIN);

        INSERT dbo.NHATKY(MaNguoiDung, ThoiDiem, HanhDong, DoiTuong, GiaTriCu, GiaTriMoi)
        SELECT @MaNguoiDung, @luc, N'Hủy phiếu quá hạn', CONCAT(N'PHIEUDATCHO ', MaPhieuDat),
               N'{"TrangThai":1}', N'{"TrangThai":3}' FROM @daHuy;
        COMMIT;
        SELECT COUNT(*) AS SoPhieuDaHuy FROM @daHuy;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK;
        THROW;
    END CATCH
END;
GO
