using System.Data;
using System.Net;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.HeThong;
using AirlineBooking.Tests.DAL;
using static AirlineBooking.Tests.Http.GiaoDichHttpFixture;
using static AirlineBooking.Tests.Http.GiaoDichHttpTests;

namespace AirlineBooking.Tests.Http;

public sealed class Issue27HttpTests(GiaoDichHttpFixture fixture) : IClassFixture<GiaoDichHttpFixture>
{
    [DbFact]
    public Task BanVe_XemLaiDoiHang_KhongTruHanMucLuu() => ChuanBiKhongTruHanMucLuu("/ban-ve");

    [DbFact]
    public Task DatTruoc_XemLaiDoiHang_KhongTruHanMucLuu() => ChuanBiKhongTruHanMucLuu("/dat-ve");

    private async Task ChuanBiKhongTruHanMucLuu(string path)
    {
        await DoiThamSoAsync(TenThamSo.RateLimitTaiKhoanMoiPhut, 4);
        var cap = await fixture.TaoCapAsync(4);
        await ThemPhoThongAsync(cap.MaChuyenBay, 5);
        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using var nguoiDung = client;
        var trangNhap = await client.GetStringAsync(FormUrl(path, cap));
        var doiHang = TruongHanhKhach(cap);
        doiHang["YDinh"] = Id(trangNhap);
        doiHang["Buoc"] = "doi-hang-nhap";
        doiHang["MaHangGoiY"] = "HV2";
        using var doi = await GuiFormAsync(client, path, TokenGiaoDich(trangNhap), doiHang);
        Assert.Equal(HttpStatusCode.OK, doi.StatusCode);

        var cacLuotLuu = new List<Dictionary<string, string>>();
        foreach (var i in Enumerable.Range(1, 3))
        {
            var khach = TruongHanhKhach(cap);
            khach["CMND"] = $"01234567890{i}";
            cacLuotLuu.Add(await ChuanBi(client, path, cap, khach));
        }

        await DoiThamSoAsync(TenThamSo.RateLimitTaiKhoanMoiPhut, 2);
        using var quaHanMucChuanBi = await GuiFormAsync(client, path, TokenGiaoDich(trangNhap),
            new() { ["Buoc"] = "xem" });
        Assert.Equal(HttpStatusCode.TooManyRequests, quaHanMucChuanBi.StatusCode);
        for (var i = 0; i < cacLuotLuu.Count; i++)
        {
            using var kq = await GuiFormAsync(client, path, null, cacLuotLuu[i]);
            Assert.Equal(i < 2 ? HttpStatusCode.Found : HttpStatusCode.TooManyRequests, kq.StatusCode);
        }
        Assert.Equal(path == "/ban-ve" ? (2, 0) : (0, 2), await new GiaoDichHttpTests(fixture).DemChungTuAsync(cap));
    }

