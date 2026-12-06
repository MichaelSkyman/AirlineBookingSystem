namespace AirlineBooking.Common.DTOs;

public sealed record ChuyenHangGiaoDichDto(
    string MaChuyenBay,
    string MaSanBayDi,
    string MaSanBayDen,
    DateTime NgayGioKhoiHanh,
    string MaHangVe,
    string TenHangVe,
    decimal GiaDuKien,
    int SoGhe,
    long SoGheTrong);
