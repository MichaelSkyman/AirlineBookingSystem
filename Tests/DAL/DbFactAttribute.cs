namespace AirlineBooking.Tests.DAL;

/// <summary>Test cần SQL Server thật. Đặt biến môi trường AIRLINE_TEST_DB để chạy, nếu không sẽ bỏ qua.</summary>
public sealed class DbFactAttribute : FactAttribute
{
    public const string TenBien = "AIRLINE_TEST_DB";

    public DbFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TenBien)))
        {
            Skip = $"Chưa đặt biến môi trường {TenBien}.";
        }
    }

    public static string ChuoiKetNoi => Environment.GetEnvironmentVariable(TenBien)!;
}
