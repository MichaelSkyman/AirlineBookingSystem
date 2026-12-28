using AirlineBooking.BLL.HeThong;
using AirlineBooking.BLL.TanSuat;
using AirlineBooking.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AirlineBooking.Web.BaoMat;

public enum PhamViGioiHanTaiKhoan
{
    Luu,
    TheoBuocGiaoDich,
    ChuanBi
}

/// <summary>Đếm lượt lưu riêng với các bước chuẩn bị (BR-2.7, BR-3.6).</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class GioiHanTaiKhoanAttribute : TypeFilterAttribute
{
    public GioiHanTaiKhoanAttribute(PhamViGioiHanTaiKhoan phamVi = PhamViGioiHanTaiKhoan.Luu)
        : base(typeof(Loc))
    {
        Arguments = [phamVi];
    }

    private sealed class Loc(IGioiHanTanSuatService gioiHan, IAuthContext auth,
        PhamViGioiHanTaiKhoan phamVi) : IAsyncActionFilter
    {
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            if (auth.MaNguoiDung is { } ma)
            {
                var request = context.HttpContext.Request;
                var duongDan = $"{request.Method} {request.Path}";
                // Controller chỉ lưu khi cùng model đã bind có bước "luu". POST khác vẫn có hạn mức riêng.
                var luu = phamVi == PhamViGioiHanTaiKhoan.Luu ||
                    (phamVi == PhamViGioiHanTaiKhoan.TheoBuocGiaoDich &&
                     context.ActionArguments.Values.OfType<GiaoDichFormModel>().Any(model => model.Buoc == "luu"));
                if (luu)
                    await gioiHan.KiemTraTaiKhoanAsync(ma, duongDan, context.HttpContext.RequestAborted);
                else
                    await gioiHan.KiemTraChuanBiTheoTaiKhoanAsync(ma, duongDan, context.HttpContext.RequestAborted);
            }

            await next();
        }
    }
}
