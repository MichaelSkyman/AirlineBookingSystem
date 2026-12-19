using System.Text;
using AirlineBooking.BLL.BaoCao;
using AirlineBooking.Common.Loi;
using AirlineBooking.Common.BaoMat;
using ClosedXML.Excel;
using AirlineBooking.DAL.BaoCao;

namespace AirlineBooking.Tests.BLL;

public class BaoCaoServiceTests
{
    private static readonly DongHoGia DongHo = new() { BayGio = new DateTime(2026, 12, 16, 10, 0, 0) };
    private static readonly AuthGia QuanLy = new() { MaNguoiDung = 1, VaiTro = VaiTro.QuanLy };
    private sealed class BaoCaoRepositoryGia(
        IReadOnlyList<DuLieuBaoCaoThang>? thang = null,
        IReadOnlyList<DuLieuBaoCaoNam>? nam = null) : IBaoCaoRepository
    {
        public Task<IReadOnlyList<DuLieuBaoCaoThang>> LayBaoCaoThangAsync(
            int thangSo, int namSo, CancellationToken ct = default) =>
            Task.FromResult(thang ?? []);

        public Task<IReadOnlyList<DuLieuBaoCaoNam>> LayBaoCaoNamAsync(
            int namSo, CancellationToken ct = default) =>
            Task.FromResult(nam ?? []);
    }

    [Fact]
    public void TinhTiLeLamTron100_ChiaDeuBaPhan_TongBang100()
    {
        var tiLe = BaoCaoService.TinhTiLeLamTron100([100m, 100m, 100m]);

        Assert.Equal(3, tiLe.Count);
        Assert.Equal(100m, tiLe.Sum());
        Assert.Equal(33.34m, tiLe[0]);
        Assert.Equal(33.33m, tiLe[1]);
        Assert.Equal(33.33m, tiLe[2]);
    }

    [Fact]
    public void TinhTiLeLamTron100_TongDoanhThuBang0_TatCaBang0()
    {
        var tiLe = BaoCaoService.TinhTiLeLamTron100([0m, 0m, 0m]);

        Assert.All(tiLe, x => Assert.Equal(0m, x));
    }

    [Fact]
    public async Task LapBaoCaoNam_Du12ThangKeCaThang0DoanhThu()
    {
        var repo = new BaoCaoRepositoryGia(nam:
        [
            new DuLieuBaoCaoNam(3, 2, 1000000m),
            new DuLieuBaoCaoNam(12, 4, 3000000m),
        ]);
        var service = new BaoCaoService(repo, DongHo, QuanLy);

        var ketQua = await service.LapBaoCaoNamAsync(2026);

        Assert.Equal(12, ketQua.DanhSach.Count);
        Assert.Equal(6, ketQua.TongSoChuyenBay);
        Assert.Equal(4000000m, ketQua.TongDoanhThu);
        Assert.Equal(100m, ketQua.TongTiLe);
        Assert.Equal(0m, ketQua.DanhSach[0].DoanhThu);
        Assert.Equal(0m, ketQua.DanhSach[0].TiLePhanTram);
        Assert.Equal(25m, ketQua.DanhSach[2].TiLePhanTram);
        Assert.Equal(75m, ketQua.DanhSach[11].TiLePhanTram);
    }

