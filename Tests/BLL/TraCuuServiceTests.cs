using AirlineBooking.BLL.TraCuu;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.HangSo;
using AirlineBooking.Common.Loi;
using AirlineBooking.Common.ThoiGian;
using AirlineBooking.DAL.TraCuu;

namespace AirlineBooking.Tests.BLL;

public class TraCuuServiceTests
{
    private sealed class DongHoGia(DateOnly homNay) : IDongHo
    {
        public DateTime BayGio => homNay.ToDateTime(new TimeOnly(9, 0));
        public DateOnly HomNay => homNay;
    }

    private sealed class TraCuuRepositoryGia : ITraCuuRepository
    {
        public Task<int> LaySoNgayDatVeTruocAsync(CancellationToken ct = default) => Task.FromResult(3);

        public Task<ChiTietTraCuuDto?> LayChiTietAsync(string maChuyenBay, CancellationToken ct = default) =>
            Task.FromResult<ChiTietTraCuuDto?>(null);

        public DieuKienTraCuuChuyenBay? DieuKienNhanDuoc { get; private set; }

        public Task<IReadOnlyList<SanBayDto>> LayDanhSachSanBayHoatDongAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<SanBayDto>>([]);

        public Task<IReadOnlyList<HangVeDto>> LayDanhSachHangVeHoatDongAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<HangVeDto>>([]);

        public Task<KetQuaPhanTrang<KetQuaTraCuuChuyenBay>> TraCuuChuyenBayAsync(
            DieuKienTraCuuChuyenBay dieuKien,
            CancellationToken ct = default)
        {
            DieuKienNhanDuoc = dieuKien;
            return Task.FromResult(new KetQuaPhanTrang<KetQuaTraCuuChuyenBay>([], 0, dieuKien.Trang, dieuKien.KichThuocTrang));
        }
    }

    [Fact]
    public async Task KhongChonNgay_MacDinh30NgayVa20DongMoiTrang()
    {
        var repo = new TraCuuRepositoryGia();
        var service = new TraCuuService(repo, new DongHoGia(new DateOnly(2026, 12, 5)));

        await service.TraCuuChuyenBayAsync(new DieuKienTraCuuChuyenBay(
            MaSanBayDi: " sgn ",
            MaSanBayDen: " han ",
            Trang: 0,
            KichThuocTrang: 0));

        Assert.NotNull(repo.DieuKienNhanDuoc);
        Assert.Equal("SGN", repo.DieuKienNhanDuoc!.MaSanBayDi);
        Assert.Equal("HAN", repo.DieuKienNhanDuoc.MaSanBayDen);
        Assert.Equal(new DateTime(2026, 12, 5), repo.DieuKienNhanDuoc.TuNgay);
        Assert.Equal(new DateTime(2027, 1, 4), repo.DieuKienNhanDuoc.DenNgay);
        Assert.Equal(1, repo.DieuKienNhanDuoc.Trang);
        Assert.Equal(HangSoChung.TraCuu.SoDongMoiTrang, repo.DieuKienNhanDuoc.KichThuocTrang);
    }

    [Fact]
    public async Task SanBayDiTrungDen_NemDuLieuKhongHopLe()
    {
        var service = new TraCuuService(new TraCuuRepositoryGia(), new DongHoGia(new DateOnly(2026, 12, 5)));

        var loi = await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() =>
            service.TraCuuChuyenBayAsync(new DieuKienTraCuuChuyenBay(MaSanBayDi: "SGN", MaSanBayDen: "sgn")));

