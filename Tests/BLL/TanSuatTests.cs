using AirlineBooking.BLL.TanSuat;
using AirlineBooking.Common.HeThong;
using AirlineBooking.Common.Loi;
using Microsoft.Extensions.Logging.Abstractions;

namespace AirlineBooking.Tests.BLL;

public class TanSuatTests
{
    private readonly ThoiGianGia _gio = new();
    private readonly KhoThamSoGia _thamSo = new();
    private readonly NhatKyGia _nhatKy = new();
    private readonly GioiHanTanSuatService _service;

    public TanSuatTests() => _service = new GioiHanTanSuatService(
        _thamSo, new BoDemTanSuat(_gio), _nhatKy, NullLogger<GioiHanTanSuatService>.Instance);

    private async Task GoiAsync(int soLan, Func<Task> viec)
    {
        for (var i = 0; i < soLan; i++)
        {
            await viec();
        }
    }

    [Fact]
    public async Task TaiKhoan_20LuotDat_Luot21Bi429VaGhiNhatKy()
    {
        Task Luu() => _service.KiemTraTaiKhoanAsync(7, "POST /ban-ve");
        await GoiAsync(20, Luu);
        Assert.Empty(_nhatKy.Dong);

        var loi = await Assert.ThrowsAsync<QuaTanSuatException>(Luu);

        Assert.Equal(429, loi.MaHttp);
        Assert.Equal("BR-2.7", loi.MaQuyDinh);
        var dong = Assert.Single(_nhatKy.Dong);
        Assert.Equal(HanhDong.VuotTanSuat, dong.HanhDong);
        Assert.Equal("POST /ban-ve", dong.DoiTuong);
    }

    [Fact]
    public async Task Ip_60LuotDat_Luot61Bi429_IpKhacKhongAnhHuong()
    {
        Task Ghi() => _service.KiemTraIpAsync("10.0.0.1", "POST /x");
        await GoiAsync(60, Ghi);

        await Assert.ThrowsAsync<QuaTanSuatException>(Ghi);
        await _service.KiemTraIpAsync("10.0.0.2", "POST /x");
        await _service.KiemTraIpAsync(null, "POST /x");
    }

    [Fact]
    public async Task TaiKhoanKhacNhau_DemRieng()
    {
        _thamSo.GiaTri[TenThamSo.RateLimitTaiKhoanMoiPhut] = 1;

        await _service.KiemTraTaiKhoanAsync(1, "a");
        await _service.KiemTraTaiKhoanAsync(2, "a");

        await Assert.ThrowsAsync<QuaTanSuatException>(() => _service.KiemTraTaiKhoanAsync(1, "a"));
    }

    [Fact]
    public async Task CuaSoTruot60Giay()
    {
        _thamSo.GiaTri[TenThamSo.RateLimitTaiKhoanMoiPhut] = 2;
        Task Luu() => _service.KiemTraTaiKhoanAsync(1, "a");
        await Luu(); // giây 0
        _gio.Troi(TimeSpan.FromSeconds(30));
        await Luu(); // giây 30

        _gio.Troi(TimeSpan.FromSeconds(29));
        await Assert.ThrowsAsync<QuaTanSuatException>(Luu); // giây 59

        _gio.Troi(TimeSpan.FromSeconds(1));
        await Luu(); // giây 60: lượt đầu ra khỏi cửa sổ, lượt bị từ chối không tính
        await Assert.ThrowsAsync<QuaTanSuatException>(Luu);
    }

    [Fact]
    public async Task DoiThamSo_CoHieuLucNgay()
    {
        _thamSo.GiaTri[TenThamSo.RateLimitIPMoiPhut] = 1;
        await _service.KiemTraIpAsync("a", "x");

        _thamSo.GiaTri[TenThamSo.RateLimitIPMoiPhut] = 5;

        await _service.KiemTraIpAsync("a", "x");
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    public async Task ThamSoThieuHoacBang0_LoiCauHinh(int? giaTri)
    {
        _thamSo.GiaTri.Clear();
        if (giaTri is { } v)
        {
            _thamSo.GiaTri[TenThamSo.RateLimitIPMoiPhut] = v;
        }

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.KiemTraIpAsync("a", "x"));
    }

    [Fact]
    public async Task NhatKyLoi_VanTra429()
    {
        _thamSo.GiaTri[TenThamSo.RateLimitIPMoiPhut] = 1;
        await _service.KiemTraIpAsync("a", "x");
        _nhatKy.NemLoi = true;

        await Assert.ThrowsAsync<QuaTanSuatException>(() => _service.KiemTraIpAsync("a", "x"));
    }

    [Fact]
    public void GoiSongSong_KhongVuotNguong()
    {
        var boDem = new BoDemTanSuat(_gio);
        var dat = 0;

        Parallel.For(0, 500, _ =>
        {
            if (boDem.ThuGhi("k", 20))
            {
                Interlocked.Increment(ref dat);
            }
        });

        Assert.Equal(20, dat);
    }
}
