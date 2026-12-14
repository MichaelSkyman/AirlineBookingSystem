namespace AirlineBooking.Common.DTOs;

/// <summary>Bộ tham số QĐ1 đọc từ THAMSO để kiểm tra và hiển thị trên BM1.</summary>
public sealed record QuyDinhKhaiThacBayDto(
    int SoSanBayToiDa,
    int ThoiGianBayToiThieu,
    int SoSanBayTrungGianToiDa,
    int ThoiGianDungToiThieu,
    int ThoiGianDungToiDa);

/// <summary>Dữ liệu nền khi khởi tạo biểu mẫu BM1.</summary>
public sealed record DuLieuKhoiTaoBm1Dto(
    IReadOnlyList<SanBayDto> SanBayHoatDong,
    IReadOnlyList<HangVeDto> HangVeHoatDong,
    QuyDinhKhaiThacBayDto QuyDinh)
{
    public bool DuDanhMucNen => SanBayHoatDong.Count >= 2 && HangVeHoatDong.Count >= 1;
}

/// <summary>Một dòng tóm tắt chuyến bay trên màn hình quản lý lịch bay.</summary>
public sealed record TomTatChuyenBayDto(
    ChuyenBayDto ChuyenBay,
    string TenSanBayDi,
    string TenSanBayDen,
    int TongSoGhe,
    int SoVeDaBan,
    int SoPhieuHoatDong,
    bool CoTheSuaXoa);

/// <summary>Chi tiết đầy đủ một chuyến bay kèm sân bay trung gian và số ghế từng hạng.</summary>
public sealed record ChiTietChuyenBayDto(
    ChuyenBayDto ChuyenBay,
    string TenSanBayDi,
    string TenSanBayDen,
    IReadOnlyList<ChiTietSanBayTrungGianDto> SanBayTrungGian,
    IReadOnlyList<ChiTietHangVeChuyenBayDto> HangVe,
    bool CoTheSuaXoa);

/// <summary>Số ghế nhập cho một hạng vé trên BM1.</summary>
public sealed record HangVeSoGheYeuCauDto(string MaHangVe, int SoGhe);

/// <summary>Một sân bay trung gian nhập trên BM1.</summary>
public sealed record SanBayTrungGianYeuCauDto(string MaSanBay, int ThoiGianDung, string? GhiChu);

/// <summary>Dữ liệu tạo mới hoặc sửa lịch chuyến bay (BM1).</summary>
public sealed record YeuCauLuuChuyenBayDto(
    string MaChuyenBay,
    string MaSanBayDi,
    string MaSanBayDen,
    DateTime NgayGioKhoiHanh,
    int ThoiGianBay,
    decimal DonGia,
    IReadOnlyList<HangVeSoGheYeuCauDto> HangVe,
    IReadOnlyList<SanBayTrungGianYeuCauDto> SanBayTrungGian);
