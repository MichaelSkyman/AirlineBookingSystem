using AirlineBooking.DAL.Data;
using Microsoft.Extensions.DependencyInjection;

namespace AirlineBooking.DAL;

public static class DependencyInjection
{
    /// <summary>Đăng ký DbSession và các repository. Thêm repository mới tại đây.</summary>
    public static IServiceCollection AddDal(this IServiceCollection services, string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        services.AddScoped<IDbSession>(_ => new DbSession(connectionString));
        return services;
    }
}
