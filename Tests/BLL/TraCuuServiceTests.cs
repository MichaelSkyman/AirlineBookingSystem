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

        Assert.Equal("BR-1.1", loi.MaQuyDinh);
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
    public async Task ChiChonTuNgay_KhongGhiDeDenNgay30Ngay()
    {
        var repo = new TraCuuRepositoryGia();
        var service = new TraCuuService(repo, new DongHoGia(new DateOnly(2026, 12, 5)));
        var tuNgay = new DateTime(2026, 12, 20, 14, 30, 0);

        await service.TraCuuChuyenBayAsync(new DieuKienTraCuuChuyenBay(
            TuNgay: tuNgay,
            MaHangVe: " hv1 "));

        Assert.NotNull(repo.DieuKienNhanDuoc);
        Assert.Equal(new DateTime(2026, 12, 20), repo.DieuKienNhanDuoc!.TuNgay);
        Assert.Null(repo.DieuKienNhanDuoc.DenNgay);
        Assert.Equal("HV1", repo.DieuKienNhanDuoc.MaHangVe);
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
}
