using AirlineBooking.Common.DTOs;

namespace AirlineBooking.BLL.TraCuu;

public sealed record BoLocTraCuu(
    IReadOnlyList<SanBayDto> SanBays,
    IReadOnlyList<HangVeDto> HangVes);

public interface ITraCuuService
{
    Task<BoLocTraCuu> LayBoLocAsync(CancellationToken ct = default);

    Task<KetQuaPhanTrang<KetQuaTraCuuChuyenBay>> TraCuuChuyenBayAsync(
        DieuKienTraCuuChuyenBay dieuKien,
        CancellationToken ct = default);
}
