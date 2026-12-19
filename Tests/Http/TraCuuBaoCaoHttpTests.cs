using System.Data;
using System.Net;
using System.Text.RegularExpressions;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.ThoiGian;
using AirlineBooking.Tests.DAL;

namespace AirlineBooking.Tests.Http;

public sealed class TraCuuBaoCaoHttpTests(GiaoDichHttpFixture fixture) : IClassFixture<GiaoDichHttpFixture>
{
    [DbFact]
    public async Task TraCuu_KhongLocHangVe_ChonHangTruocKhiMoBanDat()
    {
        var cap = await fixture.TaoCapAsync(10);
        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using (client)
        {
            var html = WebUtility.HtmlDecode(await client.GetStringAsync(
                $"/tra-cuu?maChuyenBay={cap.MaChuyenBay}&tuNgay=2060-01-01&denNgay=2060-01-31"));
            Assert.Contains("Chọn hạng vé", html);
            Assert.DoesNotContain($"href=\"/ban-ve?maChuyenBay={cap.MaChuyenBay}\"", html);
            var chiTiet = WebUtility.HtmlDecode(await client.GetStringAsync($"/tra-cuu/chi-tiet/{cap.MaChuyenBay}"));
            foreach (var controller in new[] { "ban-ve", "dat-ve" })
            {
                var lienKet = Regex.Match(chiTiet, "href=\"(/" + controller + "\\?[^\"]+)\"");
                Assert.True(lienKet.Success);
                Assert.Contains("maHangVe=HV1", lienKet.Groups[1].Value);
                using var form = await client.GetAsync(lienKet.Groups[1].Value);
                Assert.Equal(HttpStatusCode.OK, form.StatusCode);
            }
        }
    }

    [DbFact]
    public async Task BaoCao_XemVaBonDuongXuat_ChanNhanVien403()
    {
        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using (client)
        {
            foreach (var path in new[] { "/bao-cao", "/bao-cao/xuat-excel", "/bao-cao/xuat-pdf",
                         "/bao-cao/xuat-excel?loai=TheoNam", "/bao-cao/xuat-pdf?loai=TheoNam" })
            {
                using var response = await client.GetAsync(path);
                Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            }
        }
    }

    [DbFact]
    public async Task TrangChu_QuanLy_CoHaiLinkBaoCaoVaQuyDinhRieng()
    {
        var (client, _) = await fixture.DangNhapAsync(VaiTro.QuanLy);
        using (client)
        {
            var html = WebUtility.HtmlDecode(await client.GetStringAsync("/"));
            Assert.Matches("href=\"/bao-cao\"[^>]*>Lập báo cáo</a>", html);
            Assert.Contains("href=\"/quy-dinh\"", html);
        }
    }

    [DbFact]
    public async Task TraCuu_NhanVienBanVeXemChiTietVaGiuHangVe_KhongCanQuyenLichBay()
    {
        var cap = await fixture.TaoCapAsync(10);
        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using (client)
        {
            var html = WebUtility.HtmlDecode(await client.GetStringAsync($"/tra-cuu/chi-tiet/{cap.MaChuyenBay}"));
            Assert.Contains("Ghế theo hạng vé", html);
            Assert.Contains("maHangVe=HV1", html);
            Assert.Contains("Bán vé", html);
            Assert.Contains("Đặt vé", html);
            using var lich = await client.GetAsync("/chuyen-bay");
            Assert.Equal(HttpStatusCode.Forbidden, lich.StatusCode);
        }
    }

    [DbFact]
    public async Task TraCuu_QuaHanDatNhungChuaKhoiHanh_ChiBatBanVe()
    {
        var cap = await fixture.TaoCapAsync(10);
        await using (var phien = fixture.TaoPhien())
        await using (var cmd = await phien.CreateCommandAsync("UPDATE CHUYENBAY SET NgayGioKhoiHanh = @Gio WHERE MaChuyenBay = @Ma;"))
        {
            cmd.Parameters.Add("@Gio", SqlDbType.DateTime2).Value = new DongHoVietNam(TimeProvider.System).BayGio.AddHours(1);
            cmd.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = cap.MaChuyenBay;
            await cmd.ExecuteNonQueryAsync();
        }
        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using (client)
        {
            var html = WebUtility.HtmlDecode(await client.GetStringAsync($"/tra-cuu?maChuyenBay={cap.MaChuyenBay}&maHangVe=HV1"));
            Assert.Contains($"/ban-ve?maChuyenBay={cap.MaChuyenBay}", html);
            Assert.DoesNotContain($"/dat-ve?maChuyenBay={cap.MaChuyenBay}", html);
            Assert.Contains("Không thể đặt", html);
        }
    }

    [DbFact]
    public async Task BaoCao_XuatDungKyVaContentType_ChanKyTuongLai()
    {
        var (client, _) = await fixture.DangNhapAsync(VaiTro.QuanLy);
        using (client)
        {
            var html = await client.GetStringAsync("/bao-cao?thang=1&nam=2025");
            Assert.Contains("formaction=\"/bao-cao/xuat-excel\"", html);
            Assert.Contains("formaction=\"/bao-cao/xuat-pdf\"", html);
            foreach (var loai in new[] { "TheoThang", "TheoNam" })
                foreach (var dinhDang in new[] { "excel", "pdf" })
                {
                    using var response = await client.GetAsync($"/bao-cao/xuat-{dinhDang}?loai={loai}&thang=1&nam=2025");
                    Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                    Assert.Equal(dinhDang == "pdf" ? "application/pdf" : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        response.Content.Headers.ContentType!.MediaType);
                    Assert.Contains("2025", response.Content.Headers.ContentDisposition!.ToString());
                    using var tuongLai = await client.GetAsync($"/bao-cao/xuat-{dinhDang}?loai={loai}&thang=12&nam=2100");
                    Assert.Equal(HttpStatusCode.BadRequest, tuongLai.StatusCode);
                }
        }
    }
}
