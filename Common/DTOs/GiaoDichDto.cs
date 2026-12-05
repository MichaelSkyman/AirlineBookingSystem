using AirlineBooking.Common.Enums;

namespace AirlineBooking.Common.DTOs;

/// <summary>Một dòng bảng PHIEUDATCHO.</summary>
public sealed record PhieuDatChoDto(
    string MaPhieuDat,
    string MaChuyenBay,
    string MaHangVe,
    string HoTenHanhKhach,
    string CMND,
    string DienThoai,
    decimal GiaTien,
    DateTime NgayDat,
    TrangThaiPhieuDat TrangThai,
    int MaNguoiDung);

/// <summary>Một dòng bảng VE.</summary>
public sealed record VeDto(
    string MaVe,
    string MaChuyenBay,
    string MaHangVe,
    string? MaPhieuDat,
    string HoTenHanhKhach,
    string CMND,
    string DienThoai,
    decimal GiaTien,
    DateTime NgayBan,
    int MaNguoiDung);
