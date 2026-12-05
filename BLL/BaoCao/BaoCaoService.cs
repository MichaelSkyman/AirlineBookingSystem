using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Loi;
using AirlineBooking.DAL.BaoCao;

namespace AirlineBooking.BLL.BaoCao;

public sealed class BaoCaoService(IBaoCaoRepository repository) : IBaoCaoService
{
    public async Task<KetQuaBaoCaoThang> LapBaoCaoThangAsync(int thang, int nam, CancellationToken ct = default)
    {
        KiemTraThangNam(thang, nam);

        var duLieu = await repository.LayBaoCaoThangAsync(thang, nam, ct);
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
            danhSach.Sum(x => x.TiLePhanTram));
    }

    public async Task<KetQuaBaoCaoNam> LapBaoCaoNamAsync(int nam, CancellationToken ct = default)
    {
        KiemTraNam(nam);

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
            danhSach.Sum(x => x.TiLePhanTram));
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
    /// bằng phương pháp phần dư lớn nhất (Largest Remainder / Hamilton).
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

        // Quy đổi sang đơn vị 0.01% (100.00% = 10000 điểm cơ sở).
        var diemCoSo = new int[giaTri.Count];
        var phanDu = new (int ViTri, decimal Du)[giaTri.Count];

        for (var i = 0; i < giaTri.Count; i++)
        {
            if (giaTri[i] <= 0m)
            {
                diemCoSo[i] = 0;
                phanDu[i] = (i, -1m);
                continue;
            }

            var chinhXac = giaTri[i] * 10000m / tong;
            var san = (int)Math.Floor(chinhXac);
            diemCoSo[i] = san;
            phanDu[i] = (i, chinhXac - san);
        }

        var thieu = 10000 - diemCoSo.Sum();
        if (thieu > 0)
        {
            var thuTuBu = phanDu
                .Where(x => x.Du >= 0m)
                .OrderByDescending(x => x.Du)
                .ThenBy(x => x.ViTri)
                .Take(thieu);

            foreach (var muc in thuTuBu)
            {
                diemCoSo[muc.ViTri]++;
            }
        }

        return diemCoSo.Select(d => d / 100m).ToArray();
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
