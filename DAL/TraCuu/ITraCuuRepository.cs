using AirlineBooking.Common.DTOs;

namespace AirlineBooking.DAL.TraCuu;

public interface ITraCuuRepository
{
    Task<int> LaySoNgayDatVeTruocAsync(CancellationToken ct = default);

    Task<ChiTietTraCuuDto?> LayChiTietAsync(string maChuyenBay, CancellationToken ct = default);

    Task<IReadOnlyList<SanBayDto>> LayDanhSachSanBayHoatDongAsync(CancellationToken ct = default);

    Task<IReadOnlyList<HangVeDto>> LayDanhSachHangVeHoatDongAsync(CancellationToken ct = default);

    Task<KetQuaPhanTrang<KetQuaTraCuuChuyenBay>> TraCuuChuyenBayAsync(
        DieuKienTraCuuChuyenBay dieuKien,
        CancellationToken ct = default);
}
