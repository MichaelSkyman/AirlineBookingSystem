-- Kiểm tra ràng buộc của 01_schema.sql. Mọi dữ liệu thử đều được rollback.
-- Chạy: sqlcmd -I -b -f 65001 -d AirlineBooking -i kiem_tra_schema.sql   (cần -I vì VE có chỉ mục điều kiện)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
BEGIN TRANSACTION;

INSERT SANBAY(MaSanBay,TenSanBay,ThanhPho) VALUES ('ZZA',N'Thử A',N'A'),('ZZB',N'Thử B',N'B'),('ZZC',N'Thử C',N'C');
INSERT CHUYENBAY(MaChuyenBay,MaSanBayDi,MaSanBayDen,NgayGioKhoiHanh,ThoiGianBay,DonGia)
VALUES ('ZZ001','ZZA','ZZB','2030-01-01T08:00:00',60,1000000);
INSERT CT_HANGVE_CHUYENBAY VALUES ('ZZ001','HV1',10);
INSERT CT_SANBAYTRUNGGIAN VALUES ('ZZ001','ZZC',1,15,NULL);
INSERT NGUOIDUNG(TenDangNhap,MatKhauBam,HoTen,VaiTro) VALUES ('zz_test','x',N'Thử','NhanVienBanVe');
DECLARE @nd INT = SCOPE_IDENTITY();

INSERT PHIEUDATCHO(MaPhieuDat,MaChuyenBay,MaHangVe,HoTenHanhKhach,CMND,DienThoai,GiaTien,MaNguoiDung)
SELECT CONCAT('PD20300101',RIGHT(CONCAT('0000',n),5)),'ZZ001','HV1',N'Khách','012345678','0900000000',1050000,@nd
FROM (VALUES (1),(2)) v(n);
INSERT VE(MaVe,MaChuyenBay,MaHangVe,HoTenHanhKhach,CMND,DienThoai,GiaTien,MaNguoiDung)
SELECT CONCAT('VE20300101',RIGHT(CONCAT('0000',n),5)),'ZZ001','HV1',N'Khách','012345678901','0900000000',1050000,@nd
FROM (VALUES (1),(2),(3),(4)) v(n);

DECLARE @trong INT = (SELECT c.SoGhe
    - (SELECT COUNT(*) FROM VE v WHERE v.MaChuyenBay=c.MaChuyenBay AND v.MaHangVe=c.MaHangVe)
    - (SELECT COUNT(*) FROM PHIEUDATCHO p WHERE p.MaChuyenBay=c.MaChuyenBay AND p.MaHangVe=c.MaHangVe AND p.TrangThai=1)
    FROM CT_HANGVE_CHUYENBAY c WHERE c.MaChuyenBay='ZZ001' AND c.MaHangVe='HV1');
UPDATE VE SET MaPhieuDat='PD2030010100001' WHERE MaVe='VE2030010100001';

DECLARE @ca TABLE (Ten NVARCHAR(100), Lenh NVARCHAR(MAX));
INSERT @ca VALUES
 (N'Sân bay đi trùng đến', N'UPDATE CHUYENBAY SET MaSanBayDen=MaSanBayDi WHERE MaChuyenBay=''ZZ001'''),
 (N'Đơn giá bằng 0', N'UPDATE CHUYENBAY SET DonGia=0 WHERE MaChuyenBay=''ZZ001'''),
 (N'Mã sân bay chữ thường', N'INSERT SANBAY(MaSanBay,TenSanBay,ThanhPho) VALUES (''zzd'',N''D'',N''D'')'),
 (N'Trùng thứ tự dừng', N'INSERT CT_SANBAYTRUNGGIAN VALUES (''ZZ001'',''ZZB'',1,15,NULL)'),
 (N'Số ghế âm', N'UPDATE CT_HANGVE_CHUYENBAY SET SoGhe=-1 WHERE MaChuyenBay=''ZZ001'''),
 (N'CMND 10 số', N'UPDATE VE SET CMND=''0123456789'' WHERE MaVe=''VE2030010100002'''),
 (N'Điện thoại không bắt đầu 0', N'UPDATE VE SET DienThoai=''1900000000'' WHERE MaVe=''VE2030010100002'''),
 (N'Trạng thái phiếu = 4', N'UPDATE PHIEUDATCHO SET TrangThai=4 WHERE MaPhieuDat=''PD2030010100002'''),
 (N'Vé cho hạng chưa mở trên chuyến', N'UPDATE VE SET MaHangVe=''HV2'' WHERE MaVe=''VE2030010100002'''),
 (N'Hai vé cùng một phiếu', N'UPDATE VE SET MaPhieuDat=''PD2030010100001'' WHERE MaVe=''VE2030010100002'''),
 (N'Vai trò lạ', N'UPDATE NGUOIDUNG SET VaiTro=N''Admin'' WHERE TenDangNhap=''zz_test'''),
 (N'Tên đăng nhập có khoảng trắng', N'UPDATE NGUOIDUNG SET TenDangNhap=''zz test'' WHERE TenDangNhap=''zz_test''');

DECLARE @ten NVARCHAR(100), @lenh NVARCHAR(MAX), @loi INT = 0;
DECLARE cur CURSOR LOCAL FAST_FORWARD FOR SELECT Ten, Lenh FROM @ca;
OPEN cur; FETCH NEXT FROM cur INTO @ten, @lenh;
WHILE @@FETCH_STATUS = 0
BEGIN
    BEGIN TRY
        EXEC sp_executesql @lenh;
        SET @loi += 1; PRINT CONCAT(N'HỎNG  (không bị chặn): ', @ten);
    END TRY
    BEGIN CATCH
        IF ERROR_NUMBER() IN (547, 2601, 2627) PRINT CONCAT(N'ĐẠT   bị chặn: ', @ten);
        ELSE BEGIN SET @loi += 1; PRINT CONCAT(N'HỎNG  lỗi khác: ', @ten, N' - ', ERROR_MESSAGE()); END
    END CATCH;
    FETCH NEXT FROM cur INTO @ten, @lenh;
END;
CLOSE cur; DEALLOCATE cur;

IF @trong = 4 PRINT N'ĐẠT   ghế trống 10 - 4 vé - 2 phiếu = 4';
ELSE BEGIN SET @loi += 1; PRINT CONCAT(N'HỎNG  ghế trống = ', @trong); END

ROLLBACK TRANSACTION;
IF @loi > 0 THROW 50001, N'Có ca kiểm tra không đạt.', 1;
PRINT N'TẤT CẢ CA KIỂM TRA ĐẠT.';
