using AirlineBooking.BLL.HeThong;
using AirlineBooking.BLL.TanSuat;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AirlineBooking.Web.BaoMat;

/// <summary>
/// Gắn [GioiHanTaiKhoan] trên action POST LƯU VÉ hoặc LƯU PHIẾU ĐẶT (BR-2.7, BR-3.6).
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class GioiHanTaiKhoanAttribute : TypeFilterAttribute
{
    public GioiHanTaiKhoanAttribute()
        : base(typeof(Loc))
    {
    }

    private sealed class Loc(IGioiHanTanSuatService gioiHan, IAuthContext auth) : IAsyncActionFilter
    {
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            if (auth.MaNguoiDung is { } ma)
            {
                var request = context.HttpContext.Request;
                await gioiHan.KiemTraTaiKhoanAsync(
                    ma, $"{request.Method} {request.Path}", context.HttpContext.RequestAborted);
            }

            await next();
        }
    }
}
