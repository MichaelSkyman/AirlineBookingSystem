-- Mặc định chỉ xem. Sau khi sao lưu, đối chiếu tên, kiểm tra đúng DB và người quản lý,
-- điền ba tham số dưới đây vào bản sao script. Chạy độc lập, không bọc transaction ngoài.
DECLARE @Dich sysname = NULL, @QuanLy int = NULL, @ApDung bit = 0;
IF DB_ID()<=4 OR @@TRANCOUNT<>0 THROW 51020,N'Sai ngữ cảnh nâng cấp.',1;
IF @ApDung=1 AND (@Dich IS NULL OR @Dich<>DB_NAME()) THROW 51021,N'Chưa xác nhận database.',1;
SET XACT_ABORT ON;
DECLARE @m TABLE(ma varchar(10) PRIMARY KEY, cu nvarchar(50), moi nvarchar(50), tile decimal(5,2));
INSERT @m VALUES ('HV1',N'Hạng 1',N'Thương gia',105),('HV2',N'Hạng 2',N'Phổ thông',100);
BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @doi TABLE(ma varchar(10),cu nvarchar(50),moi nvarchar(50));
    -- Danh mục nhỏ, khóa ngắn để không có thay đổi QĐ6 chen vào giữa kiểm tra và ghi.
    DECLARE @n int;
    SELECT @n=COUNT(*) FROM dbo.HANGVE WITH(TABLOCKX,HOLDLOCK);
    SELECT h.MaHangVe,h.TenHangVe,h.TiLeDonGia,h.TrangThai,m.moi AS TenDeNghi
    FROM dbo.HANGVE h JOIN @m m ON h.MaHangVe=m.ma;
    IF EXISTS(SELECT 1 FROM @m m LEFT JOIN dbo.HANGVE h ON h.MaHangVe=m.ma
        WHERE h.MaHangVe IS NULL OR h.TrangThai<>1 OR h.TiLeDonGia<>m.tile OR
        (CONVERT(varbinary(100),h.TenHangVe) NOT IN (CONVERT(varbinary(100),m.cu),CONVERT(varbinary(100),m.moi))))
        THROW 51022,N'Thiếu hoặc đã tùy chỉnh hạng. Cần đối chiếu thủ công.',1;
    IF EXISTS(SELECT 1 FROM dbo.HANGVE h JOIN @m m ON m.moi=h.TenHangVe AND m.ma<>h.MaHangVe)
        THROW 51023,N'Tên đã thuộc hạng khác.',1;
    IF @ApDung=1
    BEGIN
        IF NOT EXISTS(SELECT 1 FROM dbo.NGUOIDUNG WITH(HOLDLOCK) WHERE MaNguoiDung=@QuanLy AND VaiTro='QuanLy' AND TrangThai=1)
            THROW 51024,N'Chưa xác nhận quản lý.',1;
        IF EXISTS (SELECT 1 FROM dbo.HANGVE h JOIN @m m ON h.MaHangVe=m.ma WHERE h.TenHangVe=m.cu)
        BEGIN
            UPDATE h SET TenHangVe=m.moi OUTPUT inserted.MaHangVe,deleted.TenHangVe,inserted.TenHangVe INTO @doi
            FROM dbo.HANGVE h JOIN @m m ON h.MaHangVe=m.ma WHERE h.TenHangVe=m.cu;
            INSERT dbo.NHATKY(MaNguoiDung,ThoiDiem,HanhDong,DoiTuong,GiaTriCu,GiaTriMoi)
            SELECT @QuanLy,DATEADD(hour,7,SYSUTCDATETIME()),N'Đổi tên hạng mặc định',CONCAT('HANGVE ',ma),
                   CONCAT(N'{"TenHangVe":"',cu,N'"}'),CONCAT(N'{"TenHangVe":"',moi,N'"}') FROM @doi;
        END;
    END;
    COMMIT;
    SELECT COUNT(*) AS SoDongDaDoi FROM @doi;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK;
    THROW;
END CATCH;
