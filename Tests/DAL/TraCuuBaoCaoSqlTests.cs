using AirlineBooking.Common.DTOs;
using AirlineBooking.DAL.BaoCao;
using AirlineBooking.DAL.TraCuu;
using AirlineBooking.BLL.BaoCao;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Tests.BLL;

namespace AirlineBooking.Tests.DAL;

public sealed class TraCuuBaoCaoSqlTests(GiaoDichSqlFixture db) : IClassFixture<GiaoDichSqlFixture>
{
    [DbFact]
    public async Task TraCuuRepository_LocAndVaTinhGheTrong3NFChinhXac()
    {
        await using var phien = db.TaoPhien();
        await phien.BeginTransactionAsync();

        await using (var cmd = await phien.CreateCommandAsync(
            """
            DECLARE @nd INT = (SELECT TOP 1 MaNguoiDung FROM NGUOIDUNG);
            INSERT INTO CHUYENBAY (MaChuyenBay, MaSanBayDi, MaSanBayDen, NgayGioKhoiHanh, ThoiGianBay, DonGia, DaXoa)
            VALUES
                ('TC001', 'TVD', 'TVA', '2031-05-10T08:00:00', 90, 1500000, 0),
                ('TC002', 'TVD', 'TVA', '2031-05-15T10:00:00', 90, 1500000, 1);

            INSERT INTO CT_HANGVE_CHUYENBAY (MaChuyenBay, MaHangVe, SoGhe)
            VALUES ('TC001', 'HV1', 10), ('TC001', 'HV2', 20);

            INSERT INTO VE (MaVe, MaChuyenBay, MaHangVe, HoTenHanhKhach, CMND, DienThoai, GiaTien, MaNguoiDung)
            VALUES ('VE2031051000001', 'TC001', 'HV1', N'Khách A', '012345678', '0900000001', 1575000, @nd);

            -- TrangThai = 1 giữ ghế; TrangThai = 3 (đã hủy) không trừ ghế trống.
            INSERT INTO PHIEUDATCHO (MaPhieuDat, MaChuyenBay, MaHangVe, HoTenHanhKhach, CMND, DienThoai, GiaTien, TrangThai, MaNguoiDung)
            VALUES
                ('PD2031051000001', 'TC001', 'HV1', N'Khách B', '012345679', '0900000002', 1575000, 1, @nd),
                ('PD2031051000002', 'TC001', 'HV1', N'Khách C', '012345670', '0900000003', 1575000, 3, @nd);
            """))
        {
            await cmd.ExecuteNonQueryAsync();
        }

        var repo = new TraCuuRepository(phien);

        var ketQua = await repo.TraCuuChuyenBayAsync(new DieuKienTraCuuChuyenBay(
            MaSanBayDi: "TVD",
            MaSanBayDen: "TVA",
            TuNgay: new DateTime(2031, 5, 1),
            DenNgay: new DateTime(2031, 5, 31),
            MaHangVe: "HV1",
            Trang: 1,
            KichThuocTrang: 20));

        Assert.Equal(1, ketQua.TongSoDong);
        var dong = Assert.Single(ketQua.DanhSach);
        Assert.Equal("TC001", dong.MaChuyenBay);
        Assert.Equal(10, dong.TongSoGhe);
        Assert.Equal(1, dong.SoGheDaBan);
        Assert.Equal(1, dong.SoGheDangDat);
        Assert.Equal(8, dong.SoGheTrong);

        // Trang rỗng vẫn phải giữ nguyên TongSoDong = 1.
        var trangRong = await repo.TraCuuChuyenBayAsync(new DieuKienTraCuuChuyenBay(
            MaSanBayDi: "TVD",
            MaSanBayDen: "TVA",
            TuNgay: new DateTime(2031, 5, 1),
            DenNgay: new DateTime(2031, 5, 31),
            MaHangVe: "HV1",
            Trang: 2,
            KichThuocTrang: 20));

        Assert.Empty(trangRong.DanhSach);
        Assert.Equal(1, trangRong.TongSoDong);

        var chiTiet = await repo.LayChiTietAsync("TC001");
        Assert.NotNull(chiTiet);
        Assert.Equal(30, chiTiet.ChuyenBay.TongSoGhe);
        Assert.Equal(28, chiTiet.ChuyenBay.SoGheTrong);
        Assert.Equal(8, chiTiet.HangVes.Single(x => x.MaHangVe == "HV1").SoGheTrong);
        Assert.Equal(1_575_000m, chiTiet.HangVes.Single(x => x.MaHangVe == "HV1").GiaVe);
        Assert.Null(await repo.LayChiTietAsync("TC002"));

        await phien.RollbackAsync();
    }

