using AirlineBooking.Common.DTOs;

namespace AirlineBooking.DAL.TraCuu;

public interface ITraCuuRepository
{
    Task<IReadOnlyList<SanBayDto>> LayDanhSachSanBayHoatDongAsync(CancellationToken ct = default);

    Task<IReadOnlyList<HangVeDto>> LayDanhSachHangVeHoatDongAsync(CancellationToken ct = default);

    Task<KetQuaPhanTrang<KetQuaTraCuuChuyenBay>> TraCuuChuyenBayAsync(
        DieuKienTraCuuChuyenBay dieuKien,
        CancellationToken ct = default);
}
