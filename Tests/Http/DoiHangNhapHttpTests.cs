using System.Data;
using System.Net;
using System.Text.RegularExpressions;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Tests.DAL;
using static AirlineBooking.Tests.Http.GiaoDichHttpFixture;
using static AirlineBooking.Tests.Http.GiaoDichHttpTests;

namespace AirlineBooking.Tests.Http;

public sealed class DoiHangNhapHttpTests(GiaoDichHttpFixture fixture) : IClassFixture<GiaoDichHttpFixture>
{
    [DbFact]
    public Task BanVe_DoiHangTruocKhiNhapXong() => DoiHangTruocKhiNhapXong("/ban-ve");

    [DbFact]
    public Task DatTruoc_DoiHangTruocKhiNhapXong() => DoiHangTruocKhiNhapXong("/dat-ve");

    [DbFact]
    public Task BanVe_HangGoiYVuaThieuGhe_409CapNhatGoiYVaGiuKhach() => HangGoiYVuaThieuGhe("/ban-ve");

    [DbFact]
    public Task DatTruoc_HangGoiYVuaThieuGhe_409CapNhatGoiYVaGiuKhach() => HangGoiYVuaThieuGhe("/dat-ve");

    private async Task HangGoiYVuaThieuGhe(string path)
    {
        var cap = await fixture.TaoCapAsync(2);
        await using var phien = fixture.TaoPhien();
        await using (var lenh = await phien.CreateCommandAsync(
            """
            INSERT INTO HANGVE (MaHangVe, TenHangVe, TiLeDonGia, TrangThai)
            VALUES (@Hang, CONCAT(N'Hạng kiểm thử ', @Hang), 110, 1);
            INSERT INTO CT_HANGVE_CHUYENBAY (MaChuyenBay, MaHangVe, SoGhe)
            VALUES (@Ma, 'HV2', 5), (@Ma, @Hang, 6);
            """))
        {
            lenh.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = cap.MaChuyenBay;
            lenh.Parameters.Add("@Hang", SqlDbType.VarChar, 10).Value = cap.MaChuyenBay;
            await lenh.ExecuteNonQueryAsync();
        }

        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using var nguoiDung = client;
        var trang = await client.GetStringAsync(FormUrl(path, cap));
        Assert.Contains("data-tv4-fare-seats=\"5\"", KhoiGoiY(trang, "HV2"));
        Assert.Contains("data-tv4-fare-seats=\"6\"", KhoiGoiY(trang, cap.MaChuyenBay));
        var form = TruongHanhKhach(cap);
        form["CMND"] = "";
        form["SoKhach"] = "3";
        form["Ten2"] = "Khách nhập dở";
        form["YDinh"] = Id(trang);
        form["Buoc"] = "doi-hang-nhap";
        form["MaHangGoiY"] = "HV2";
        if (path == "/ban-ve") form["ThanhToan"] = "CASH";

        await using (var lenh = await phien.CreateCommandAsync(
            """
            UPDATE CT_HANGVE_CHUYENBAY
            SET SoGhe = CASE MaHangVe WHEN 'HV1' THEN 1 WHEN 'HV2' THEN 2 ELSE 4 END
            WHERE MaChuyenBay = @Ma;
            """))
        {
            lenh.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = cap.MaChuyenBay;
            Assert.Equal(3, await lenh.ExecuteNonQueryAsync());
        }

        using var xungDot = await GuiFormAsync(client, path, TokenGiaoDich(trang), new(form));
        Assert.Equal(HttpStatusCode.Conflict, xungDot.StatusCode);
        var html = await xungDot.Content.ReadAsStringAsync();
        Assert.Contains("Hạng vừa chọn không đủ chỗ", WebUtility.HtmlDecode(html));
        Assert.Contains("Khách nhập dở", WebUtility.HtmlDecode(html));
        Assert.Contains("name=\"MaHangVe\" value=\"HV1\"", html);
        Assert.Equal(form["YDinh"], Id(html));
        Assert.DoesNotContain("value=\"luu\"", html);
        Assert.Equal((0, 0), await new GiaoDichHttpTests(fixture).DemChungTuAsync(cap));
        var hv2 = KhoiGoiY(html, "HV2");
        Assert.Contains("data-tv4-fare-seats=\"2\"", hv2);
        Assert.Contains("hidden=\"hidden\"", hv2);
        Assert.Contains("data-tv4-capacity=\"1\"", html);
        var conGhe = KhoiGoiY(html, cap.MaChuyenBay);
        Assert.Contains("data-tv4-fare-seats=\"4\"", conGhe);
        Assert.DoesNotContain("hidden", conGhe);

        using var doiLai = await GuiFormAsync(client, path, TokenGiaoDich(html),
            new(form) { ["MaHangGoiY"] = cap.MaChuyenBay });
        Assert.Equal(HttpStatusCode.OK, doiLai.StatusCode);
        var daDoi = await doiLai.Content.ReadAsStringAsync();
        Assert.Contains($"name=\"MaHangVe\" value=\"{cap.MaChuyenBay}\"", daDoi);
        Assert.Contains("Khách nhập dở", WebUtility.HtmlDecode(daDoi));
        Assert.DoesNotContain("value=\"luu\"", daDoi);
        Assert.Equal((0, 0), await new GiaoDichHttpTests(fixture).DemChungTuAsync(cap));
    }