        Assert.Equal("BR-4.2", loi.MaQuyDinh);
    }

    [Fact]
    public async Task TuNgayLonHonDenNgay_NemDuLieuKhongHopLe()
    {
        var service = new TraCuuService(new TraCuuRepositoryGia(), new DongHoGia(new DateOnly(2026, 12, 5)));

        await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() =>
            service.TraCuuChuyenBayAsync(new DieuKienTraCuuChuyenBay(
                TuNgay: new DateTime(2026, 12, 10),
                DenNgay: new DateTime(2026, 12, 5))));
    }

    [Fact]
    public async Task ChiChonTuNgay_BoSungDenNgaySau30Ngay()
    {
        var repo = new TraCuuRepositoryGia();
        var service = new TraCuuService(repo, new DongHoGia(new DateOnly(2026, 12, 5)));
        var tuNgay = new DateTime(2026, 12, 20, 14, 30, 0);

        await service.TraCuuChuyenBayAsync(new DieuKienTraCuuChuyenBay(
            TuNgay: tuNgay,
            MaHangVe: " hv1 "));

        Assert.NotNull(repo.DieuKienNhanDuoc);
        Assert.Equal(new DateTime(2026, 12, 20), repo.DieuKienNhanDuoc!.TuNgay);
        Assert.Equal(new DateTime(2027, 1, 19), repo.DieuKienNhanDuoc.DenNgay);
        Assert.Equal("HV1", repo.DieuKienNhanDuoc.MaHangVe);
    }

    [Theory]
    [InlineData(2027, 1, 5, 2026, 12, 6)]
    [InlineData(2024, 3, 15, 2024, 2, 14)]
    [InlineData(1, 1, 10, 1, 1, 1)]
    [InlineData(9999, 12, 30, 9999, 11, 30)]
    public async Task ChiChonDenNgay_BoSungTuNgayTruoc30NgayTrongMienDateTime(
        int nam, int thang, int ngay, int namDau, int thangDau, int ngayDau)
    {
        var repo = new TraCuuRepositoryGia();
        var service = new TraCuuService(repo, new DongHoGia(new(2026, 12, 5)));
        var denNgay = new DateTime(nam, thang, ngay, 14, 30, 0);

        await service.TraCuuChuyenBayAsync(new(DenNgay: denNgay));

        Assert.Equal(new DateTime(namDau, thangDau, ngayDau), repo.DieuKienNhanDuoc!.TuNgay);
        Assert.Equal(denNgay.Date, repo.DieuKienNhanDuoc.DenNgay);
    }

    [Theory]
    [InlineData(2024, 2, 15, 2024, 3, 16)]
    [InlineData(9999, 12, 20, 9999, 12, 30)]
    public async Task ChiChonTuNgay_BoSungDenNgayTrongMienDateTime(
        int nam, int thang, int ngay, int namCuoi, int thangCuoi, int ngayCuoi)
    {
        var repo = new TraCuuRepositoryGia();
        var service = new TraCuuService(repo, new DongHoGia(new(2026, 12, 5)));

        await service.TraCuuChuyenBayAsync(new(TuNgay: new(nam, thang, ngay)));

        Assert.Equal(new DateTime(nam, thang, ngay), repo.DieuKienNhanDuoc!.TuNgay);
        Assert.Equal(new DateTime(namCuoi, thangCuoi, ngayCuoi), repo.DieuKienNhanDuoc.DenNgay);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task NgayCuoiDateTime_BaoLoiNghiepVuTruocKhiTruyVan(bool chiTuNgay)
    {
        var repo = new TraCuuRepositoryGia();
        var service = new TraCuuService(repo, new DongHoGia(new(2026, 12, 5)));
        var dieuKien = chiTuNgay ? new DieuKienTraCuuChuyenBay(TuNgay: DateTime.MaxValue)
            : new DieuKienTraCuuChuyenBay(DenNgay: DateTime.MaxValue);

        var loi = await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => service.TraCuuChuyenBayAsync(dieuKien));

        Assert.Equal("BR-4.2", loi.MaQuyDinh);
        Assert.Equal(chiTuNgay ? "TuNgay" : "DenNgay", loi.TenTruong);
        Assert.Null(repo.DieuKienNhanDuoc);
    }

    [Fact]
    public async Task KhoangHopLeTrongNam9999_KhongTranSoKhiKiemTraMotNam()
    {
        var repo = new TraCuuRepositoryGia();
        var service = new TraCuuService(repo, new DongHoGia(new(2026, 12, 5)));

        await service.TraCuuChuyenBayAsync(new(TuNgay: new(9999, 1, 1), DenNgay: new(9999, 12, 30)));

        Assert.Equal(new DateTime(9999, 12, 30), repo.DieuKienNhanDuoc!.DenNgay);
    }

    [Fact]
    public async Task LayBoLocAsync_TraSanBayVaHangVeTuRepository()
    {
        var service = new TraCuuService(new TraCuuRepositoryGia(), new DongHoGia(new DateOnly(2026, 12, 5)));

        var boLoc = await service.LayBoLocAsync();

        Assert.Empty(boLoc.SanBays);
        Assert.Empty(boLoc.HangVes);
    }

    [Fact]
    public async Task DieuKienNull_NemArgumentNullException()
    {
        var service = new TraCuuService(new TraCuuRepositoryGia(), new DongHoGia(new DateOnly(2026, 12, 5)));

        await Assert.ThrowsAsync<ArgumentNullException>(() => service.TraCuuChuyenBayAsync(null!));
    }

    [Fact]
    public async Task KhoangHonMotNam_BaoLoiTruocKhiTruyVan_KhoangDungMotNamHopLe()
    {
        var repo = new TraCuuRepositoryGia();
        var service = new TraCuuService(repo, new DongHoGia(new(2026, 12, 16)));
        var loi = await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => service.TraCuuChuyenBayAsync(
            new(TuNgay: new(2024, 2, 29), DenNgay: new(2025, 3, 1))));
        Assert.Equal("BR-4.2", loi.MaQuyDinh);
        Assert.Null(repo.DieuKienNhanDuoc);
        await service.TraCuuChuyenBayAsync(new(TuNgay: new(2024, 2, 29), DenNgay: new(2025, 2, 28)));
        Assert.NotNull(repo.DieuKienNhanDuoc);
    }

    [Fact]
    public async Task ChuanHoaMaVaCoGhe_MacDinhChiChuyenChuaKhoiHanh()
    {
        var repo = new TraCuuRepositoryGia();
        var service = new TraCuuService(repo, new DongHoGia(new(2026, 12, 16)));
        await service.TraCuuChuyenBayAsync(new(MaChuyenBay: " vn123 ", ChiConGhe: true, KichThuocTrang: 1000));
        Assert.Equal("VN123", repo.DieuKienNhanDuoc!.MaChuyenBay);
        Assert.True(repo.DieuKienNhanDuoc.ChiConGhe);
        Assert.Equal(new DateTime(2026, 12, 16, 9, 0, 0), repo.DieuKienNhanDuoc.KhoiHanhSau);
        Assert.Equal(20, repo.DieuKienNhanDuoc.KichThuocTrang);
        await service.TraCuuChuyenBayAsync(new(BaoGomDaKhoiHanh: true));
        Assert.Null(repo.DieuKienNhanDuoc!.KhoiHanhSau);
    }

    [Theory]
    [InlineData("")]
    [InlineData("A")]
    [InlineData("BAD'CODE")]
    public async Task ChiTiet_MaSaiBiChan(string ma)
    {
        var service = new TraCuuService(new TraCuuRepositoryGia(), new DongHoGia(new(2026, 12, 16)));
        await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => service.LayChiTietAsync(ma));
    }

    [Fact]
    public async Task ChiTiet_KhongTonTaiTra404()
    {
        var service = new TraCuuService(new TraCuuRepositoryGia(), new DongHoGia(new(2026, 12, 16)));
        Assert.Equal(404, (await Assert.ThrowsAsync<KhongTimThayException>(() => service.LayChiTietAsync("VN123"))).MaHttp);
    }

    [Theory]
    [InlineData("MaSanBayDi", "ABCDEFGHIJK")]
    [InlineData("MaSanBayDen", "ABCDEFGHIJK")]
    [InlineData("MaHangVe", "ZYXWVUTSRQX")]
    [InlineData("MaChuyenBay", "ABCDEFGHIJK")]
    [InlineData("MaSanBayDi", "AB")]
    [InlineData("MaSanBayDen", "AB")]
    [InlineData("MaHangVe", "A")]
    [InlineData("MaChuyenBay", "AB")]
    [InlineData("MaSanBayDi", "SG-")]
    [InlineData("MaSanBayDen", "HÀN")]
    [InlineData("MaHangVe", "HV_")]
    [InlineData("MaChuyenBay", "VN.1")]
    public async Task MaBoLocNgoaiMienSchema_BaoLoiTruocKhiTruyVan(string truong, string ma)
    {
        var repo = new TraCuuRepositoryGia();
        var service = new TraCuuService(repo, new DongHoGia(new(2026, 12, 16)));
        var loc = truong switch
        {
            "MaSanBayDi" => new DieuKienTraCuuChuyenBay(MaSanBayDi: ma),
            "MaSanBayDen" => new DieuKienTraCuuChuyenBay(MaSanBayDen: ma),
            "MaHangVe" => new DieuKienTraCuuChuyenBay(MaHangVe: ma),
            _ => new DieuKienTraCuuChuyenBay(MaChuyenBay: ma),
        };
        var loi = await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => service.TraCuuChuyenBayAsync(loc));
        Assert.Equal("BR-4.2", loi.MaQuyDinh);
        Assert.Equal(truong, loi.TenTruong);
        Assert.Null(repo.DieuKienNhanDuoc);
    }

    [Fact]
    public async Task MaBoLocDu10KyTu_DuocChuanHoaVaGiuNguyenKhongCat()
    {
        var repo = new TraCuuRepositoryGia();
        var service = new TraCuuService(repo, new DongHoGia(new(2026, 12, 16)));
        await service.TraCuuChuyenBayAsync(new(MaSanBayDi: " abcdefghij ", MaSanBayDen: " klmnopqrst ",
            MaHangVe: " zyxwvutsrq ", MaChuyenBay: " vn12345678 "));
        Assert.Equal("ABCDEFGHIJ", repo.DieuKienNhanDuoc!.MaSanBayDi);
        Assert.Equal("KLMNOPQRST", repo.DieuKienNhanDuoc.MaSanBayDen);
        Assert.Equal("ZYXWVUTSRQ", repo.DieuKienNhanDuoc.MaHangVe);
        Assert.Equal("VN12345678", repo.DieuKienNhanDuoc.MaChuyenBay);
    }
}
