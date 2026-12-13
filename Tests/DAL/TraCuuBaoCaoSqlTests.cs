using AirlineBooking.Common.DTOs;
using AirlineBooking.DAL.BaoCao;
using AirlineBooking.DAL.TraCuu;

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
}
