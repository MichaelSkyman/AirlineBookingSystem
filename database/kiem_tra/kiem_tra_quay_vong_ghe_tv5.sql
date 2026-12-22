-- JOB-03. Chạy bằng sqlcmd -b trên DB test riêng, đã cài schema, seed và procedure.
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() NOT LIKE N'AirlineBooking[_]TV5[_]Test[_]%'
    THROW 50120, N'Chỉ chạy trên DB test riêng AirlineBooking_TV5_Test_*.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @maChuyenBay varchar(10), @maHangVe varchar(10);
    SELECT @maChuyenBay = MaChuyenBay, @maHangVe = MaHangVe
    FROM dbo.PHIEUDATCHO
    WHERE MaPhieuDat = 'PD2026120599105' AND TrangThai = 1;

    IF NOT EXISTS (
        SELECT 1 FROM dbo.PHIEUDATCHO
        WHERE MaPhieuDat = 'PD2026120599106' AND TrangThai = 1
          AND MaChuyenBay = @maChuyenBay AND MaHangVe = @maHangVe
    )
        THROW 50121, N'Cần hai phiếu seed TV4 còn giữ chỗ trên cùng chuyến và hạng.', 1;

    DECLARE @homNay date = CONVERT(date, DATEADD(hour, 7, SYSUTCDATETIME()));
    UPDATE dbo.CHUYENBAY
    SET NgayGioKhoiHanh = DATEADD(day, -1, @homNay)
    WHERE MaChuyenBay = @maChuyenBay;

    DECLARE @cacMoc table (
        Moc int PRIMARY KEY,
        TongGhe int NOT NULL,
        VeDaBan int NOT NULL,
        PhieuGiuCho int NOT NULL,
        GheTrong int NOT NULL,
        NhatKyHuy int NOT NULL
    );
    DECLARE @moc int = 0;
    WHILE @moc <= 2
    BEGIN
        IF @moc > 0
            EXEC dbo.usp_HuyPhieuQuaHan;

        INSERT @cacMoc (Moc, TongGhe, VeDaBan, PhieuGiuCho, GheTrong, NhatKyHuy)
        SELECT @moc, hv.SoGhe, ve.SoVe, p.SoPhieu,
               hv.SoGhe - ve.SoVe - p.SoPhieu, nk.SoDong
        FROM dbo.CT_HANGVE_CHUYENBAY AS hv
        CROSS APPLY (
            SELECT COUNT(*) AS SoVe
            FROM dbo.VE
            WHERE MaChuyenBay = hv.MaChuyenBay AND MaHangVe = hv.MaHangVe
        ) AS ve
        CROSS APPLY (
            SELECT COUNT(*) AS SoPhieu
            FROM dbo.PHIEUDATCHO
            WHERE MaChuyenBay = hv.MaChuyenBay AND MaHangVe = hv.MaHangVe AND TrangThai = 1
        ) AS p
        CROSS APPLY (
            SELECT COUNT(*) AS SoDong
            FROM dbo.NHATKY
            WHERE HanhDong = N'Hủy phiếu quá hạn'
              AND DoiTuong IN (N'PHIEUDATCHO PD2026120599105', N'PHIEUDATCHO PD2026120599106')
        ) AS nk
        WHERE hv.MaChuyenBay = @maChuyenBay AND hv.MaHangVe = @maHangVe;

        IF @moc = 0 AND NOT EXISTS (
            SELECT 1 FROM @cacMoc
            WHERE Moc = 0 AND TongGhe = 10 AND VeDaBan = 4 AND PhieuGiuCho = 2 AND GheTrong = 4
        )
            THROW 50122, N'Dữ liệu đầu vào phải có đúng 10 ghế, 4 vé và 2 phiếu giữ chỗ.', 1;

        SET @moc += 1;
    END;

    SELECT Moc, TongGhe, VeDaBan, PhieuGiuCho, GheTrong, NhatKyHuy
    FROM @cacMoc ORDER BY Moc;

    IF (SELECT COUNT(*) FROM @cacMoc
        WHERE Moc IN (1, 2) AND TongGhe = 10 AND VeDaBan = 4
          AND PhieuGiuCho = 0 AND GheTrong = 6
          AND NhatKyHuy = (SELECT NhatKyHuy + 2 FROM @cacMoc WHERE Moc = 0)) <> 2
        THROW 50123, N'Sai số ghế hoặc nhật ký sau khi quét lần đầu hoặc quét lặp.', 1;

    IF (SELECT COUNT(*) FROM dbo.PHIEUDATCHO
        WHERE MaPhieuDat IN ('PD2026120599105', 'PD2026120599106') AND TrangThai = 3) <> 2
        THROW 50124, N'Hai phiếu demo phải đều chuyển sang trạng thái 3.', 1;

    ROLLBACK;
    PRINT N'PASS JOB-03: Ghe trong 4 -> 6 -> 6. Da rollback du lieu thu.';
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK;
    THROW;
END CATCH;
