using AirlineBooking.Common.DTOs;

namespace AirlineBooking.BLL.GiaoDich;

public interface IBanVeService
{
    Task<ChuyenHangGiaoDichDto> XemChuyenHangAsync(string maChuyenBay, string maHangVe, CancellationToken ct = default);
    Task<IReadOnlyList<HangVeConGheDto>> GoiYHangConGheAsync(string maChuyenBay, string maHangVe, CancellationToken ct = default);
    Task<VeDto> BanTrucTiepAsync(YeuCauGiaoDichDto yeuCau, CancellationToken ct = default);
    Task<VeDto> XuatTuPhieuAsync(string maPhieuDat, CancellationToken ct = default);
    Task<VeDto> LayVeAsync(string maVe, CancellationToken ct = default);
}
