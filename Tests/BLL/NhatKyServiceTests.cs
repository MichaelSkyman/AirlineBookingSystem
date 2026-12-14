using AirlineBooking.BLL;
using AirlineBooking.BLL.HeThong;
using AirlineBooking.BLL.KhaiThacBay;
using AirlineBooking.BLL.QuyDinh;
using AirlineBooking.BLL.TaiKhoan;
using AirlineBooking.BLL.TanSuat;
using AirlineBooking.BLL.XacThuc;
using AirlineBooking.DAL;
using Microsoft.Extensions.DependencyInjection;

namespace AirlineBooking.Tests.BLL;

public class NhatKyServiceTests
{
    private readonly KhoNhatKyGia _kho = new();
    private readonly DongHoGia _dongHo = new();
    private readonly NhatKyService _service;

    public NhatKyServiceTests() => _service = new NhatKyService(_kho, new AuthGia { MaNguoiDung = 3 }, _dongHo);

    [Fact]
    public async Task Ghi_LayNguoiDungHienTaiVaGioVietNam()
    {
        await _service.GhiAsync("Bán vé", "VE VE2026120500001", "cu", "moi");

        var dong = Assert.Single(_kho.Dong);
        Assert.Equal(3, dong.MaNguoiDung);
        Assert.Equal(_dongHo.BayGio, dong.ThoiDiem);
        Assert.Equal("cu", dong.GiaTriCu);
        Assert.Equal("moi", dong.GiaTriMoi);
    }

    [Fact]
    public async Task Ghi_TruyenNguoiDungThiUuTien()
    {
        await _service.GhiAsync("Đăng nhập", "NGUOIDUNG 9", maNguoiDung: 9);

        Assert.Equal(9, Assert.Single(_kho.Dong).MaNguoiDung);
    }

    [Theory]
    [InlineData("", "x")]
    [InlineData("x", " ")]
    public Task Rong_NemLoi(string hanhDong, string doiTuong) =>
        Assert.ThrowsAsync<ArgumentException>(() => _service.GhiAsync(hanhDong, doiTuong));

    [Fact]
    public Task QuaDoDaiCot_NemLoi() =>
        Assert.ThrowsAsync<ArgumentException>(() => _service.GhiAsync(new string('a', 101), "x"));

    [Fact]
    public void DangKyDi_DungDuocMoiService()
    {
        var services = new ServiceCollection().AddDal("Server=x;Database=y;Integrated Security=True").AddBll();
        services.AddScoped<IAuthContext>(_ => new AuthGia());
        services.AddLogging();
        using var goc = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true,
        });
        using var phamVi = goc.CreateScope();

        Assert.IsType<NhatKyService>(phamVi.ServiceProvider.GetRequiredService<INhatKyService>());
        phamVi.ServiceProvider.GetRequiredService<IDangNhapService>();
        phamVi.ServiceProvider.GetRequiredService<ITaiKhoanService>();
        phamVi.ServiceProvider.GetRequiredService<IChuyenBayService>();
        phamVi.ServiceProvider.GetRequiredService<IQuyDinhService>();
        phamVi.ServiceProvider.GetRequiredService<IGioiHanTanSuatService>();
    }
}
