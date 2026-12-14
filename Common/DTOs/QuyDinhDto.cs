namespace AirlineBooking.Common.DTOs;

/// <summary>Sân bay kèm cờ đang được tham chiếu bởi lịch bay hoặc sân bay trung gian.</summary>
public sealed record SanBayQuanLyDto(
    string MaSanBay,
    string TenSanBay,
    string ThanhPho,
    bool TrangThai,
    bool DangDuocThamChieu);

/// <summary>Hạng vé kèm cờ đang được tham chiếu bởi chuyến bay, vé hoặc phiếu đặt.</summary>
public sealed record HangVeQuanLyDto(
    string MaHangVe,
    string TenHangVe,
    decimal TiLeDonGia,
    bool TrangThai,
    bool DangDuocThamChieu);

/// <summary>Toàn bộ dữ liệu hiển thị ở màn hình Thay đổi quy định (QĐ6).</summary>
public sealed record BangQuyDinhDto(
    IReadOnlyList<ThamSoDto> ThamSo,
    IReadOnlyList<SanBayQuanLyDto> SanBay,
    IReadOnlyList<HangVeQuanLyDto> HangVe);

/// <summary>Một tham số người dùng gửi lên để cập nhật kèm RowVersion gốc.</summary>
public sealed record ThayDoiThamSoDto(
    string TenThamSo,
    int GiaTriMoi,
    byte[] RowVersion);

/// <summary>Một dòng trong bảng tóm tắt thay đổi (cũ -> mới) trước khi xác nhận QĐ6.</summary>
public sealed record ThayDoiThamSoTomTatDto(
    string TenThamSo,
    string TenHienThi,
    string? MoTa,
    int GiaTriCu,
    int GiaTriMoi,
    byte[] RowVersion);

/// <summary>Yêu cầu thêm hoặc sửa sân bay (QĐ1 / QĐ6).</summary>
public sealed record YeuCauSanBayDto(
    string MaSanBay,
    string TenSanBay,
    string ThanhPho,
    bool TrangThai,
    string? TenSanBayCu = null,
    string? ThanhPhoCu = null,
    bool? TrangThaiCu = null);

/// <summary>Yêu cầu thêm hoặc sửa hạng vé (QĐ2 / QĐ6).</summary>
public sealed record YeuCauHangVeDto(
    string MaHangVe,
    string TenHangVe,
    decimal TiLeDonGia,
    bool TrangThai,
    string? TenHangVeCu = null,
    decimal? TiLeDonGiaCu = null,
    bool? TrangThaiCu = null);
