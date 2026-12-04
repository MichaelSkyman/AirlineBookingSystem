using AirlineBooking.Common.HeThong;

namespace AirlineBooking.BLL.XacThuc;

public enum TrangThaiDangNhap
{
    ThanhCong,
    SaiThongTin,
    TamKhoa,
}

/// <param name="TrangThai">Kết quả.</param>
/// <param name="NguoiDung">Chỉ có khi thành công.</param>
/// <param name="DauPhien">Chỉ có khi thành công; đổi mật khẩu thì dấu đổi và phiên cũ hết hiệu lực.</param>
/// <param name="ConLai">Thời gian còn bị khóa khi TamKhoa.</param>
public sealed record KetQuaDangNhap(
    TrangThaiDangNhap TrangThai,
    NguoiDung? NguoiDung = null,
    string? DauPhien = null,
    TimeSpan ConLai = default);
