using AirlineBooking.BLL.BaoCao;
using AirlineBooking.BLL.BaoMat;
using AirlineBooking.BLL.GiaoDich;
using AirlineBooking.BLL.HeThong;
using AirlineBooking.BLL.KhaiThacBay;
using AirlineBooking.BLL.QuyDinh;
using AirlineBooking.BLL.TaiKhoan;
using AirlineBooking.BLL.TanSuat;
using AirlineBooking.BLL.TraCuu;
using AirlineBooking.BLL.XacThuc;
using AirlineBooking.Common.ThoiGian;
using Microsoft.Extensions.DependencyInjection;

namespace AirlineBooking.BLL;

public static class DependencyInjection
{
    /// <summary>Đăng ký các Service nghiệp vụ. Thêm service mới tại đây.</summary>
    public static IServiceCollection AddBll(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IDongHo, DongHoVietNam>();
        services.AddSingleton<IMatKhauHasher, BcryptMatKhauHasher>();
        services.AddSingleton<BoDemDangNhapSai>();
        services.AddSingleton<BoDemTanSuat>();

        services.AddScoped<INhatKyService, NhatKyService>();
        services.AddScoped<IDangNhapService, DangNhapService>();
        services.AddScoped<ITaiKhoanService, TaiKhoanService>();
        services.AddScoped<IBanVeService, BanVeService>();
        services.AddScoped<ITimChuyenService, TimChuyenService>();
        services.AddScoped<IChonChuyenService, ChonChuyenService>();
        services.AddScoped<IDatVeService, DatVeService>();
        services.AddScoped<IChuyenBayService, ChuyenBayService>();
        services.AddScoped<IQuyDinhService, QuyDinhService>();
        services.AddScoped<IGioiHanTanSuatService, GioiHanTanSuatService>();
        services.AddScoped<ITraCuuService, TraCuuService>();
        services.AddScoped<IBaoCaoService, BaoCaoService>();
        services.AddScoped<HuyPhieuQuaHanService>();
        return services;
    }
}