    [DbFact]
    public async Task BaoCaoRepository_LeftJoinVeGomCaChuyenKhongCoVe()
    {
        await using var phien = db.TaoPhien();
        await phien.BeginTransactionAsync();

        await using (var cmd = await phien.CreateCommandAsync(
            """
            DECLARE @nd INT = (SELECT TOP 1 MaNguoiDung FROM NGUOIDUNG);
            INSERT INTO CHUYENBAY (MaChuyenBay, MaSanBayDi, MaSanBayDen, NgayGioKhoiHanh, ThoiGianBay, DonGia, DaXoa)
            VALUES
                ('BC001', 'TVD', 'TVA', '2031-06-10T08:00:00', 90, 1000000, 0),
                ('BC002', 'TVD', 'TVA', '2031-06-11T08:00:00', 90, 1000000, 0),
                ('BC003', 'TVD', 'TVA', '2031-06-12T08:00:00', 90, 1000000, 1);

            INSERT INTO CT_HANGVE_CHUYENBAY (MaChuyenBay, MaHangVe, SoGhe)
            VALUES ('BC001', 'HV1', 10);

            INSERT INTO VE (MaVe, MaChuyenBay, MaHangVe, HoTenHanhKhach, CMND, DienThoai, GiaTien, MaNguoiDung)
            VALUES ('VE2031061000001', 'BC001', 'HV1', N'Khách A', '012345678', '0900000001', 1050000, @nd);
            """))
        {
            await cmd.ExecuteNonQueryAsync();
        }

        var repo = new BaoCaoRepository(phien);

        var baoCaoThang = await repo.LayBaoCaoThangAsync(6, 2031);
        Assert.Equal(2, baoCaoThang.Count);
        Assert.Equal("BC001", baoCaoThang[0].MaChuyenBay);
        Assert.Equal(1, baoCaoThang[0].SoVe);
        Assert.Equal(1050000m, baoCaoThang[0].DoanhThu);
        Assert.Equal("BC002", baoCaoThang[1].MaChuyenBay);
        Assert.Equal(0, baoCaoThang[1].SoVe);
        Assert.Equal(0m, baoCaoThang[1].DoanhThu);

        var baoCaoNam = await repo.LayBaoCaoNamAsync(2031);
        var thang6 = Assert.Single(baoCaoNam);
        Assert.Equal(6, thang6.Thang);
        Assert.Equal(2, thang6.SoChuyenBay);
        Assert.Equal(1050000m, thang6.DoanhThu);

        await phien.RollbackAsync();
    }

