using AirlineBooking.Common.DTOs;

namespace AirlineBooking.BLL.BaoCao;

public sealed record KetQuaBaoCaoThang(
    int Thang,
    int Nam,
    IReadOnlyList<DongBaoCaoThangDto> DanhSach,
    int TongSoVe,
    decimal TongDoanhThu,
    decimal TongTiLe,
    DateTime? TamTinhDen = null);

public sealed record KetQuaBaoCaoNam(
    int Nam,
    IReadOnlyList<DongBaoCaoNamDto> DanhSach,
    int TongSoChuyenBay,
    decimal TongDoanhThu,
    decimal TongTiLe,
    DateTime? TamTinhDen = null);

public interface IBaoCaoService
{
    Task<KetQuaBaoCaoThang> LapBaoCaoThangAsync(int thang, int nam, CancellationToken ct = default);

    Task<KetQuaBaoCaoNam> LapBaoCaoNamAsync(int nam, CancellationToken ct = default);

    Task<byte[]> XuatBaoCaoThangExcelAsync(int thang, int nam, CancellationToken ct = default);

    Task<byte[]> XuatBaoCaoNamExcelAsync(int nam, CancellationToken ct = default);

    Task<byte[]> XuatBaoCaoThangPdfAsync(int thang, int nam, CancellationToken ct = default);

    Task<byte[]> XuatBaoCaoNamPdfAsync(int nam, CancellationToken ct = default);
}
