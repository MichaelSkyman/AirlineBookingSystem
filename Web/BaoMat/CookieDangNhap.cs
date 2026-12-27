using System.Globalization;
using System.Security.Claims;
using AirlineBooking.BLL.XacThuc;
using AirlineBooking.Common.HeThong;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace AirlineBooking.Web.BaoMat;

public static class CookieDangNhap
{
    private const string ClaimDauPhien = "dau_phien";
    private const string Scheme = CookieAuthenticationDefaults.AuthenticationScheme;

    public static ClaimsPrincipal TaoPrincipal(NguoiDung nguoiDung, string dauPhien, string? lanDangNhap = null) => new(new ClaimsIdentity(
    [
        new Claim(ClaimTypes.NameIdentifier, nguoiDung.MaNguoiDung.ToString(CultureInfo.InvariantCulture)),
        new Claim(ClaimTypes.Name, nguoiDung.TenDangNhap),
        new Claim(ClaimTypes.GivenName, nguoiDung.HoTen),
        new Claim(ClaimTypes.Role, nguoiDung.VaiTro),
        new Claim(ClaimDauPhien, dauPhien),
        new Claim("lan_dang_nhap", lanDangNhap ?? Guid.NewGuid().ToString("N")),
    ], Scheme));

    /// <summary>Mỗi request đọc lại tài khoản: bị khóa thì đăng xuất, đổi vai trò thì áp dụng ngay.</summary>
    public static async Task KiemTraPhienAsync(CookieValidatePrincipalContext context)
    {
        var user = context.Principal;
        var dauPhien = user?.FindFirstValue(ClaimDauPhien);
        NguoiDung? hienTai = null;
        if (dauPhien is not null && int.TryParse(user!.FindFirstValue(ClaimTypes.NameIdentifier), out var ma))
        {
            var service = context.HttpContext.RequestServices.GetRequiredService<IDangNhapService>();
            hienTai = await service.KiemTraPhienAsync(ma, dauPhien, context.HttpContext.RequestAborted);
        }

        if (hienTai is null)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(Scheme);
            return;
        }

        if (hienTai.VaiTro != user!.FindFirstValue(ClaimTypes.Role)
            || hienTai.HoTen != user!.FindFirstValue(ClaimTypes.GivenName))
        {
            context.ReplacePrincipal(TaoPrincipal(hienTai, dauPhien!, user!.FindFirstValue("lan_dang_nhap")));
            context.ShouldRenew = true;
        }
    }
}
