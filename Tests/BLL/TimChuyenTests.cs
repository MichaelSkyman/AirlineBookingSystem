using AirlineBooking.BLL.GiaoDich;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.BLL.TraCuu;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Loi;
using AirlineBooking.DAL.GiaoDich;

namespace AirlineBooking.Tests.BLL;

public sealed class TimChuyenTests : ITraChuyenRepository, ITraCuuService
{
    public (DateTime TuNgay, DateTime DenNgay) ChuanHoaKhoangNgay(DateTime? tuNgay, DateTime? denNgay) =>
        throw new NotSupportedException();

    public Task<ChiTietTraCuuDto> LayChiTietAsync(string maChuyenBay, CancellationToken ct) =>
        throw new NotSupportedException();

    private readonly DateTime _luc = new(2030, 3, 1, 12, 0, 0);
    private TimChuyenService Service => new(this, this, _auth);
    private readonly SanBayDto[] _sb = [new("DAD", "Đi", "Đà Nẵng", true), new("HAN", "Đến", "Hà Nội", true)];
    private readonly AuthGia _auth = new() { MaNguoiDung = 1, VaiTro = VaiTro.NhanVienBanVe };
    private int _lenh;

    [Fact]
    public async Task MaChinhXac_NgoaiCuaSo_KetHopNgayVaSanBay()
    {
        var loc = new LocChuyen("dad", "HAN", null, " vn201 ", 1);
        var kq = await Service.TimAsync(loc, _sb, _luc, default);
        Assert.Equal("VN201", Assert.Single(kq.DanhSach).Chuyen.MaChuyenBay);
        Assert.Equal(1, kq.TongSoDong);
        Assert.Empty((await Service.TimAsync(loc with { Ngay = _luc }, _sb, _luc, default)).DanhSach);
        Assert.Empty((await Service.TimAsync(loc with { Trang = 2 }, _sb, _luc, default)).DanhSach);
        Assert.Equal(3, _lenh);
    }

    [Fact]
    public async Task KhongMoRongBoLocLoi()
    {
        var loc = new LocChuyen(null, null, null, "VN201", 1);
        foreach (var sai in new[] { loc with { Trang = int.MaxValue }, loc with { Trang = 0 },
                 loc with { Di = "XXX" }, loc with { Di = "DAD", Den = "dad" },
                 loc with { Ngay = DateTime.MaxValue }, loc with { MaChuyenTim = "12345678901" } })
            await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => Service.TimAsync(sai, _sb, _luc, default));
        Assert.Equal(0, _lenh);
    }

    [Fact]
    public async Task DungTrangBm4VaChanSaiQuyenTruocSql()
    {
        var loc = new LocChuyen(null, null, null, null, 2);
        await Service.TimAsync(loc, _sb, _luc, default);
        _auth.VaiTro = VaiTro.NhanVienDieuHanh;
        await Assert.ThrowsAsync<KhongDuQuyenException>(() => Service.TimAsync(loc, _sb, _luc, default));
        await Assert.ThrowsAsync<KhongDuQuyenException>(() => Service.SanBayAsync(default));
        Assert.Equal(1, _lenh);
    }

    public Task<ChuyenTimDuoc?> TimDungMaAsync(string ma, CancellationToken ct)
    {
        _lenh++;
        Assert.Equal("VN201", ma);
        return Task.FromResult<ChuyenTimDuoc?>(new(new(ma, "DAD", "HAN", _luc.AddDays(61), 90, 100, false), "Đi", "Đến"));
    }

    public Task<IReadOnlyList<SanBayDto>> LaySanBayAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<SanBayDto>>(_sb);

    public Task<BoLocTraCuu> LayBoLocAsync(CancellationToken ct) => throw new NotSupportedException();
    public Task<KetQuaPhanTrang<KetQuaTraCuuChuyenBay>> TraCuuChuyenBayAsync(DieuKienTraCuuChuyenBay dieuKien, CancellationToken ct)
    {
        _lenh++;
        Assert.Equal(20, dieuKien.KichThuocTrang);
        Assert.Equal(2, dieuKien.Trang);
        Assert.Equal(_luc.Date, dieuKien.TuNgay);
        Assert.Equal(_luc.Date.AddDays(30), dieuKien.DenNgay);
        return Task.FromResult(new KetQuaPhanTrang<KetQuaTraCuuChuyenBay>([], 0, 2, 20));
    }
}
