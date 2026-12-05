namespace AirlineBooking.Common.DTOs;

/// <summary>Một dòng bảng SANBAY.</summary>
public sealed record SanBayDto(
    string MaSanBay,
    string TenSanBay,
    string ThanhPho,
    bool TrangThai);
