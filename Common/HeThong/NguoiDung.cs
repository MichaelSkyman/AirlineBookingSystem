namespace AirlineBooking.Common.HeThong;

/// <summary>Một dòng NGUOIDUNG, không kèm mật khẩu băm.</summary>
public sealed record NguoiDung(int MaNguoiDung, string TenDangNhap, string HoTen, string VaiTro, bool TrangThai);

/// <summary>Chỉ dùng giữa DAL và BLL. Không đưa ra View, log hay nhật ký.</summary>
public sealed record NguoiDungKemMatKhau(NguoiDung NguoiDung, string MatKhauBam);
