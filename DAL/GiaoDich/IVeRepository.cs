using AirlineBooking.Common.DTOs;

namespace AirlineBooking.DAL.GiaoDich;

public interface IVeRepository
{
    Task<string?> MaVeTheoPhieuAsync(string maPhieuDat, CancellationToken ct = default);
    Task<VeDto?> LayAsync(string maVe, CancellationToken ct = default);

    /// <summary>
    /// Cấp mã rồi ghi vé trong transaction đang giữ khóa cặp. Thời điểm lấy theo UTC+7.
    /// Khi xuất từ phiếu, bên gọi truyền dữ liệu và giá từ phiếu đã đọc dưới khóa.
    /// </summary>
    Task<VeDto> ThemAsync(DuLieuChungTu duLieu, string? maPhieuDat, DateTime thoiDiemUtc7, CancellationToken ct = default);
}
