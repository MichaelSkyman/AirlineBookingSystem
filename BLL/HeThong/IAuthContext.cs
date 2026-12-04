namespace AirlineBooking.BLL.HeThong;

/// <summary>Thông tin người dùng của request hiện tại. Service lấy người lập vé/phiếu từ đây.</summary>
public interface IAuthContext
{
    bool DaDangNhap { get; }

    /// <summary>NGUOIDUNG.MaNguoiDung, null nếu chưa đăng nhập.</summary>
    int? MaNguoiDung { get; }

    string? TenDangNhap { get; }

    string? HoTen { get; }

    /// <summary>Một trong các hằng của AirlineBooking.Common.BaoMat.VaiTro.</summary>
    string? VaiTro { get; }

    string? DiaChiIp { get; }

    bool CoVaiTro(params string[] cacVaiTro);
}
