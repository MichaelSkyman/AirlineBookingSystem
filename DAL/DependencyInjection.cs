using AirlineBooking.DAL.Data;
using AirlineBooking.DAL.GiaoDich;
using AirlineBooking.DAL.HeThong;
using Microsoft.Extensions.DependencyInjection;

namespace AirlineBooking.DAL;

public static class DependencyInjection
{
    /// <summary>Đăng ký DbSession và các repository. Thêm repository mới tại đây.</summary>
    public static IServiceCollection AddDal(this IServiceCollection services, string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        services.AddScoped<IDbSession>(_ => new DbSession(connectionString));
        services.AddScoped<INguoiDungRepository, NguoiDungRepository>();
        services.AddScoped<INhatKyRepository, NhatKyRepository>();
        services.AddScoped<IThamSoRepository, ThamSoRepository>();
        services.AddScoped<ISucChuaRepository, SucChuaRepository>();
        services.AddScoped<IVeRepository, VeRepository>();
        services.AddScoped<IPhieuDatChoRepository, PhieuDatChoRepository>();
        return services;
    }
}
