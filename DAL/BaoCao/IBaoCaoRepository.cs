namespace AirlineBooking.DAL.BaoCao;

public sealed record DuLieuBaoCaoThang(string MaChuyenBay, int SoVe, decimal DoanhThu);

public sealed record DuLieuBaoCaoNam(int Thang, int SoChuyenBay, decimal DoanhThu);

public interface IBaoCaoRepository
{
    Task<IReadOnlyList<DuLieuBaoCaoThang>> LayBaoCaoThangAsync(
        int thang,
        int nam,
        CancellationToken ct = default);

    Task<IReadOnlyList<DuLieuBaoCaoNam>> LayBaoCaoNamAsync(
        int nam,
        CancellationToken ct = default);
}
