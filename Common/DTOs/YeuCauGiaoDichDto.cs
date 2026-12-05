namespace AirlineBooking.Common.DTOs;

public sealed record YeuCauGiaoDichDto(
    string MaChuyenBay,
    string MaHangVe,
    string? HoTenHanhKhach,
    string? CMND,
    string? DienThoai);

public sealed record HanhKhachDto(string HoTenHanhKhach, string CMND, string DienThoai);