    [DbFact]
    public async Task BanVe_GheCuoiBiLaySauXem_ChiGoiYDeDoiSoat()
    {
        var cap = await fixture.TaoCapAsync(1);
        await ThemPhoThongAsync(cap.MaChuyenBay, 5);
        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using var nguoiXacNhanSau = client;
        var (clientTruoc, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using var nguoiXacNhanTruoc = clientTruoc;
        var khach = TruongHanhKhach(cap);
        khach["HoTenHanhKhach"] = "Khách cần đối soát";
        var luuSau = await ChuanBi(client, "/ban-ve", cap, khach);
        var luuTruoc = await ChuanBi(clientTruoc, "/ban-ve", cap);
        using var daGhi = await GuiFormAsync(clientTruoc, "/ban-ve", null, luuTruoc);
        Assert.Equal(HttpStatusCode.Found, daGhi.StatusCode);

        using var thieu = await GuiFormAsync(client, "/ban-ve", null, luuSau);
        Assert.Equal(HttpStatusCode.Conflict, thieu.StatusCode);
        var html = WebUtility.HtmlDecode(await thieu.Content.ReadAsStringAsync());
        Assert.Contains("Gợi ý hạng vé khác còn đủ ghế", html);
        Assert.Contains("Phổ thông (HV2)", html);
        Assert.Contains("Khách cần đối soát", html);
        Assert.Contains("không thu lại tiền", html);
        Assert.DoesNotContain("id=\"doi-hang\"", html);
        Assert.DoesNotContain("name=\"DaThu\"", html);
        Assert.DoesNotContain("name=\"YDinh\"", html);
        Assert.DoesNotContain("Chọn hạng này", html);
        using var lap = await GuiFormAsync(client, "/ban-ve", null, luuSau);
        Assert.Equal(HttpStatusCode.Gone, lap.StatusCode);
        Assert.Equal((1, 0), await new GiaoDichHttpTests(fixture).DemChungTuAsync(cap));
    }

    [DbFact]
    public async Task BanNhom_SauXemConGheNhungKhongDu_ChiGoiYHangDuCho()
    {
        var cap = await fixture.TaoCapAsync(2);
        await ThemPhoThongAsync(cap.MaChuyenBay, 3);
        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using var nguoiDung = client;
        var nhom = TruongHanhKhach(cap);
        nhom["SoKhach"] = "2";
        nhom["Ten2"] = "Khách thứ hai";
        nhom["Giay2"] = "012345678902";
        nhom["Sdt2"] = "0123456789";
        var luu = await ChuanBi(client, "/ban-ve", cap, nhom);
        await using var phien = fixture.TaoPhien();
        await using var sua = await phien.CreateCommandAsync(
            "UPDATE CT_HANGVE_CHUYENBAY SET SoGhe=1 WHERE MaChuyenBay=@Ma AND MaHangVe='HV1';");
        sua.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = cap.MaChuyenBay;
        Assert.Equal(1, await sua.ExecuteNonQueryAsync());

        using var thieu = await GuiFormAsync(client, "/ban-ve", null, luu);
        Assert.Equal(HttpStatusCode.Conflict, thieu.StatusCode);
        var html = WebUtility.HtmlDecode(await thieu.Content.ReadAsStringAsync());
        Assert.Contains("Chỉ còn 1 ghế cho 2 hành khách", html);
        Assert.Contains("Phổ thông (HV2)", html);
        Assert.Contains("Khách thứ hai", html);
        Assert.DoesNotContain("data-tv4-payment", html);
        Assert.DoesNotContain("id=\"doi-hang\"", html);
        Assert.Equal((0, 0), await new GiaoDichHttpTests(fixture).DemChungTuAsync(cap));
    }

    [DbFact]
    public async Task HetHanDat_HienSoNgayTheoQd3()
    {
        var cap = await fixture.TaoCapAsync(4);
        await using var phien = fixture.TaoPhien();
        await using var sua = await phien.CreateCommandAsync(
            """
            UPDATE CHUYENBAY SET NgayGioKhoiHanh=DATEADD(day, 1, DATEADD(hour, 7, SYSUTCDATETIME()))
            WHERE MaChuyenBay=@Ma;
            """);
        sua.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = cap.MaChuyenBay;
        Assert.Equal(1, await sua.ExecuteNonQueryAsync());
        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using var nguoiDung = client;
        var path = FormUrl("/dat-ve", cap);
        try
        {
            await DoiThamSoAsync(TenThamSo.SoNgayDatVeTruocToiThieu, 2);
            var html = WebUtility.HtmlDecode(await client.GetStringAsync(path));
            Assert.Contains("Chỉ được đặt trước chậm nhất 2 ngày trước ngày khởi hành.", html);
            Assert.DoesNotContain("name=\"YDinh\"", html);

            await DoiThamSoAsync(TenThamSo.SoNgayDatVeTruocToiThieu, 3);
            html = WebUtility.HtmlDecode(await client.GetStringAsync(path));
            Assert.Contains("Chỉ được đặt trước chậm nhất 3 ngày trước ngày khởi hành.", html);
        }
        finally
        {
            await DoiThamSoAsync(TenThamSo.SoNgayDatVeTruocToiThieu, 1);
        }
    }

    private async Task DoiThamSoAsync(string ten, int giaTri)
    {
        await using var phien = fixture.TaoPhien();
        await using var lenh = await phien.CreateCommandAsync("UPDATE THAMSO SET GiaTri=@GiaTri WHERE TenThamSo=@Ten;");
        lenh.Parameters.Add("@GiaTri", SqlDbType.Int).Value = giaTri;
        lenh.Parameters.Add("@Ten", SqlDbType.VarChar, 50).Value = ten;
        Assert.Equal(1, await lenh.ExecuteNonQueryAsync());
    }

    private async Task ThemPhoThongAsync(string chuyen, int soGhe)
    {
        await using var phien = fixture.TaoPhien();
        await using var lenh = await phien.CreateCommandAsync(
            "INSERT INTO CT_HANGVE_CHUYENBAY (MaChuyenBay, MaHangVe, SoGhe) VALUES (@Ma, 'HV2', @SoGhe);");
        lenh.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = chuyen;
        lenh.Parameters.Add("@SoGhe", SqlDbType.Int).Value = soGhe;
        Assert.Equal(1, await lenh.ExecuteNonQueryAsync());
    }
}
