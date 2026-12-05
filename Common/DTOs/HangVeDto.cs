namespace AirlineBooking.Common.DTOs;

/// <summary>Một dòng bảng HANGVE.</summary>
public sealed record HangVeDto(
    string MaHangVe,
    string TenHangVe,
    decimal TiLeDonGia,
    bool TrangThai);
