using AirlineBooking.BLL.BaoMat;
using AirlineBooking.BLL.HeThong;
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

        // Phase 1: bản tạm. Phase 2 thay bằng service ghi bảng NHATKY.
        services.AddScoped<INhatKyService, NhatKyServiceStub>();
        return services;
    }
}