    [DbFact]
    public async Task BaoCao_DoiChieuDu12Thang_TheoNgayKhoiHanhVaGiaLuuTrenVe()
    {
        await using var phien = db.TaoPhien();
        await phien.BeginTransactionAsync();
        await using (var cmd = await phien.CreateCommandAsync("""
            DECLARE @nd INT = (SELECT TOP 1 MaNguoiDung FROM NGUOIDUNG);
            INSERT INTO CHUYENBAY (MaChuyenBay, MaSanBayDi, MaSanBayDen, NgayGioKhoiHanh, ThoiGianBay, DonGia, DaXoa)
            VALUES ('RPRE', 'TVD', 'TVA', '2030-12-31T23:59:59', 90, 9000000, 0),
                   ('RJAN', 'TVD', 'TVA', '2031-01-01T00:00:00', 90, 9000000, 0),
                   ('RJANEND', 'TVD', 'TVA', '2031-01-31T23:59:59', 90, 9000000, 0),
                   ('RFEB', 'TVD', 'TVA', '2031-02-01T00:00:00', 90, 9000000, 0),
                   ('RZERO', 'TVD', 'TVA', '2031-06-01T00:00:00', 90, 9000000, 0),
                   ('RDEL', 'TVD', 'TVA', '2031-06-02T00:00:00', 90, 9000000, 1),
                   ('RDEC', 'TVD', 'TVA', '2031-12-31T23:59:59', 90, 9000000, 0),
                   ('RNEXT', 'TVD', 'TVA', '2032-01-01T00:00:00', 90, 9000000, 0);
            INSERT INTO CT_HANGVE_CHUYENBAY (MaChuyenBay, MaHangVe, SoGhe)
            SELECT MaChuyenBay, 'HV1', 10 FROM CHUYENBAY WHERE MaChuyenBay LIKE 'R%';
            INSERT INTO PHIEUDATCHO (MaPhieuDat, MaChuyenBay, MaHangVe, HoTenHanhKhach, CMND, DienThoai, GiaTien, TrangThai, MaNguoiDung)
            VALUES ('PD2031010100001', 'RJAN', 'HV1', N'Đã xuất', '012345678', '0900000001', 2000000, 2, @nd),
                   ('PD2031010100002', 'RJAN', 'HV1', N'Giữ chỗ', '012345679', '0900000002', 7000000, 1, @nd),
                   ('PD2031010100003', 'RJAN', 'HV1', N'Đã hủy', '012345670', '0900000003', 8000000, 3, @nd);
            INSERT INTO VE (MaVe, MaChuyenBay, MaHangVe, MaPhieuDat, HoTenHanhKhach, CMND, DienThoai, GiaTien, NgayBan, MaNguoiDung)
            VALUES ('VE2031010100001', 'RJAN', 'HV1', NULL, N'Trực tiếp', '012345678', '0900000001', 1000000, '2030-12-01', @nd),
                   ('VE2031010100002', 'RJAN', 'HV1', 'PD2031010100001', N'Từ phiếu', '012345679', '0900000002', 2000000, '2030-12-02', @nd),
                   ('VE2031013100001', 'RJANEND', 'HV1', NULL, N'Cuối tháng', '012345678', '0900000001', 3000000, '2030-12-03', @nd),
                   ('VE2031020100001', 'RFEB', 'HV1', NULL, N'Đầu tháng', '012345678', '0900000001', 4000000, '2030-12-04', @nd),
                   ('VE2031123100001', 'RDEC', 'HV1', NULL, N'Cuối năm', '012345678', '0900000001', 5000000, '2030-12-05', @nd),
                   ('VE2030123100001', 'RPRE', 'HV1', NULL, N'Năm trước', '012345678', '0900000001', 9000000, '2030-12-01', @nd),
                   ('VE2032010100001', 'RNEXT', 'HV1', NULL, N'Năm sau', '012345678', '0900000001', 9000000, '2030-12-01', @nd);
            """))
            await cmd.ExecuteNonQueryAsync();

        var service = new BaoCaoService(new BaoCaoRepository(phien),
            new DongHoGia { BayGio = new(2032, 1, 2) }, new AuthGia { MaNguoiDung = 1, VaiTro = VaiTro.QuanLy });
        var nam = await service.LapBaoCaoNamAsync(2031);
        Assert.Equal(12, nam.DanhSach.Count);
        Assert.Equal(5, nam.TongSoChuyenBay);
        Assert.Equal(15_000_000m, nam.TongDoanhThu);
        Assert.Equal(100m, nam.TongTiLe);
        foreach (var dong in nam.DanhSach)
        {
            var thang = await service.LapBaoCaoThangAsync(dong.Thang, 2031);
            Assert.Equal(thang.TongDoanhThu, dong.DoanhThu);
            Assert.Equal(thang.DanhSach.Count, dong.SoChuyenBay);
        }
        var thang1 = await service.LapBaoCaoThangAsync(1, 2031);
        Assert.Equal(3, thang1.TongSoVe);
        Assert.Equal(6_000_000m, thang1.TongDoanhThu);
        Assert.Equal(0m, nam.DanhSach[5].DoanhThu);
        await phien.RollbackAsync();
    }

