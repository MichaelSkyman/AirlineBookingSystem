using AirlineBooking.Common.DTOs;

namespace AirlineBooking.BLL.GiaoDich;

public interface IBanVeService
{
    Task<IReadOnlyList<HangVeDto>> LayHangConGheAsync(string maChuyenBay, CancellationToken ct = default);
    Task<ChuyenHangGiaoDichDto> XemChuyenHangAsync(string maChuyenBay, string maHangVe, CancellationToken ct = default);
    Task<IReadOnlyList<HangVeConGheDto>> GoiYHangConGheAsync(string maChuyenBay, string maHangVe, CancellationToken ct = default);
    Task<IReadOnlyList<VeDto>> BanNhomAsync(NhomTaiQuay nhom, CancellationToken ct = default);
    Task<VeDto> BanTrucTiepAsync(YeuCauGiaoDichDto yeuCau, CancellationToken ct = default);
    Task<VeDto> XuatTaiQuayAsync(string maPhieuDat, string thanhToan, CancellationToken ct = default);
    Task<VeDto> XuatTuPhieuAsync(string maPhieuDat, CancellationToken ct = default);
    Task<string?> MaVeTheoPhieuAsync(string maPhieuDat, CancellationToken ct = default);
    Task<VeDto> LayVeAsync(string maVe, CancellationToken ct = default);
}
