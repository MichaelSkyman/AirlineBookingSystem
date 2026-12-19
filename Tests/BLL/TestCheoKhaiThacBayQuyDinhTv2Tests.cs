using AirlineBooking.BLL.HeThong;
using AirlineBooking.BLL.KhaiThacBay;
using AirlineBooking.BLL.QuyDinh;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.HeThong;
using AirlineBooking.Common.Loi;
using AirlineBooking.DAL.Data;
using AirlineBooking.DAL.HeThong;
using AirlineBooking.DAL.KhaiThacBay;
using AirlineBooking.DAL.QuyDinh;
using AirlineBooking.DAL.TraCuu;
using AirlineBooking.Tests.DAL;

namespace AirlineBooking.Tests.BLL;

/// <summary>TV2 Phase 3: Test chéo chức năng 4.1 (Nhận lịch bay) và 4.6 (Thay đổi quy định) của TV3.</summary>
public sealed class TestCheoKhaiThacBayQuyDinhTv2Tests(GiaoDichSqlFixture db) : IClassFixture<GiaoDichSqlFixture>
{
    private static (ChuyenBayService Cb, QuyDinhService Qd, TraCuuRepository Tc) TaoDichVu(
        IDbSession phien,
        int maNguoiDung,
        string vaiTro)
    {
        var auth = new AuthGia
        {
            MaNguoiDung = maNguoiDung,
            TenDangNhap = "tv2_test_cheo",
            HoTen = "TV2 Test Chéo",
            VaiTro = vaiTro,
        };
        var dongHo = new DongHoGia { BayGio = new DateTime(2030, 1, 1, 8, 0, 0) };
        var nhatKy = new NhatKyService(new NhatKyRepository(phien), auth, dongHo);

        var cbService = new ChuyenBayService(
            phien,
            new ChuyenBayRepository(phien),
            new ThamSoRepository(phien),
            auth,
            dongHo,
            nhatKy);

        var qdService = new QuyDinhService(
            phien,
            new QuyDinhRepository(phien),
            auth,
            nhatKy);

        var tcRepo = new TraCuuRepository(phien);
        return (cbService, qdService, tcRepo);
    }

    private static async Task<int> LayMaNguoiDungAsync(IDbSession phien)
    {
        await using var cmd = await phien.CreateCommandAsync("SELECT TOP 1 MaNguoiDung FROM NGUOIDUNG;");
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    [DbFact]
    public async Task ChuyenBay41_TaoSuaXoaMem_HienThiVaAnTrenTraCuu44()
    {
        await using var phien = db.TaoPhien();
        var maNguoiDung = await LayMaNguoiDungAsync(phien);
        var (cbService, _, tcRepo) = TaoDichVu(phien, maNguoiDung, VaiTro.NhanVienDieuHanh);

        var maCb = "TC41A";
        var ngayKhoiHanh = new DateTime(2033, 4, 10, 9, 0, 0);

        await cbService.TaoAsync(new YeuCauLuuChuyenBayDto(
            maCb,
            "TVD",
            "TVA",
            ngayKhoiHanh,
            120,
            2_000_000m,
            [new("HV1", 15), new("HV2", 35)],
            []));

        var ketQuaTraCuu = await tcRepo.TraCuuChuyenBayAsync(new DieuKienTraCuuChuyenBay(
            MaSanBayDi: "TVD",
            MaSanBayDen: "TVA",
            TuNgay: new DateTime(2033, 4, 1),
            DenNgay: new DateTime(2033, 4, 30)));

        var dong = Assert.Single(ketQuaTraCuu.DanhSach, x => x.MaChuyenBay == maCb);
        Assert.Equal(50, dong.TongSoGhe);
        Assert.Equal(50, dong.SoGheTrong);

        await cbService.SuaAsync(maCb, new(maCb, "TVD", "TVA", ngayKhoiHanh.AddHours(1), 90,
            2_500_000m, [new("HV1", 10), new("HV2", 20)], []));
        var sauSua = await tcRepo.TraCuuChuyenBayAsync(new DieuKienTraCuuChuyenBay(
            MaSanBayDi: "TVD", MaSanBayDen: "TVA",
            TuNgay: new DateTime(2033, 4, 1), DenNgay: new DateTime(2033, 4, 30)));
        var dongSauSua = Assert.Single(sauSua.DanhSach, x => x.MaChuyenBay == maCb);
        Assert.Equal(30, dongSauSua.SoGheTrong);
        Assert.Equal(ngayKhoiHanh.AddHours(1), dongSauSua.NgayGioKhoiHanh);

        // Xóa mềm chuyến bay -> phải ẩn khỏi màn hình Tra cứu 4.4.
        await cbService.XoaAsync(maCb);

        var sauKhiXoa = await tcRepo.TraCuuChuyenBayAsync(new DieuKienTraCuuChuyenBay(
            MaSanBayDi: "TVD",
            MaSanBayDen: "TVA",
            TuNgay: new DateTime(2033, 4, 1),
            DenNgay: new DateTime(2033, 4, 30)));

        Assert.DoesNotContain(sauKhiXoa.DanhSach, x => x.MaChuyenBay == maCb);
    }

    [DbFact]
    public async Task ChuyenBay41_ViPhamThoiGianBayToiThieu_BiChan400()
    {
        await using var phien = db.TaoPhien();
        var maNguoiDung = await LayMaNguoiDungAsync(phien);
        var (cbService, _, _) = TaoDichVu(phien, maNguoiDung, VaiTro.NhanVienDieuHanh);

        var loi = await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() =>
            cbService.TaoAsync(new YeuCauLuuChuyenBayDto(
                "TC41B",
                "TVD",
                "TVA",
                new DateTime(2033, 4, 11, 9, 0, 0),
                15, // < ThoiGianBayToiThieu mặc định (30 phút)
                1_500_000m,
                [new("HV1", 10)],
                [])));

        Assert.Equal("BR-1.4", loi.MaQuyDinh);
        Assert.Equal(400, loi.MaHttp);
    }

