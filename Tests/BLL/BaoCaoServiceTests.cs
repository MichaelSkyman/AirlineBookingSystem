using System.Text;
using AirlineBooking.BLL.BaoCao;
using AirlineBooking.Common.Loi;
using AirlineBooking.DAL.BaoCao;

namespace AirlineBooking.Tests.BLL;

public class BaoCaoServiceTests
{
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
        var service = new BaoCaoService(repo);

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
        var service = new BaoCaoService(repo);

        var excelThang = await service.XuatBaoCaoThangExcelAsync(12, 2026);
        var excelNam = await service.XuatBaoCaoNamExcelAsync(2026);
        var pdfThang = await service.XuatBaoCaoThangPdfAsync(12, 2026);
        var pdfNam = await service.XuatBaoCaoNamPdfAsync(2026);

        Assert.True(excelThang.Length > 1000);
        Assert.True(excelNam.Length > 1000);
        Assert.Equal("PK", Encoding.ASCII.GetString(excelThang, 0, 2));
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfThang, 0, 5));
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfNam, 0, 5));
    }

    [Theory]
    [InlineData(0, 2026)]
    [InlineData(13, 2026)]
    [InlineData(12, 1999)]
    [InlineData(12, 2101)]
    public async Task ThangHoacNamKhongHopLe_NemDuLieuKhongHopLe(int thang, int nam)
    {
        var service = new BaoCaoService(new BaoCaoRepositoryGia());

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
        var service = new BaoCaoService(new BaoCaoRepositoryGia());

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
        var service = new BaoCaoService(repo);

        var ketQua = await service.LapBaoCaoThangAsync(12, 2026);

        Assert.Equal(3, ketQua.DanhSach.Count);
        Assert.Equal(3, ketQua.TongSoVe);
        Assert.Equal(3000000m, ketQua.TongDoanhThu);
        Assert.Equal(100m, ketQua.TongTiLe);
        Assert.Equal(0m, ketQua.DanhSach[1].TiLePhanTram);
    }
}
