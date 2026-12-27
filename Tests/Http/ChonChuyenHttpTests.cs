using System.Net;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Tests.DAL;

namespace AirlineBooking.Tests.Http;

public sealed class ChonChuyenHttpTests(GiaoDichHttpFixture fixture) : IClassFixture<GiaoDichHttpFixture>
{
    [DbFact]
    public async Task HetHang_GoiYHangKhac_DungNghiepVuVaKhongCapIntentCu()
    {
        var cap = await fixture.TaoCapAsync(0);
        await using var db = fixture.TaoPhien();
        await using var cmd = await db.CreateCommandAsync(
            "INSERT CT_HANGVE_CHUYENBAY (MaChuyenBay,MaHangVe,SoGhe) VALUES (@Ma,'HV2',3);");
        cmd.Parameters.Add("@Ma", System.Data.SqlDbType.VarChar, 10).Value = cap.MaChuyenBay;
        await cmd.ExecuteNonQueryAsync();
        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using var user = client;
        foreach (var path in new[] { "/ban-ve", "/dat-ve" })
        {
            var url = $"{path}?maChuyenBay={cap.MaChuyenBay}&maHangVe=HV1";
            var html = WebUtility.HtmlDecode(await user.GetStringAsync(url));
            Assert.Contains("Gợi ý hạng vé khác còn đủ ghế", html);
            Assert.Contains("Phổ thông", html);
            Assert.Contains("3 ghế", html);
            Assert.Contains("Không đủ ghế hạng", html);
            Assert.Contains("Tổng dự kiến (1 khách)", html);
            GiaoDichHttpTests.KiemTraTienTrinh(html, 1);
            Assert.Contains($"{path}?maChuyenBay={cap.MaChuyenBay}&maHangVe=HV2", html);
            Assert.DoesNotContain("name=\"YDinh\"", html);
            var moi = await user.GetStringAsync(url.Replace("HV1", "HV2"));
            Assert.Contains("name=\"YDinh\"", moi);
        }

        // Hạng thay thế ngừng hoạt động không được gợi ý.
        cmd.CommandText = "UPDATE HANGVE SET TrangThai=0 WHERE MaHangVe='HV2';";
        await cmd.ExecuteNonQueryAsync();
        try
        {
            foreach (var path in new[] { "/ban-ve", "/dat-ve" })
            {
                var html = WebUtility.HtmlDecode(await user.GetStringAsync(
                    $"{path}?maChuyenBay={cap.MaChuyenBay}&maHangVe=HV1"));
                Assert.DoesNotContain("Gợi ý hạng vé khác còn đủ ghế", html);
                Assert.DoesNotContain("name=\"YDinh\"", html);
            }
        }
        finally
        {
            cmd.CommandText = "UPDATE HANGVE SET TrangThai=1 WHERE MaHangVe='HV2';";
            await cmd.ExecuteNonQueryAsync();
        }
        Assert.Equal((0, 0), await new GiaoDichHttpTests(fixture).DemChungTuAsync(cap));
    }

    [DbFact]
    public async Task NhomThieuGhe_GoiYHangDuGhe_TruocThuTien()
    {
        var cap = await fixture.TaoCapAsync(1);
        await using var db = fixture.TaoPhien();
        await using var cmd = await db.CreateCommandAsync(
            "INSERT CT_HANGVE_CHUYENBAY (MaChuyenBay,MaHangVe,SoGhe) VALUES (@Ma,'HV2',3);");
        cmd.Parameters.Add("@Ma", System.Data.SqlDbType.VarChar, 10).Value = cap.MaChuyenBay;
        await cmd.ExecuteNonQueryAsync();
        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using var user = client;
        foreach (var path in new[] { "/ban-ve", "/dat-ve" })
        {
            var html = await user.GetStringAsync(GiaoDichHttpTests.FormUrl(path,cap));
            var form = GiaoDichHttpTests.TruongHanhKhach(cap);
            form["YDinh"] = GiaoDichHttpTests.Id(html);
            form["Buoc"] = "xem";
            form["SoKhach"] = "2";
            form["Ten2"] = "Khách Hai";
            form["Giay2"] = "000000002";
            form["Sdt2"] = "0900000000";
            if (path == "/ban-ve") form["ThanhToan"] = "CASH";
            using var res = await GiaoDichHttpFixture.GuiFormAsync(user,path,GiaoDichHttpTests.TokenGiaoDich(html),form);
            Assert.Equal(HttpStatusCode.Conflict,res.StatusCode);
            var noiDung = await GiaoDichHttpTests.DocHtmlAsync(res);
            Assert.Contains("Gợi ý hạng vé khác còn đủ ghế",noiDung);
            Assert.Contains("Khách Hai",noiDung);
            Assert.Contains("Tổng dự kiến (2 khách)", noiDung);
            Assert.Contains("Thiếu", noiDung);
            Assert.Contains("form=\"doi-hang\"", noiDung);
            GiaoDichHttpTests.KiemTraTienTrinh(noiDung, 1);
            Assert.DoesNotContain("name=\"DaThu\"",noiDung);
            Assert.DoesNotContain("name=\"YDinh\"",noiDung);
            using var lap = await GiaoDichHttpFixture.GuiFormAsync(user,path,null,form);
            Assert.Equal(HttpStatusCode.Gone,lap.StatusCode);
        }
        Assert.Equal((0,0), await new GiaoDichHttpTests(fixture).DemChungTuAsync(cap));
    }

