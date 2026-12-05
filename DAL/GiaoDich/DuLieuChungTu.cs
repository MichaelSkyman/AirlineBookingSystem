using AirlineBooking.Common.DTOs;

namespace AirlineBooking.DAL.GiaoDich;

public sealed record DuLieuChungTu(
    string MaChuyenBay, string MaHangVe, HanhKhachDto HanhKhach, decimal GiaTien, int MaNguoiDung);
