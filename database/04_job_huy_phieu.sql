SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
CREATE OR ALTER PROCEDURE dbo.usp_HuyPhieuQuaHan
    @MaNguoiDung int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @soNgay int, @soNgayDaChon int, @luc datetime2(7), @cb varchar(10), @hv varchar(10),
            @pd varchar(15), @gio datetime2(0), @dau int, @trangThai tinyint;
    DECLARE @lo TABLE (cb varchar(10), hv varchar(10), pd varchar(15),
                       PRIMARY KEY(cb,hv,pd));
    DECLARE @daHuy TABLE (MaPhieuDat varchar(15) PRIMARY KEY);
    BEGIN TRY
        -- Chỉ định vị trên chỉ mục phủ, không lấy U trên IX trạng thái trước khóa chuyến.
        SELECT @soNgay=GiaTri FROM dbo.THAMSO WHERE TenThamSo='SoNgayHuyPhieuTruocKhoiHanh';
        IF @soNgay IS NULL OR @soNgay<0 THROW 50101, N'Thiếu hoặc sai tham số số ngày hủy phiếu.', 1;
        SET @soNgayDaChon=@soNgay;
        INSERT @lo
        SELECT MaChuyenBay, MaHangVe, MaPhieuDat
        FROM dbo.PHIEUDATCHO WITH (INDEX(IX_PHIEUDATCHO_ChuyenBay_HangVe_TrangThai))
        WHERE TrangThai=1;
        -- Không giữ khóa phiếu trong lúc đọc lịch. Ứng viên mới thuộc lượt kế tiếp.
        SET @luc=DATEADD(hour,7,SYSUTCDATETIME());
        DELETE l FROM @lo l JOIN dbo.CHUYENBAY c ON c.MaChuyenBay=l.cb
        WHERE DATEDIFF(day,@luc,c.NgayGioKhoiHanh)>@soNgay;

        BEGIN TRANSACTION;
        -- Khóa toàn bộ chuyến theo thứ tự cố định trước khi thay đổi bất kỳ phiếu nào.
        DECLARE flights CURSOR LOCAL FAST_FORWARD FOR SELECT DISTINCT cb FROM @lo ORDER BY cb;
        OPEN flights;
        FETCH NEXT FROM flights INTO @cb;
        WHILE @@FETCH_STATUS=0
        BEGIN
            SELECT @gio=NgayGioKhoiHanh FROM dbo.CHUYENBAY WITH (UPDLOCK,HOLDLOCK,INDEX(PK_CHUYENBAY))
            WHERE MaChuyenBay=@cb;
            FETCH NEXT FROM flights INTO @cb;
        END;
        CLOSE flights;
        DEALLOCATE flights;

        DECLARE items CURSOR LOCAL FAST_FORWARD FOR SELECT cb,hv,pd FROM @lo ORDER BY cb,hv,pd;
        OPEN items;
        FETCH NEXT FROM items INTO @cb,@hv,@pd;
        WHILE @@FETCH_STATUS=0
        BEGIN
            SET @gio=NULL;
            SELECT @gio=NgayGioKhoiHanh FROM dbo.CHUYENBAY WITH (UPDLOCK,HOLDLOCK,INDEX(PK_CHUYENBAY)) WHERE MaChuyenBay=@cb;
            SELECT @dau=TrangThai FROM dbo.HANGVE WITH (HOLDLOCK) WHERE MaHangVe=@hv;
            SET @dau=NULL;
            SELECT @dau=SoGhe FROM dbo.CT_HANGVE_CHUYENBAY WITH (UPDLOCK,HOLDLOCK)
            WHERE MaChuyenBay=@cb AND MaHangVe=@hv;
            SET @trangThai=NULL;
            SELECT @trangThai=TrangThai FROM dbo.PHIEUDATCHO WITH (UPDLOCK,HOLDLOCK,INDEX(PK_PHIEUDATCHO))
            WHERE MaPhieuDat=@pd AND MaChuyenBay=@cb AND MaHangVe=@hv;
            SET @soNgay=NULL;
            SELECT @soNgay=GiaTri FROM dbo.THAMSO WITH (HOLDLOCK)
            WHERE TenThamSo='SoNgayHuyPhieuTruocKhoiHanh';
            IF @soNgay IS NULL OR @soNgay<0 THROW 50101, N'Thiếu hoặc sai tham số số ngày hủy phiếu.', 1;
            IF @soNgay<>@soNgayDaChon THROW 50102, N'Quy định hủy phiếu vừa thay đổi. Hãy chạy lại tác vụ.', 1;
            SET @luc=DATEADD(hour,7,SYSUTCDATETIME());
            IF @dau IS NOT NULL AND @trangThai=1 AND DATEDIFF(day,@luc,@gio)<=@soNgay
                UPDATE dbo.PHIEUDATCHO SET TrangThai=3
                OUTPUT inserted.MaPhieuDat INTO @daHuy
                WHERE MaPhieuDat=@pd AND MaChuyenBay=@cb AND MaHangVe=@hv AND TrangThai=1;
            FETCH NEXT FROM items INTO @cb,@hv,@pd;
        END;
        CLOSE items;
        DEALLOCATE items;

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