    [DbFact]
    public async Task BoLocSai_KhongTraKetQuaMoRong()
    {
        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using (client)
        {
            foreach (var query in new[] { "di=TVD&den=tvd", "den=UNKNOWN", "ngay=2026-02-30", "ngay=9999-12-31",
                "trang=2147483647", "trang=0", "maChuyenTim=12345678901", "maChuyenBay=", "maHangVe=HV1",
                "maChuyenBay=TV1&maChuyenBay=TV2", "maHangVe=HV1&maHangVe=HV2", "thaoTac=tat-ca" })
            {
                using var r = await client.GetAsync("/ban-ve?" + query);
                Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
                var html = await r.Content.ReadAsStringAsync();
                Assert.DoesNotContain("HoTenHanhKhach", html);
                Assert.DoesNotContain("scope=\"row\"", html);
                Assert.True(r.Headers.CacheControl?.NoStore);
            }
        }
    }

    [DbFact]
    public async Task TrangVaChiTiet_ChanTruyCapTraiQuyen()
    {
        using var khach = fixture.TaoClient();
        using var chuaDangNhap = await khach.GetAsync("/dat-ve?thaoTac=tim");
        Assert.Equal(HttpStatusCode.Found, chuaDangNhap.StatusCode);
        Assert.Contains("/dang-nhap?", chuaDangNhap.Headers.Location?.OriginalString);
        foreach (var role in new[] { VaiTro.NhanVienDieuHanh, VaiTro.QuanTriHeThong })
        {
            var (client, _) = await fixture.DangNhapAsync(role);
            using (client)
            {
                foreach (var path in new[] { "/ban-ve?thaoTac=tim", "/dat-ve?maChuyenBay=BAD&thaoTac=tat-ca" })
                {
                    using var r = await client.GetAsync(path);
                    Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode);
                }
            }
        }
    }

    [DbFact]
    public async Task TimChonVaChiDoc_KhongLoMaNgung_KhongTinGia()
    {
        var cap = await fixture.TaoCapAsync(5);
        await using var phien = fixture.TaoPhien();
        await using var cmd = await phien.CreateCommandAsync("""
            INSERT HANGVE VALUES ('UXOFF',N'<b>Hạng thử</b>', 125, 0);
            INSERT CT_HANGVE_CHUYENBAY VALUES (@Ma, 'UXOFF', 6);
            """);
        cmd.Parameters.Add("@Ma", System.Data.SqlDbType.VarChar, 10).Value = cap.MaChuyenBay;
        await cmd.ExecuteNonQueryAsync();

        var (client, _) = await fixture.DangNhapAsync(VaiTro.QuanLy);
        using (client)
        {
            foreach (var path in new[] { "/ban-ve", "/dat-ve" })
            {
                var url = $"{path}?maChuyenBay={cap.MaChuyenBay}";
                var trang = await client.GetStringAsync($"{path}?maChuyenTim={cap.MaChuyenBay}&di=TVD&den=TVA&ngay=2060-01-01");
                Assert.Contains(url, trang);
                Assert.Contains("data-tv4-search", trang);
                Assert.Contains($"data-tv4-pick-flight=\"{cap.MaChuyenBay}\"", trang);
                Assert.DoesNotContain("UXOFF", trang);
                var chon = await client.GetStringAsync(url + "&maHangVe=");
                Assert.DoesNotContain("UXOFF", chon);
                Assert.DoesNotContain("HoTenHanhKhach", chon);
                var all = await client.GetStringAsync(url + "&thaoTac=tat-ca");
                Assert.Contains("UXOFF", all);
                Assert.Contains("&lt;b&gt;", all);
                Assert.DoesNotContain("<select", all);
                Assert.DoesNotContain($"href=\"{url}&maHangVe=HV1\"", WebUtility.HtmlDecode(all));
                Assert.DoesNotContain("HoTenHanhKhach", all);
                var xem = WebUtility.HtmlDecode(await client.GetStringAsync(url + "&maHangVe=HV1&Gia=2&SoGhe=90"));
                Assert.Contains("126.000 VNĐ", xem);
                Assert.Contains("5 / 5", xem);
                Assert.Contains("HoTenHanhKhach", xem);
            }
        }
    }

    [DbFact]
    public async Task HanDatQua_ChiChoBanVaKhongMoFormKhiHetCho()
    {
        var cap = await fixture.TaoCapAsync(2);
        var het = await fixture.TaoCapAsync(0);
        await using var phien = fixture.TaoPhien();
        await using var cmd = await phien.CreateCommandAsync("""
            UPDATE THAMSO SET GiaTri=100000 OUTPUT deleted.GiaTri WHERE TenThamSo='SoNgayDatVeTruocToiThieu';
            """);
        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using (client)
        {
            var cu = (int)(await cmd.ExecuteScalarAsync())!;
            try
            {
                var q = $"?maChuyenBay={cap.MaChuyenBay}&maHangVe=HV1";
                Assert.Contains("HoTenHanhKhach", await client.GetStringAsync("/ban-ve" + q));
                var dat = WebUtility.HtmlDecode(await client.GetStringAsync("/dat-ve" + q));
                Assert.DoesNotContain("HoTenHanhKhach", dat);
                Assert.Contains("hết thời hạn", dat);
                var day = await client.GetStringAsync($"/ban-ve?maChuyenBay={het.MaChuyenBay}&maHangVe=HV1");
                Assert.DoesNotContain("HoTenHanhKhach", day);
            }
            finally
            {
                cmd.Parameters.Add("@Cu", System.Data.SqlDbType.Int).Value = cu;
                cmd.CommandText = "UPDATE THAMSO SET GiaTri=@Cu WHERE TenThamSo='SoNgayDatVeTruocToiThieu'";
                await cmd.ExecuteNonQueryAsync();
            }
        }
    }

    [DbFact]
    public async Task PhanBietBoLocVaLuaChon()
    {
        var cap = await fixture.TaoCapAsync(2);
        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using (client)
        foreach (var path in new[] { "/ban-ve", "/dat-ve" })
        {
            foreach (var key in new[] { "di=TVA", "maChuyenTim=UX103", "trang=0", "ngay=2060-01-01" })
            {
                using var r = await client.GetAsync($"{path}?maChuyenBay={cap.MaChuyenBay}&maHangVe=HV1&{key}");
                Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
                Assert.DoesNotContain("HoTenHanhKhach", await r.Content.ReadAsStringAsync());
            }
            using var alias = await client.GetAsync(path + "?maSanBayDi=ZZZ");
            Assert.Equal(HttpStatusCode.BadRequest, alias.StatusCode);
        }
    }

    [DbFact]
    public async Task DocTimeout_ThuLaiBangGet_KhongGhi()
    {
        var cap = await fixture.TaoCapAsync(1);
        var ma = cap.MaChuyenBay;
        var urls = (from path in new[] { "/ban-ve", "/dat-ve" }
                    from q in new[] { $"maChuyenTim={ma}&di=TVD&den=TVA&ngay=2060-01-01",
                        $"maChuyenBay={ma}", $"maChuyenBay={ma}&maHangVe=HV1" }
                    select path+"?"+q).ToArray();
        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using var user = client;
        await using var db = fixture.TaoPhien();
        await db.BeginTransactionAsync();
        try
        {
            await using var block = await db.CreateCommandAsync("SELECT COUNT(*) FROM CT_HANGVE_CHUYENBAY WITH(TABLOCKX,HOLDLOCK)");
            await block.ExecuteScalarAsync();
            await Task.WhenAll(urls.Select(async url =>
            {
                using var r = await user.GetAsync(url);
                Assert.Equal(HttpStatusCode.InternalServerError,r.StatusCode);
                Assert.True(r.Headers.CacheControl?.NoStore);
                var html = WebUtility.HtmlDecode(await r.Content.ReadAsStringAsync());
                Assert.Contains("Thử lại",html);
                Assert.Contains("Mã hỗ trợ",html);
                Assert.DoesNotContain("kiểm tra chứng từ",html);
                Assert.DoesNotContain("HoTenHanhKhach",html);
                foreach (var item in url.Split('?')[1].Split('&'))
                {
                    var pair = item.Split('=');
                    Assert.Contains($"name=\"{pair[0]}\" value=\"{pair[1]}\"",html);
                }
            }));
        }
        finally { await db.RollbackAsync(); }
        foreach (var url in urls) Assert.Contains(ma,await user.GetStringAsync(url));
        await using var count = await db.CreateCommandAsync("SELECT (SELECT COUNT(*) FROM VE)+(SELECT COUNT(*) FROM PHIEUDATCHO)");
        Assert.Equal(0, (int)(await count.ExecuteScalarAsync())!);
    }
}
