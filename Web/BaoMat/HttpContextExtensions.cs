namespace AirlineBooking.Web.BaoMat;

public static class HttpContextExtensions
{
    public static string? DiaChiIp(this HttpContext context)
    {
        var ip = context.Connection.RemoteIpAddress;
        return ip is { IsIPv4MappedToIPv6: true } ? ip.MapToIPv4().ToString() : ip?.ToString();
    }
}
