using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Loi;
using AirlineBooking.Common.ThoiGian;
using AirlineBooking.BLL.HeThong;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.DAL.BaoCao;

namespace AirlineBooking.BLL.BaoCao;

public sealed class BaoCaoService(IBaoCaoRepository repository, IDongHo dongHo, IAuthContext auth) : IBaoCaoService
{
    public async Task<KetQuaBaoCaoThang> LapBaoCaoThangAsync(int thang, int nam, CancellationToken ct = default)
    {
        YeuCauQuanLy();
        KiemTraThangNam(thang, nam);
        var bayGio = dongHo.BayGio;
        if (nam > bayGio.Year || (nam == bayGio.Year && thang > bayGio.Month))
            throw new DuLieuKhongHopLeException("Kỳ báo cáo không được ở tương lai.", "BR-5.2", "Thang");

        var duLieu = (await repository.LayBaoCaoThangAsync(thang, nam, ct))
            .OrderByDescending(x => x.DoanhThu).ThenBy(x => x.MaChuyenBay, StringComparer.Ordinal).ToList();
        var tiLe = TinhTiLeLamTron100(duLieu.Select(x => x.DoanhThu).ToList());

        var danhSach = duLieu
            .Select((x, i) => new DongBaoCaoThangDto(x.MaChuyenBay, x.SoVe, x.DoanhThu, tiLe[i]))
            .ToList();

        return new KetQuaBaoCaoThang(
            thang,
            nam,
            danhSach,
            danhSach.Sum(x => x.SoVe),
            danhSach.Sum(x => x.DoanhThu),
            danhSach.Sum(x => x.TiLePhanTram),
            nam == bayGio.Year && thang == bayGio.Month ? bayGio : null);
    }

    public async Task<KetQuaBaoCaoNam> LapBaoCaoNamAsync(int nam, CancellationToken ct = default)
    {
        YeuCauQuanLy();
        KiemTraNam(nam);
        var bayGio = dongHo.BayGio;
        if (nam > bayGio.Year)
            throw new DuLieuKhongHopLeException("Kỳ báo cáo không được ở tương lai.", "BR-5.2", "Nam");

        var duLieu = await repository.LayBaoCaoNamAsync(nam, ct);
        var theoThang = duLieu.ToDictionary(x => x.Thang);

        var duLieu12Thang = Enumerable.Range(1, 12)
            .Select(thang => theoThang.TryGetValue(thang, out var dong)
                ? dong
                : new DuLieuBaoCaoNam(thang, 0, 0m))
            .ToList();

        var tiLe = TinhTiLeLamTron100(duLieu12Thang.Select(x => x.DoanhThu).ToList());

        var danhSach = duLieu12Thang
            .Select((x, i) => new DongBaoCaoNamDto(x.Thang, x.SoChuyenBay, x.DoanhThu, tiLe[i]))
            .ToList();

        return new KetQuaBaoCaoNam(
            nam,
            danhSach,
            danhSach.Sum(x => x.SoChuyenBay),
            danhSach.Sum(x => x.DoanhThu),
            danhSach.Sum(x => x.TiLePhanTram),
            nam == bayGio.Year ? bayGio : null);
    }

    public async Task<byte[]> XuatBaoCaoThangExcelAsync(int thang, int nam, CancellationToken ct = default) =>
        XuatBaoCaoHelper.XuatThangExcel(await LapBaoCaoThangAsync(thang, nam, ct));

    public async Task<byte[]> XuatBaoCaoNamExcelAsync(int nam, CancellationToken ct = default) =>
        XuatBaoCaoHelper.XuatNamExcel(await LapBaoCaoNamAsync(nam, ct));

    public async Task<byte[]> XuatBaoCaoThangPdfAsync(int thang, int nam, CancellationToken ct = default) =>
        XuatBaoCaoHelper.XuatThangPdf(await LapBaoCaoThangAsync(thang, nam, ct));

    public async Task<byte[]> XuatBaoCaoNamPdfAsync(int nam, CancellationToken ct = default) =>
        XuatBaoCaoHelper.XuatNamPdf(await LapBaoCaoNamAsync(nam, ct));

    /// <summary>
    /// Tính tỉ lệ phần trăm (2 chữ số thập phân) sao cho tổng đúng 100.00% khi có doanh thu &gt; 0
    /// theo BR-5.5: làm tròn từng dòng rồi dồn chênh lệch vào dòng có doanh thu lớn nhất.
    /// </summary>
    public static IReadOnlyList<decimal> TinhTiLeLamTron100(IReadOnlyList<decimal> giaTri)
    {
        if (giaTri.Count == 0)
        {
            return [];
        }

        var tong = giaTri.Sum();
        if (tong <= 0m)
        {
            return Enumerable.Repeat(0m, giaTri.Count).ToArray();
        }

        var tiLe = giaTri.Select(x => decimal.Round(x / tong * 100m, 2, MidpointRounding.AwayFromZero)).ToArray();
        var lonNhat = Enumerable.Range(0, giaTri.Count).OrderByDescending(i => giaTri[i]).First();
        tiLe[lonNhat] += 100m - tiLe.Sum();
        return tiLe;
    }

    private void YeuCauQuanLy()
    {
        if (!auth.DaDangNhap || auth.VaiTro != VaiTro.QuanLy)
            throw new KhongDuQuyenException(maQuyDinh: "BR-5.1");
    }

    private static void KiemTraThangNam(int thang, int nam)
    {
        if (thang < 1 || thang > 12)
        {
            throw new DuLieuKhongHopLeException("Tháng phải từ 1 đến 12.", tenTruong: "Thang");
        }

        KiemTraNam(nam);
    }

    private static void KiemTraNam(int nam)
    {
        if (nam < 2000 || nam > 2100)
        {
            throw new DuLieuKhongHopLeException("Năm không hợp lệ (2000 - 2100).", tenTruong: "Nam");
        }
    }
}
