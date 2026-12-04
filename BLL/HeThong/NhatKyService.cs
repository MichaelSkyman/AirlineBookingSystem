using AirlineBooking.Common.HeThong;
using AirlineBooking.Common.ThoiGian;
using AirlineBooking.DAL.HeThong;

namespace AirlineBooking.BLL.HeThong;

/// <summary>
/// Ghi NHATKY qua DbSession của request: nếu đang có giao dịch thì dòng nhật ký nằm trong giao dịch đó.
/// </summary>
public sealed class NhatKyService(INhatKyRepository repository, IAuthContext authContext, IDongHo dongHo)
    : INhatKyService
{
    public const int DoDaiToiDa = 100;

    public Task GhiAsync(
        string hanhDong,
        string doiTuong,
        string? giaTriCu = null,
        string? giaTriMoi = null,
        int? maNguoiDung = null,
        CancellationToken cancellationToken = default)
    {
        KiemTra(hanhDong, nameof(hanhDong));
        KiemTra(doiTuong, nameof(doiTuong));
        return repository.ThemAsync(
            new BanGhiNhatKy(
                maNguoiDung ?? authContext.MaNguoiDung, dongHo.BayGio, hanhDong, doiTuong, giaTriCu, giaTriMoi),
            cancellationToken);
    }

    private static void KiemTra(string giaTri, string ten)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(giaTri, ten);
        if (giaTri.Length > DoDaiToiDa)
        {
            throw new ArgumentException($"Tối đa {DoDaiToiDa} ký tự.", ten);
        }
    }
}