    [Fact]
    public async Task XuatExcelVaPdf_TaoFileHopLe()
    {
        var repo = new BaoCaoRepositoryGia(
            thang: [new DuLieuBaoCaoThang("VN101", 5, 5000000m), new DuLieuBaoCaoThang("VN102", 0, 0m)],
            nam: [new DuLieuBaoCaoNam(12, 2, 5000000m)]);
        var service = new BaoCaoService(repo, DongHo, QuanLy);

        var excelThang = await service.XuatBaoCaoThangExcelAsync(12, 2026);
        var excelNam = await service.XuatBaoCaoNamExcelAsync(2026);
        var pdfThang = await service.XuatBaoCaoThangPdfAsync(12, 2026);
        var pdfNam = await service.XuatBaoCaoNamPdfAsync(2026);

        Assert.True(excelThang.Length > 1000);
        Assert.True(excelNam.Length > 1000);
        Assert.Equal("PK", Encoding.ASCII.GetString(excelThang, 0, 2));
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfThang, 0, 5));
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfNam, 0, 5));

        var thuMuc = Environment.GetEnvironmentVariable("AIRLINE_TV2_ARTIFACTS");
        if (!string.IsNullOrWhiteSpace(thuMuc))
        {
            Directory.CreateDirectory(thuMuc);
            await File.WriteAllBytesAsync(Path.Combine(thuMuc, "BM5.1.xlsx"), excelThang);
            await File.WriteAllBytesAsync(Path.Combine(thuMuc, "BM5.2.xlsx"), excelNam);
            await File.WriteAllBytesAsync(Path.Combine(thuMuc, "BM5.1.pdf"), pdfThang);
            await File.WriteAllBytesAsync(Path.Combine(thuMuc, "BM5.2.pdf"), pdfNam);
        }
    }

    [Theory]
    [InlineData(0, 2026)]
    [InlineData(13, 2026)]
    [InlineData(12, 1999)]
    [InlineData(12, 2101)]
    public async Task ThangHoacNamKhongHopLe_NemDuLieuKhongHopLe(int thang, int nam)
    {
        var service = new BaoCaoService(new BaoCaoRepositoryGia(), DongHo, QuanLy);

        await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => service.LapBaoCaoThangAsync(thang, nam));
    }

    [Fact]
    public void TinhTiLeLamTron100_DanhSachRong_TraMangRong()
    {
        Assert.Empty(BaoCaoService.TinhTiLeLamTron100([]));
    }

    [Fact]
    public void TinhTiLeLamTron100_CoChuyen0DoanhThu_KhongDuocCongPhanDu()
    {
        var tiLe = BaoCaoService.TinhTiLeLamTron100([0m, 1000000m, 2000000m, 0m]);

        Assert.Equal(0m, tiLe[0]);
        Assert.Equal(0m, tiLe[3]);
        Assert.Equal(100m, tiLe.Sum());
        Assert.Equal(33.33m, tiLe[1]);
        Assert.Equal(66.67m, tiLe[2]);
    }

    [Fact]
    public async Task LapBaoCaoNam_KhongCoDoanhThu_VanDu12ThangVaTong0()
    {
        var service = new BaoCaoService(new BaoCaoRepositoryGia(), DongHo, QuanLy);

        var ketQua = await service.LapBaoCaoNamAsync(2026);

        Assert.Equal(12, ketQua.DanhSach.Count);
        Assert.Equal(0, ketQua.TongSoChuyenBay);
        Assert.Equal(0m, ketQua.TongDoanhThu);
        Assert.Equal(0m, ketQua.TongTiLe);
    }

    [Fact]
    public async Task LapBaoCaoThang_CoChuyen0Ve_TinhTongVaTiLe100()
    {
        var repo = new BaoCaoRepositoryGia(thang:
        [
            new DuLieuBaoCaoThang("VN101", 2, 1000000m),
            new DuLieuBaoCaoThang("VN102", 0, 0m),
            new DuLieuBaoCaoThang("VN103", 1, 2000000m),
        ]);
        var service = new BaoCaoService(repo, DongHo, QuanLy);

        var ketQua = await service.LapBaoCaoThangAsync(12, 2026);

        Assert.Equal(3, ketQua.DanhSach.Count);
        Assert.Equal(3, ketQua.TongSoVe);
        Assert.Equal(3000000m, ketQua.TongDoanhThu);
        Assert.Equal(100m, ketQua.TongTiLe);
        Assert.Equal(0m, ketQua.DanhSach.Single(x => x.MaChuyenBay == "VN102").TiLePhanTram);
    }

    [Fact]
    public void LamTron_BuChenhLechAmVaDuongVaoDongDoanhThuLonNhat()
    {
        Assert.Equal(new[] { 16.67m, 16.67m, 66.66m }, BaoCaoService.TinhTiLeLamTron100([1m, 1m, 4m]));
        Assert.Equal(new[] { 14.29m, 14.29m, 71.42m }, BaoCaoService.TinhTiLeLamTron100([1m, 1m, 5m]));
    }

    [Fact]
    public async Task KyHienTai_CoGhiChuTamTinh_KyCuKhongCo()
    {
        var service = new BaoCaoService(new BaoCaoRepositoryGia(), DongHo, QuanLy);
        Assert.Equal(DongHo.BayGio, (await service.LapBaoCaoThangAsync(12, 2026)).TamTinhDen);
        Assert.Equal(DongHo.BayGio, (await service.LapBaoCaoNamAsync(2026)).TamTinhDen);
        Assert.Null((await service.LapBaoCaoThangAsync(11, 2026)).TamTinhDen);
        Assert.Null((await service.LapBaoCaoNamAsync(2025)).TamTinhDen);
    }

    [Fact]
    public async Task KyTuongLai_BiChanTrenCaXemVaBonDuongXuat()
    {
        var service = new BaoCaoService(new BaoCaoRepositoryGia(), DongHo, QuanLy);
        Func<Task>[] hanhDong =
        [
            () => service.LapBaoCaoThangAsync(1, 2027), () => service.LapBaoCaoNamAsync(2027),
            () => service.XuatBaoCaoThangExcelAsync(1, 2027), () => service.XuatBaoCaoNamExcelAsync(2027),
            () => service.XuatBaoCaoThangPdfAsync(1, 2027), () => service.XuatBaoCaoNamPdfAsync(2027),
        ];
        foreach (var lam in hanhDong)
            Assert.Equal("BR-5.2", (await Assert.ThrowsAsync<DuLieuKhongHopLeException>(lam)).MaQuyDinh);
    }

    [Theory]
    [InlineData(VaiTro.NhanVienBanVe)]
    [InlineData(VaiTro.NhanVienDieuHanh)]
    [InlineData(VaiTro.QuanTriHeThong)]
    [InlineData(null)]
    public async Task NgoaiQuanLy_KhongDuocXemHayXuatBaoCao(string? vaiTro)
    {
        var service = new BaoCaoService(new BaoCaoRepositoryGia(), DongHo, new AuthGia { MaNguoiDung = vaiTro is null ? null : 1, VaiTro = vaiTro });
        Assert.Equal("BR-5.1", (await Assert.ThrowsAsync<KhongDuQuyenException>(() => service.LapBaoCaoNamAsync(2026))).MaQuyDinh);
        await Assert.ThrowsAsync<KhongDuQuyenException>(() => service.XuatBaoCaoThangExcelAsync(12, 2026));
        await Assert.ThrowsAsync<KhongDuQuyenException>(() => service.XuatBaoCaoThangPdfAsync(12, 2026));
    }

    [Fact]
    public async Task Excel_DungKyThuTuSoLieuTongVaThietLapIn()
    {
        var service = new BaoCaoService(new BaoCaoRepositoryGia(
            thang: [new("VN001", 1, 1_000_000m), new("VN002", 2, 2_000_000m), new("VN003", 0, 0m)],
            nam: [new(12, 3, 3_000_000m)]), DongHo, QuanLy);
        using var thang = new XLWorkbook(new MemoryStream(await service.XuatBaoCaoThangExcelAsync(12, 2026)));
        var ws = thang.Worksheet(1);
        Assert.Contains("12/2026", ws.Cell(1, 1).GetString());
        Assert.Contains("16/12/2026", ws.Cell(2, 1).GetString());
        Assert.Equal("VN002", ws.Cell(4, 2).GetString());
        Assert.Equal(2_000_000m, ws.Cell(4, 4).GetValue<decimal>());
        Assert.Equal(66.67m, ws.Cell(4, 5).GetValue<decimal>());
        Assert.Equal(0m, ws.Cell(6, 4).GetValue<decimal>());
        Assert.Equal(3_000_000m, ws.Cell(7, 4).GetValue<decimal>());
        Assert.Equal(100m, ws.Cell(7, 5).GetValue<decimal>());
        Assert.Equal("#,##0", ws.Cell(4, 4).Style.NumberFormat.Format);
        Assert.Equal("0.00", ws.Cell(4, 5).Style.NumberFormat.Format);
        Assert.Equal(1, ws.PageSetup.PagesWide);
        Assert.NotEmpty(ws.PageSetup.PrintAreas);
        Assert.Equal(3, ws.PageSetup.LastRowToRepeatAtTop);
        using var nam = new XLWorkbook(new MemoryStream(await service.XuatBaoCaoNamExcelAsync(2026)));
        var wy = nam.Worksheet(1);
        Assert.Equal("Tháng 1", wy.Cell(4, 2).GetString());
        Assert.Equal("Tháng 12", wy.Cell(15, 2).GetString());
        Assert.Equal(0m, wy.Cell(4, 4).GetValue<decimal>());
        Assert.Equal(3_000_000m, wy.Cell(15, 4).GetValue<decimal>());
        Assert.Equal(3_000_000m, wy.Cell(16, 4).GetValue<decimal>());
    }

    [Fact]
    public async Task BaoCaoNhieuDongVaKyRong_XuatDuocVaGiuTong()
    {
        var duLieu = Enumerable.Range(1, 90).Select(i => new DuLieuBaoCaoThang($"VN{i:000}", 1, i * 1_000_000m)).ToList();
        var service = new BaoCaoService(new BaoCaoRepositoryGia(thang: duLieu), DongHo, QuanLy);
        var excel = await service.XuatBaoCaoThangExcelAsync(12, 2026);
        var pdf = await service.XuatBaoCaoThangPdfAsync(12, 2026);
        using var wb = new XLWorkbook(new MemoryStream(excel));
        Assert.Equal(4_095_000_000m, wb.Worksheet(1).Cell(94, 4).GetValue<decimal>());
        Assert.Equal(100m, wb.Worksheet(1).Cell(94, 5).GetValue<decimal>());
        var rong = new BaoCaoService(new BaoCaoRepositoryGia(), DongHo, QuanLy);
        using var wbRong = new XLWorkbook(new MemoryStream(await rong.XuatBaoCaoThangExcelAsync(11, 2026)));
        Assert.Equal(0m, wbRong.Worksheet(1).Cell(4, 4).GetValue<decimal>());
        var pdfRong = await rong.XuatBaoCaoThangPdfAsync(11, 2026);
        var thuMuc = Environment.GetEnvironmentVariable("AIRLINE_TV2_ARTIFACTS");
        if (!string.IsNullOrWhiteSpace(thuMuc))
        {
            Directory.CreateDirectory(thuMuc);
            await File.WriteAllBytesAsync(Path.Combine(thuMuc, "BM5.1-nhieu-dong.pdf"), pdf);
            await File.WriteAllBytesAsync(Path.Combine(thuMuc, "BM5.1-rong.pdf"), pdfRong);
        }
    }
}