    [DbFact]
    public async Task QuyDinh46_RowVersionCuBiXungDot409_VaKhongHoiToChuyenDaTao()
    {
        await using var phien = db.TaoPhien();
        var maNguoiDung = await LayMaNguoiDungAsync(phien);
        var (cbService, qdService, _) = TaoDichVu(phien, maNguoiDung, VaiTro.QuanLy);
        await using (var danhMuc = await phien.CreateCommandAsync("""
            INSERT INTO SANBAY (MaSanBay, TenSanBay, ThanhPho) VALUES
                ('TVC', N'Sân bay C', N'C'), ('TVE', N'Sân bay E', N'E');
            """))
            await danhMuc.ExecuteNonQueryAsync();

        // Tạo chuyến bay với thời gian bay 45 phút (hợp lệ với ThoiGianBayToiThieu = 30).
        var maCb = "TC46A";
        await cbService.TaoAsync(new YeuCauLuuChuyenBayDto(
            maCb,
            "TVD",
            "TVA",
            new DateTime(2033, 5, 20, 10, 0, 0),
            45,
            1_200_000m,
            [new("HV2", 20)],
            []));

        var bang = await qdService.LayBangQuyDinhAsync();
        var tsBayMin = bang.ThamSo.Single(x => x.TenThamSo == TenThamSo.ThoiGianBayToiThieu);

        // Tăng ThoiGianBayToiThieu lên 60 phút, sau test khôi phục lại giá trị gốc để không ảnh hưởng test khác dùng chung fixture.
        await qdService.CapNhatThamSoAsync(bang.ThamSo.Select(x => new ThayDoiThamSoDto(
            x.TenThamSo, x.TenThamSo == tsBayMin.TenThamSo ? 60 : x.GiaTri, x.RowVersion)).ToList());
        try
        {
            // Chuyến bay đã tạo trước đó (45 phút) vẫn tồn tại bình thường (không hồi tố).
            var chiTietCu = await cbService.LayChiTietAsync(maCb);
            Assert.Equal(45, chiTietCu.ChuyenBay.ThoiGianBay);

            // Dùng lại RowVersion cũ để cập nhật lần nữa -> phải báo 409 XungDotException.
            var xungDot = await Assert.ThrowsAsync<XungDotException>(() =>
                qdService.CapNhatThamSoAsync(bang.ThamSo.Select(x => new ThayDoiThamSoDto(
                    x.TenThamSo, x.TenThamSo == tsBayMin.TenThamSo ? 50 : x.GiaTri, x.RowVersion)).ToList()));
            Assert.Equal(409, xungDot.MaHttp);
            Assert.Equal("BR-6.6", xungDot.MaQuyDinh);

            // Chuyến bay mới tạo 45 phút sau khi đổi quy định -> bị chặn BR-1.2.
            await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() =>
                cbService.TaoAsync(new YeuCauLuuChuyenBayDto(
                    "TC46B",
                    "TVD",
                    "TVA",
                    new DateTime(2033, 5, 21, 10, 0, 0),
                    45,
                    1_200_000m,
                    [new("HV2", 20)],
                    [])));
        }
        finally
        {
            var bangSau = await qdService.LayBangQuyDinhAsync();
            await qdService.CapNhatThamSoAsync(bangSau.ThamSo.Select(x => new ThayDoiThamSoDto(
                x.TenThamSo, bang.ThamSo.Single(goc => goc.TenThamSo == x.TenThamSo).GiaTri, x.RowVersion)).ToList());
        }
    }

    [DbFact]
    public async Task QuyDinh46_NhanVienBanVeKhongCoQuyen_BiChan403()
    {
        await using var phien = db.TaoPhien();
        var maNguoiDung = await LayMaNguoiDungAsync(phien);
        var (_, qdService, _) = TaoDichVu(phien, maNguoiDung, VaiTro.NhanVienBanVe);

        await Assert.ThrowsAsync<KhongDuQuyenException>(() => qdService.LayBangQuyDinhAsync());
    }
}
