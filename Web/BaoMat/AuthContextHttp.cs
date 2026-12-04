using System.Security.Claims;
using AirlineBooking.BLL.HeThong;

namespace AirlineBooking.Web.BaoMat;

/// <summary>Đọc người dùng hiện tại từ cookie đăng nhập đã được xác thực.</summary>
public sealed class AuthContextHttp(IHttpContextAccessor accessor) : IAuthContext
{
    private ClaimsPrincipal? NguoiDung =>
        accessor.HttpContext?.User is { Identity.IsAuthenticated: true } user ? user : null;

    public bool DaDangNhap => NguoiDung is not null;

    public int? MaNguoiDung =>
        int.TryParse(NguoiDung?.FindFirstValue(ClaimTypes.NameIdentifier), out var ma) ? ma : null;

    public string? TenDangNhap => NguoiDung?.FindFirstValue(ClaimTypes.Name);

    public string? HoTen => NguoiDung?.FindFirstValue(ClaimTypes.GivenName);

    public string? VaiTro => NguoiDung?.FindFirstValue(ClaimTypes.Role);

    public string? DiaChiIp => accessor.HttpContext?.DiaChiIp();

    public bool CoVaiTro(params string[] cacVaiTro) =>
        VaiTro is { } vaiTro && cacVaiTro.Contains(vaiTro, StringComparer.Ordinal);
}