    private static string KhoiGoiY(string html, string maHang)
    {
        var block = Regex.Match(html,
            $"""<div data-tv4-fare-seats="[^"]+"[^>]*>\s*<button\b[^>]*data-tv4-switch="{Regex.Escape(maHang)}"[^>]*>""");
        Assert.True(block.Success, $"Không tìm thấy gợi ý cho hạng {maHang}.");
        return block.Value;
    }

    private async Task DoiHangTruocKhiNhapXong(string path)
    {
        var cap = await fixture.TaoCapAsync(2);
        await using var phien = fixture.TaoPhien();
        await using var lenh = await phien.CreateCommandAsync(
            "INSERT INTO CT_HANGVE_CHUYENBAY (MaChuyenBay, MaHangVe, SoGhe) VALUES (@Ma, 'HV2', 5);");
        lenh.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = cap.MaChuyenBay;
        await lenh.ExecuteNonQueryAsync();

        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using var nguoiDung = client;
        var trang = await client.GetStringAsync(FormUrl(path, cap));
        Assert.Contains("Sân bay kiểm thử đi", WebUtility.HtmlDecode(trang));
        Assert.Contains("Sân bay kiểm thử đến", WebUtility.HtmlDecode(trang));
        Assert.Contains("data-tv4-switch=\"HV2\"", trang);
        var token = TokenGiaoDich(trang);
        var form = TruongHanhKhach(cap);
        form["CMND"] = "";
        form["SoKhach"] = "3";
        form["Ten2"] = "Khách mẫu thứ hai";
        form["YDinh"] = Id(trang);
        form["Buoc"] = "doi-hang-nhap";
        form["MaHangGoiY"] = "HV2";

        using var thieuCsrf = await GuiFormAsync(client, path, null, new(form));
        Assert.Equal(HttpStatusCode.BadRequest, thieuCsrf.StatusCode);
        using var coThuTien = await GuiFormAsync(client, path, token, new(form) { ["DaThu"] = "co" });
        Assert.Equal(HttpStatusCode.BadRequest, coThuTien.StatusCode);
        using var doi = await GuiFormAsync(client, path, token, new(form));
        Assert.Equal(HttpStatusCode.OK, doi.StatusCode);
        var trangMoi = await doi.Content.ReadAsStringAsync();
        Assert.Contains("name=\"MaHangVe\" value=\"HV2\"", trangMoi);
        Assert.Contains("Khách mẫu thứ hai", WebUtility.HtmlDecode(trangMoi));
        Assert.DoesNotContain("value=\"luu\"", trangMoi);
        Assert.NotEmpty(Id(trangMoi));
        Assert.NotEqual(Id(trang), Id(trangMoi));
        using var doiLap = await GuiFormAsync(client, path, token, new(form));
        Assert.Equal(HttpStatusCode.Gone, doiLap.StatusCode);
        Assert.Equal((0, 0), await new GiaoDichHttpTests(fixture).DemChungTuAsync(cap));
    }
}
