using AirlineBooking.Common.Loi;

namespace AirlineBooking.Web.BaoMat;

/// <summary>Đổi NghiepVuException chưa được controller xử lý thành mã HTTP tương ứng.</summary>
public sealed class XuLyLoiNghiepVuMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (NghiepVuException loi) when (!context.Response.HasStarted)
        {
            context.Response.Clear();
            if (loi is KhongDuQuyenException)
            {
                await PhanHoiLoi.TuChoiQuyenAsync(context, loi);
            }
            else
            {
                await PhanHoiLoi.VietAsync(context, loi);
            }
        }
    }
}
