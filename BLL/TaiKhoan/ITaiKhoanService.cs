using AirlineBooking.Common.HeThong;

namespace AirlineBooking.BLL.TaiKhoan;

/// <summary>UC7 quản lý tài khoản và UC8 phân quyền. Chỉ Quản trị hệ thống.</summary>
public interface ITaiKhoanService
{
    Task<IReadOnlyList<NguoiDung>> DanhSachAsync(CancellationToken ct = default);

    Task<NguoiDung> LayAsync(int maNguoiDung, CancellationToken ct = default);

    Task<int> TaoAsync(string? tenDangNhap, string? hoTen, string? vaiTro, string? matKhau,
        CancellationToken ct = default);

    Task SuaAsync(int maNguoiDung, string? hoTen, string? vaiTro, CancellationToken ct = default);

    Task DatTrangThaiAsync(int maNguoiDung, bool hoatDong, CancellationToken ct = default);

    Task DatLaiMatKhauAsync(int maNguoiDung, string? matKhauMoi, CancellationToken ct = default);
}