    [DbFact]
    public async Task TraCuu_MaConGheKhoiHanhVaPhanTrang_LocTruocKhiDem()
    {
        await using var phien = db.TaoPhien();
        await phien.BeginTransactionAsync();
        await using (var cmd = await phien.CreateCommandAsync("""
            INSERT INTO CHUYENBAY (MaChuyenBay, MaSanBayDi, MaSanBayDen, NgayGioKhoiHanh, ThoiGianBay, DonGia)
            SELECT 'PAGE' + RIGHT('00' + CAST(n AS VARCHAR(2)), 2), 'TVD', 'TVA', '2034-01-10T09:00:00', 90, 1000000
            FROM (SELECT TOP (25) ROW_NUMBER() OVER (ORDER BY object_id) n FROM sys.objects) x;
            INSERT INTO CT_HANGVE_CHUYENBAY (MaChuyenBay, MaHangVe, SoGhe)
            SELECT MaChuyenBay, 'HV1', CASE WHEN MaChuyenBay = 'PAGE01' THEN 0 ELSE 10 END
            FROM CHUYENBAY WHERE MaChuyenBay LIKE 'PAGE%';
            """))
            await cmd.ExecuteNonQueryAsync();
        var repo = new TraCuuRepository(phien);
        var loc = new DieuKienTraCuuChuyenBay(TuNgay: new(2034, 1, 1), DenNgay: new(2034, 1, 31), ChiConGhe: true);
        var p1 = await repo.TraCuuChuyenBayAsync(loc);
        var p2 = await repo.TraCuuChuyenBayAsync(loc with { Trang = 2 });
        Assert.Equal(24, p1.TongSoDong);
        Assert.Equal(20, p1.DanhSach.Count);
        Assert.Equal(4, p2.DanhSach.Count);
        Assert.Equal("PAGE02", p1.DanhSach[0].MaChuyenBay);
        Assert.Empty(p1.DanhSach.Select(x => x.MaChuyenBay).Intersect(p2.DanhSach.Select(x => x.MaChuyenBay)));
        var ma = await repo.TraCuuChuyenBayAsync(loc with { MaChuyenBay = "PAGE25" });
        Assert.Equal("PAGE25", Assert.Single(ma.DanhSach).MaChuyenBay);
        Assert.Empty((await repo.TraCuuChuyenBayAsync(loc with { KhoiHanhSau = new(2034, 1, 10, 9, 0, 0) })).DanhSach);
        Assert.Empty((await repo.TraCuuChuyenBayAsync(loc with { Trang = int.MaxValue })).DanhSach);
        await phien.RollbackAsync();
    }

    [DbFact]
    public async Task TraCuu_Qua10Giay_DungVaHuongDanThuHepDieuKien()
    {
        await using var khoa = db.TaoPhien();
        await khoa.BeginTransactionAsync();
        await using (var cmd = await khoa.CreateCommandAsync("SELECT TOP 1 MaChuyenBay FROM CHUYENBAY WITH (TABLOCKX, HOLDLOCK);"))
            await cmd.ExecuteScalarAsync();
        await using var doc = db.TaoPhien();
        var loi = await Assert.ThrowsAsync<AirlineBooking.Common.Loi.DuLieuKhongHopLeException>(() =>
            new TraCuuRepository(doc).TraCuuChuyenBayAsync(new()));
        Assert.Equal("BR-4.5", loi.MaQuyDinh);
        Assert.Contains("thu hẹp", loi.Message);
        await khoa.RollbackAsync();
    }
}
