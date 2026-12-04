using AirlineBooking.BLL.TanSuat;

namespace AirlineBooking.Web.BaoMat;

/// <summary>Giới hạn theo IP cho mọi yêu cầu ghi, gồm cả đăng nhập (BR-2.7).</summary>
public sealed class GioiHanIpMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IGioiHanTanSuatService gioiHan)
    {
        var method = context.Request.Method;
        if (!(HttpMethods.IsGet(method) || HttpMethods.IsHead(method)
              || HttpMethods.IsOptions(method) || HttpMethods.IsTrace(method)))
        {
            await gioiHan.KiemTraIpAsync(
                context.DiaChiIp(), $"{method} {context.Request.Path}", context.RequestAborted);
        }

        await next(context);
    }
}
