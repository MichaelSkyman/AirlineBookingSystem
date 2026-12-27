using AirlineBooking.Common.DTOs;

namespace AirlineBooking.BLL.TraCuu;

public sealed record BoLocTraCuu(
    IReadOnlyList<SanBayDto> SanBays,
    IReadOnlyList<HangVeDto> HangVes,
    int SoNgayDatVeTruoc);

public interface ITraCuuService
{
    /// <summary>Bổ sung đầu ngày còn thiếu bằng khoảng 30 ngày và kiểm tra BR-4.2.</summary>
    (DateTime TuNgay, DateTime DenNgay) ChuanHoaKhoangNgay(DateTime? tuNgay, DateTime? denNgay);

    Task<ChiTietTraCuuDto> LayChiTietAsync(string maChuyenBay, CancellationToken ct = default);

    Task<IReadOnlyList<SanBayDto>> LaySanBayAsync(CancellationToken ct);

    Task<BoLocTraCuu> LayBoLocAsync(CancellationToken ct = default);

    Task<KetQuaPhanTrang<KetQuaTraCuuChuyenBay>> TraCuuChuyenBayAsync(
        DieuKienTraCuuChuyenBay dieuKien,
        CancellationToken ct = default);
}
