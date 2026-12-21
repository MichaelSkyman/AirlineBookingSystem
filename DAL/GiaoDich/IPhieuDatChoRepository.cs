using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Enums;

namespace AirlineBooking.DAL.GiaoDich;

public interface IPhieuDatChoRepository
{
    Task<PhieuDatChoDto?> LayAsync(string maPhieuDat, CancellationToken ct = default);

    Task<IReadOnlyList<PhieuDatChoDto>> TimTheoHanhKhachAsync(string? cmnd, string? dienThoai, CancellationToken ct = default);

    /// <summary>Đọc theo khóa phiếu sau khi đã khóa cặp chuyến–hạng.</summary>
    Task<PhieuDatChoDto?> LayDeSuaAsync(string maPhieuDat, CancellationToken ct = default);

    /// <summary>Cấp mã rồi ghi phiếu đang chờ trong transaction giữ khóa cặp. Thời điểm theo UTC+7.</summary>
    Task<PhieuDatChoDto> ThemAsync(DuLieuChungTu duLieu, DateTime thoiDiemUtc7, CancellationToken ct = default);

    /// <summary>Đổi 1 sang 2 hoặc 3 khi đã giữ khóa cặp và phiếu. Trả false nếu phiếu đã đổi hoặc không tồn tại.</summary>
    Task<bool> ChuyenTuDangChoAsync(string maPhieuDat, TrangThaiPhieuDat trangThaiMoi, CancellationToken ct = default);
}
