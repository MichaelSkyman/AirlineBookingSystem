using AirlineBooking.Common.DTOs;

namespace AirlineBooking.BLL.KhaiThacBay;

public interface IChuyenBayService
{
    Task<IReadOnlyList<TomTatChuyenBayDto>> DanhSachAsync(CancellationToken ct = default);

    Task<DuLieuKhoiTaoBm1Dto> KhoiTaoBm1Async(CancellationToken ct = default);

    Task<ChiTietChuyenBayDto> LayChiTietAsync(string maChuyenBay, CancellationToken ct = default);

    Task<(bool HopLe, string? ThongBao)> KiemTraMaChuyenBayAsync(string? maChuyenBay, CancellationToken ct = default);

    Task<string> TaoAsync(YeuCauLuuChuyenBayDto yeuCau, CancellationToken ct = default);

    Task SuaAsync(string maChuyenBayGoc, YeuCauLuuChuyenBayDto yeuCau, CancellationToken ct = default);

    Task XoaAsync(string maChuyenBay, CancellationToken ct = default);
}
