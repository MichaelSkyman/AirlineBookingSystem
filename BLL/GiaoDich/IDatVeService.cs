using AirlineBooking.Common.DTOs;

namespace AirlineBooking.BLL.GiaoDich;

public interface IDatVeService
{
    Task<IReadOnlyList<PhieuDatChoDto>> DatNhomAsync(NhomTaiQuay nhom, CancellationToken ct = default);
    Task<PhieuDatChoDto> TaoPhieuAsync(YeuCauGiaoDichDto yeuCau, CancellationToken ct = default);
    Task HuyPhieuAsync(string maPhieuDat, CancellationToken ct = default);
    Task<PhieuDatChoDto> LayPhieuAsync(string maPhieuDat, CancellationToken ct = default);
    Task<IReadOnlyList<PhieuDatChoDto>> TimTheoHanhKhachAsync(string? cmnd, string? dienThoai, CancellationToken ct = default);
}
