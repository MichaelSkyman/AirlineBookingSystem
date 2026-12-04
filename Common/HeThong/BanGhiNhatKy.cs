namespace AirlineBooking.Common.HeThong;

/// <summary>Một dòng sẽ thêm vào NHATKY.</summary>
public sealed record BanGhiNhatKy(
    int? MaNguoiDung,
    DateTime ThoiDiem,
    string HanhDong,
    string DoiTuong,
    string? GiaTriCu,
    string? GiaTriMoi);
