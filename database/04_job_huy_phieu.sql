SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
CREATE OR ALTER PROCEDURE dbo.usp_HuyPhieuQuaHan
    @MaNguoiDung int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @soNgay int, @luc datetime2(7);
    DECLARE @daHuy TABLE (MaPhieuDat varchar(15) PRIMARY KEY);

    BEGIN TRY
        BEGIN TRANSACTION;
        SELECT @soNgay = GiaTri FROM dbo.THAMSO WITH (HOLDLOCK)
        WHERE TenThamSo = 'SoNgayHuyPhieuTruocKhoiHanh';
        IF @soNgay IS NULL OR @soNgay < 0
            THROW 50101, N'Thiếu hoặc sai tham số số ngày hủy phiếu.', 1;

        SET @luc = DATEADD(hour, 7, SYSUTCDATETIME());
        UPDATE p
        SET TrangThai = 3
        OUTPUT inserted.MaPhieuDat INTO @daHuy
        FROM dbo.PHIEUDATCHO AS p
        JOIN dbo.CHUYENBAY AS c ON c.MaChuyenBay = p.MaChuyenBay
        WHERE p.TrangThai = 1
          AND DATEDIFF(day, @luc, c.NgayGioKhoiHanh) <= @soNgay;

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
