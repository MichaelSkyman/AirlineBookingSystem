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
    long SoGheTrong)
{
    public string? TenSanBayDi { get; init; }
    public string? TenSanBayDen { get; init; }
    public IReadOnlyList<HangVeGoiYDto> HangGoiY { get; init; } = [];
}

public sealed record HangVeGoiYDto(string MaHangVe, string TenHangVe, decimal Gia, long SoGheTrong);

public sealed record HangVeConGheDto(
    string MaHangVe,
    string TenHangVe,
    decimal TiLeDonGia,
    long SoGheTrong);
