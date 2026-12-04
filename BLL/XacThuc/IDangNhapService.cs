using AirlineBooking.Common.HeThong;

namespace AirlineBooking.BLL.XacThuc;

public interface IDangNhapService
{
    /// <summary>UC0.</summary>
    Task<KetQuaDangNhap> DangNhapAsync(string? tenDangNhap, string? matKhau, CancellationToken ct = default);

    /// <summary>Kiểm tra lại phiên ở mỗi request. null: tài khoản bị khóa, mất hoặc đã đổi mật khẩu.</summary>
    Task<NguoiDung?> KiemTraPhienAsync(int maNguoiDung, string dauPhien, CancellationToken ct = default);

    Task GhiDangXuatAsync(CancellationToken ct = default);
}
