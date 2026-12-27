using AirlineBooking.Common.DTOs;

namespace AirlineBooking.DAL.GiaoDich;

public sealed record SucChuaGiaoDich(
    ChuyenBayDto ChuyenBay, HangVeDto HangVe, int SoGhe, long SoGheTrong);

public sealed record ChuyenVaHangConGhe(ChuyenBayDto ChuyenBay, IReadOnlyList<HangVeDto> CacHang);

public interface ISucChuaRepository
{
    /// <summary>Gợi ý cho GET. Trả null nếu không có chuyến, danh sách rỗng nếu không có hạng còn chỗ.</summary>
    Task<ChuyenVaHangConGhe?> DocHangConGheAsync(string maChuyenBay, CancellationToken ct);

    /// <summary>Thông tin tham khảo cho biểu mẫu. Khi lưu, gọi KhoaVaDocAsync để kiểm tra lại.</summary>
    Task<SucChuaGiaoDich?> DocAsync(string maChuyenBay, string maHangVe, CancellationToken ct = default);

    /// <summary>
    /// Đọc và giữ khóa chuyến, hạng, rồi cặp chuyến–hạng trong transaction hiện tại.
    /// Đếm sức chứa sau khi lấy được khóa. Trả null nếu thiếu chuyến, hạng hoặc cặp.
    /// Bên gọi đọc phiếu để sửa và cấp mã sau bước này, trước khi ghi chứng từ.
    /// </summary>
    Task<SucChuaGiaoDich?> KhoaVaDocAsync(string maChuyenBay, string maHangVe, CancellationToken ct = default);

    /// <summary>Đọc danh sách hạng vé đang hoạt động khác hạng chỉ định còn ít nhất 1 ghế trống trên cùng chuyến (BR-2.1).</summary>
    Task<IReadOnlyList<HangVeConGheDto>> DocHangConGheAsync(
        string maChuyenBay, string maHangVeBoQua, CancellationToken ct = default);
}
