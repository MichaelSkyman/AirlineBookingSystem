namespace AirlineBooking.Common.DTOs;

/// <summary>Một dòng bảng CHUYENBAY.</summary>
public sealed record ChuyenBayDto(
    string MaChuyenBay,
    string MaSanBayDi,
    string MaSanBayDen,
    DateTime NgayGioKhoiHanh,
    int ThoiGianBay,
    decimal DonGia,
    bool DaXoa);

/// <summary>Một dòng bảng CT_SANBAYTRUNGGIAN.</summary>
public sealed record ChiTietSanBayTrungGianDto(
    string MaChuyenBay,
    string MaSanBay,
    byte ThuTuDung,
    int ThoiGianDung,
    string? GhiChu);

/// <summary>Một dòng bảng CT_HANGVE_CHUYENBAY.</summary>
public sealed record ChiTietHangVeChuyenBayDto(
    string MaChuyenBay,
    string MaHangVe,
    int SoGhe);
