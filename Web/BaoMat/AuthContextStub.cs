using AirlineBooking.BLL.HeThong;
using AirlineBooking.Common.BaoMat;

namespace AirlineBooking.Web.BaoMat;

/// <summary>
/// Bản tạm của Phase 1: luôn trả một người dùng mẫu để cả nhóm gọi được IAuthContext ngay.
/// CHỈ đăng ký ở môi trường Development; Phase 2 thay bằng bản đọc cookie đăng nhập.
/// </summary>
public sealed class AuthContextStub(IHttpContextAccessor accessor) : IAuthContext
{
    public bool DaDangNhap => true;

    public int? MaNguoiDung => 1;

    public string? TenDangNhap => "dev";

    public string? HoTen => "Người dùng mẫu";

    public string? VaiTro => Common.BaoMat.VaiTro.QuanLy;

    public string? DiaChiIp => accessor.HttpContext?.Connection.RemoteIpAddress?.ToString();

    public bool CoVaiTro(params string[] cacVaiTro) => cacVaiTro.Contains(VaiTro, StringComparer.Ordinal);
}
