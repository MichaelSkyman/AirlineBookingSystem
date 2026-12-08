-- Chạy trên DB test riêng đã seed 00–03. Toàn bộ thay đổi dữ liệu được rollback.
SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @cb varchar(10), @nay date = CONVERT(date, DATEADD(hour, 7, SYSUTCDATETIME()));
    SELECT @cb = MaChuyenBay FROM dbo.PHIEUDATCHO WHERE MaPhieuDat='PD2026120599105' AND TrangThai=1;
    IF @cb IS NULL THROW 50102, N'Cần phiếu đang giữ chỗ trong seed TV4 ban đầu.', 1;
    UPDATE dbo.THAMSO SET GiaTri=1 WHERE TenThamSo='SoNgayHuyPhieuTruocKhoiHanh';
    DECLARE @truoc bigint = (SELECT COUNT_BIG(*) FROM dbo.NHATKY
       WHERE HanhDong=N'Hủy phiếu quá hạn' AND DoiTuong=N'PHIEUDATCHO PD2026120599105');
    UPDATE dbo.CHUYENBAY SET NgayGioKhoiHanh=DATEADD(day,2,@nay) WHERE MaChuyenBay=@cb;
    EXEC dbo.usp_HuyPhieuQuaHan;
    IF NOT EXISTS (SELECT 1 FROM dbo.PHIEUDATCHO WHERE MaPhieuDat='PD2026120599105' AND TrangThai=1)
        THROW 50103, N'Hủy trước hạn.', 1;
    UPDATE dbo.CHUYENBAY SET NgayGioKhoiHanh=DATEADD(day,1,@nay) WHERE MaChuyenBay=@cb;
    EXEC dbo.usp_HuyPhieuQuaHan;
    IF NOT EXISTS (SELECT 1 FROM dbo.PHIEUDATCHO WHERE MaPhieuDat='PD2026120599105' AND TrangThai=3)
        THROW 50104, N'Không hủy ở ngày biên.', 1;
    DECLARE @lap TABLE (SoPhieuDaHuy int);
    INSERT @lap EXEC dbo.usp_HuyPhieuQuaHan;
    IF EXISTS (SELECT 1 FROM @lap WHERE SoPhieuDaHuy<>0)
        THROW 50105, N'Quét lặp còn hủy thêm phiếu.', 1;
    IF (SELECT COUNT_BIG(*) FROM dbo.NHATKY WHERE HanhDong=N'Hủy phiếu quá hạn'
        AND DoiTuong=N'PHIEUDATCHO PD2026120599105') <> @truoc+1
        THROW 50106, N'Sai số dòng nhật ký.', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.PHIEUDATCHO WHERE MaPhieuDat='PD2026120599104' AND TrangThai=2)
        THROW 50107, N'Sai trạng thái phiếu đã xuất vé.', 1;
    -- Mô phỏng máy bỏ lỡ ngày quét. Phiếu đang giữ của chuyến hôm qua phải được xử lý.
    UPDATE dbo.PHIEUDATCHO SET TrangThai=1 WHERE MaPhieuDat='PD2026120599106';
    UPDATE dbo.CHUYENBAY SET NgayGioKhoiHanh=DATEADD(day,-1,@nay) WHERE MaChuyenBay=@cb;
    EXEC dbo.usp_HuyPhieuQuaHan;
    IF NOT EXISTS (SELECT 1 FROM dbo.PHIEUDATCHO WHERE MaPhieuDat='PD2026120599106' AND TrangThai=3)
        THROW 50108, N'Bỏ sót phiếu khi chạy bù.', 1;
    ROLLBACK;
    PRINT N'PASS - Da rollback du lieu thu.';
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK;
    THROW;
END CATCH;
