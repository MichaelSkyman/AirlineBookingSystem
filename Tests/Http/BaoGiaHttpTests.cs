using System.Net;
using System.Text.RegularExpressions;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.TienIch;
using AirlineBooking.DAL.GiaoDich;
using AirlineBooking.Tests.DAL;
using static AirlineBooking.Tests.Http.GiaoDichHttpFixture;
using static AirlineBooking.Tests.Http.GiaoDichHttpTests;

namespace AirlineBooking.Tests.Http;

// Một host riêng cho mỗi ma trận để không dùng chung quota của quầy khác.
public sealed class BaoGiaHttpTests : IAsyncLifetime
{
    private readonly GiaoDichHttpFixture _web = new();

    public Task InitializeAsync() => _web.InitializeAsync();
    public Task DisposeAsync() => _web.DisposeAsync();

    private static Dictionary<string,string> Nhom(DuLieuChungTu cap, int so)
    {
        var form = TruongHanhKhach(cap);
        form["SoKhach"] = so.ToString();
        for (var i = 2; i <= so; i++)
        {
            form["Ten"+i] = "Khách thử " + i;
            form["Giay"+i] = "00000000" + i;
            form["Sdt"+i] = "090000000" + i;
        }
        return form;
    }

    private async Task Sua(string sql, DuLieuChungTu cap, int gia = 0)
    {
        await using var db = _web.TaoPhien();
        await using var cmd = await db.CreateCommandAsync(sql);
        cmd.Parameters.AddWithValue("@cb", cap.MaChuyenBay);
        cmd.Parameters.AddWithValue("@gia", gia);
        Assert.Equal(1, await cmd.ExecuteNonQueryAsync());
    }

    private static async Task<string> Nhap(HttpClient client, string path, DuLieuChungTu cap, Dictionary<string,string> form)
    {
        var html = await client.GetStringAsync(FormUrl(path,cap));
        form["YDinh"] = Id(html);
        form["Buoc"] = "xem";
        if (path == "/ban-ve") form["ThanhToan"] = "CASH";
        return TokenGiaoDich(html);
    }

    [DbFact] public Task Ban_TruocXem() => DoiGia("/ban-ve", false);
    [DbFact] public Task Dat_TruocXem() => DoiGia("/dat-ve", false);
    [DbFact] public Task Ban_SauXem() => DoiGia("/ban-ve", true);
    [DbFact] public Task Dat_SauXem() => DoiGia("/dat-ve", true);

    private async Task DoiGia(string path, bool sauXem)
    {
        foreach (var n in new[] { 1, 5 })
        foreach (var gia in new[] { 140000, 100000 })
        {
            var cap = await _web.TaoCapAsync(n);
            var (client, _) = await _web.DangNhapAsync(VaiTro.NhanVienBanVe);
            using var user = client;
            var form = Nhom(cap,n);
            if (sauXem) await ChuanBi(user,path,cap,form);
            else form["__RequestVerificationToken"] = await Nhap(user,path,cap,form);
            await Sua("UPDATE CHUYENBAY SET DonGia=@gia WHERE MaChuyenBay=@cb",cap,gia);
            using var stale = await GuiFormAsync(user,path,null,form);
            Assert.Equal(HttpStatusCode.Conflict,stale.StatusCode);
            var html = await DocHtmlAsync(stale);
            Assert.DoesNotContain("name=\"DaThu\"",html);
            Assert.DoesNotContain("data-tv4-payment",html);
            Assert.DoesNotContain("value=\"luu\"",html);
            var moi = gia == 140000 ? 147000m : 105000m;
            foreach (var tien in new[]{126000m,moi,126000m*n,moi*n})
                Assert.Contains(DinhDangHelper.TienVnd(tien),html);
            if (sauXem && path == "/ban-ve") Assert.Contains("không thu lại",html);
            Assert.Equal((0,0),await new GiaoDichHttpTests(_web).DemChungTuAsync(cap));
            var id = Id(html);
            Assert.NotEmpty(id);
            Assert.NotEqual(form["YDinh"],id);
            using var lap = await GuiFormAsync(user,path,null,form);
            Assert.Equal(HttpStatusCode.Gone,lap.StatusCode);
            form["YDinh"] = id;
            form.Remove("DaThu");
            form["Buoc"] = "xem";
            using var review = await GuiFormAsync(user,path,TokenGiaoDich(html),form);
            Assert.Equal(HttpStatusCode.OK,review.StatusCode);
            var summary = await DocHtmlAsync(review);
            Assert.Contains(DinhDangHelper.TienVnd(moi*n),summary);
            KiemTraTienTrinh(summary, 3);
            Assert.Contains("data-tv4-total", summary);
            Assert.Contains("data-tv4-form=\"review\"", summary);
            Assert.Equal(path == "/ban-ve",summary.Contains("name=\"DaThu\""));
            Assert.Equal(path == "/ban-ve", summary.Contains("data-tv4-payment"));
            if (path == "/ban-ve")
            {
                foreach (var mode in new[] { "CASH", "QR", "POS" })
                    Assert.Contains($"data-payment-mode=\"{mode}\"", summary);
                Assert.Contains($"data-total=\"{(moi*n).ToString("0", System.Globalization.CultureInfo.InvariantCulture)}\"", summary);
            }
            form["Buoc"] = "luu";
            if (path == "/ban-ve") form["DaThu"] = "co";
            using var ghi = await GuiFormAsync(user,path,null,form);
            Assert.Equal(HttpStatusCode.Found,ghi.StatusCode);
            Assert.Equal(path == "/ban-ve" ? (n,0) : (0,n),await new GiaoDichHttpTests(_web).DemChungTuAsync(cap));
        }
    }

    [DbFact]
    public async Task XemLai_ThieuGhe_Lich_Han_KhongChoThu()
    {
        foreach (var path in new[]{"/ban-ve","/dat-ve"})
        foreach (var sql in new[]{
            "UPDATE CT_HANGVE_CHUYENBAY SET SoGhe=4 WHERE MaChuyenBay=@cb",
            "UPDATE CHUYENBAY SET NgayGioKhoiHanh=DATEADD(hour,1,NgayGioKhoiHanh) WHERE MaChuyenBay=@cb",
            "UPDATE THAMSO SET GiaTri=2 WHERE TenThamSo='SoNgayDatVeTruocToiThieu'"})
        {
            if (sql.Contains("THAMSO") && path == "/ban-ve") continue;
            var cap = await _web.TaoCapAsync(5);
            var (client, _) = await _web.DangNhapAsync(VaiTro.NhanVienBanVe);
            using var user = client;
            var form = Nhom(cap,5);
            var token = await Nhap(user,path,cap,form);
            await Sua(sql,cap);
            if (sql.Contains("THAMSO"))
                await Sua("UPDATE THAMSO SET GiaTri=1 WHERE TenThamSo='SoNgayHuyPhieuTruocKhoiHanh'",cap);
            using var resp = await GuiFormAsync(user,path,token,form);
            Assert.Equal(HttpStatusCode.Conflict,resp.StatusCode);
            var html = await DocHtmlAsync(resp);
            Assert.DoesNotContain("value=\"luu\"",html);
            Assert.DoesNotContain("name=\"DaThu\"",html);
            Assert.DoesNotContain("data-tv4-payment",html);
            Assert.Equal((0,0),await new GiaoDichHttpTests(_web).DemChungTuAsync(cap));
        }
    }

    [DbFact] public Task MatPhanHoiBan() => Replay("/ban-ve");
    [DbFact] public Task MatPhanHoiDat() => Replay("/dat-ve");

    private async Task Replay(string path)
    {
        var ban = path == "/ban-ve";
        var prefix = ban ? "/ban-ve/chi-tiet?maVe=" : "/dat-ve/phieu?maPhieuDat=";
        foreach (var n in Enumerable.Range(1,5))
        {
            var cap = await _web.TaoCapAsync(n);
            var (client, _) = await _web.DangNhapAsync(VaiTro.NhanVienBanVe);
            using var user = client;
            var form = await ChuanBi(user,path,cap,Nhom(cap,n));
            // Không dùng kết quả lần đầu để tìm chứng từ. Còn 0 ghế ở lần phát lại.
            using var boQua = await GuiFormAsync(user,path,null,new(form));
            using var lap = await GuiFormAsync(user,path,null,new(form));
            Assert.Equal(HttpStatusCode.Found, lap.StatusCode);
            Assert.Equal(boQua.Headers.Location, lap.Headers.Location);
            var url = lap.Headers.Location!.OriginalString;
            Assert.StartsWith(prefix,url);
            var html = WebUtility.HtmlDecode(await user.GetStringAsync(url));
            Assert.DoesNotContain("name=\"DaThu\"",html);
            Assert.DoesNotContain("data-tv4-payment",html);
            KiemTraTienTrinh(html, 4);
            Assert.Contains(ban ? "Bán vé thành công" : "Đã tạo phiếu đặt chỗ", html);
            Assert.Contains(ban ? "Tổng tiền giao dịch" : "Tổng giá lúc lập phiếu", html);
            Assert.Contains(DinhDangHelper.TienVnd(126000m*n), html);
            var ds = n == 1 ? new[] {url[prefix.Length..]} :
                Regex.Matches(html, "href=\"" + Regex.Escape(prefix) + @"((?:PD|VE)[0-9]{13})""")
                    .Select(m => m.Groups[1].Value).ToArray();
            Assert.Equal(n,ds.Length);
            Assert.Equal(n,ds.Distinct().Count());
            Assert.Equal(prefix + ds[0],url);
            await using var db = _web.TaoPhien();
            for (var i = 1; i <= n; i++)
            {
                var ma = ds[i-1];
                var sql = ban
                    ? "SELECT HoTenHanhKhach,CMND,DienThoai,GiaTien FROM VE WHERE MaVe=@ma AND MaChuyenBay=@cb AND MaHangVe=@hv"
                    : "SELECT HoTenHanhKhach,CMND,DienThoai,GiaTien FROM PHIEUDATCHO WHERE MaPhieuDat=@ma AND MaChuyenBay=@cb AND MaHangVe=@hv";
                await using var cmd = await db.CreateCommandAsync(sql + """
                    ;SELECT COUNT(*) FROM NHATKY WHERE DoiTuong=@dt;
                    """);
                cmd.Parameters.AddWithValue("@ma",ma);
                cmd.Parameters.AddWithValue("@cb",cap.MaChuyenBay);
                cmd.Parameters.AddWithValue("@hv",cap.MaHangVe);
                cmd.Parameters.AddWithValue("@dt",(ban ? "VE " : "PHIEUDATCHO ") + ma);
                await using var reader = await cmd.ExecuteReaderAsync();
                Assert.True(await reader.ReadAsync());
                var ten = form[i == 1 ? "HoTenHanhKhach" : "Ten"+i];
                Assert.Equal(ten,reader.GetString(0));
                Assert.Equal(form[i == 1 ? "CMND" : "Giay"+i],reader.GetString(1));
                Assert.Equal(form[i == 1 ? "DienThoai" : "Sdt"+i],reader.GetString(2));
                Assert.Equal(126000m,reader.GetDecimal(3));
                Assert.True(await reader.NextResultAsync());
                Assert.True(await reader.ReadAsync());
                Assert.Equal(1,reader.GetInt32(0));
                Assert.Contains(ten,WebUtility.HtmlDecode(await user.GetStringAsync(prefix + ma)));
            }
            Assert.Equal(ban ? (n,0) : (0,n),await new GiaoDichHttpTests(_web).DemChungTuAsync(cap));
        }
    }

    [DbFact]
    public async Task DaThu_LoiAudit_DoiSoat_KhongGhiLai()
    {
        var cap = await _web.TaoCapAsync(5);
        var (client, _) = await _web.DangNhapAsync(VaiTro.NhanVienBanVe);
        using var user = client;
        var form = await ChuanBi(user,"/ban-ve",cap,Nhom(cap,5));
        await using var db = _web.TaoPhien();
        await using var cmd = await db.CreateCommandAsync("""
            CREATE TRIGGER LoiAudit ON NHATKY AFTER INSERT AS
            BEGIN IF (SELECT COUNT(*) FROM NHATKY WHERE DoiTuong LIKE 'VE %')=3 THROW 51011,N'fail',1; END
            """);
        await cmd.ExecuteNonQueryAsync();
        try
        {
            using var resp = await GuiFormAsync(user,"/ban-ve",null,new(form));
            Assert.Equal(HttpStatusCode.InternalServerError,resp.StatusCode);
            var html = await DocHtmlAsync(resp);
            Assert.Contains("không thu lại",html);
            Assert.DoesNotContain("name=\"DaThu\"",html);
            Assert.DoesNotContain("data-tv4-payment",html);
        }
        finally
        {
            cmd.CommandText = "DROP TRIGGER LoiAudit";
            await cmd.ExecuteNonQueryAsync();
        }
        using var lap = await GuiFormAsync(user,"/ban-ve",null,new(form));
        Assert.Equal(HttpStatusCode.Conflict,lap.StatusCode);
        var canhBao = await DocHtmlAsync(lap);
        Assert.Contains("Đối soát",canhBao);
        Assert.DoesNotContain("name=\"YDinh\"",canhBao);
        Assert.Equal((0,0),await new GiaoDichHttpTests(_web).DemChungTuAsync(cap));
        cmd.CommandText = "SELECT COUNT(*) FROM NHATKY WHERE DoiTuong LIKE 'VE %'";
        Assert.Equal(0,(int)(await cmd.ExecuteScalarAsync())!);
        Assert.Equal(5,(await new SucChuaRepository(db).DocAsync(cap.MaChuyenBay,cap.MaHangVe))!.SoGheTrong);
    }

    [DbFact]
    public async Task ThieuMotGheSauXem_KhongThuLai()
    {
        foreach (var path in new[]{"/ban-ve","/dat-ve"})
        {
            var cap = await _web.TaoCapAsync(5);
            var (client, _) = await _web.DangNhapAsync(VaiTro.NhanVienBanVe);
            using var user = client;
            var form = await ChuanBi(user,path,cap,Nhom(cap,5));
            await Sua("UPDATE CT_HANGVE_CHUYENBAY SET SoGhe=4 WHERE MaChuyenBay=@cb",cap);
            using var resp = await GuiFormAsync(user,path,null,form);
            Assert.Equal(HttpStatusCode.Conflict,resp.StatusCode);
            var html = await DocHtmlAsync(resp);
            Assert.Contains("4 ghế",html);
            Assert.DoesNotContain("name=\"DaThu\"",html);
            Assert.DoesNotContain("data-tv4-payment",html);
            if (path == "/ban-ve") Assert.Contains("không thu lại",html);
            Assert.Equal((0,0),await new GiaoDichHttpTests(_web).DemChungTuAsync(cap));
        }
    }

    [DbFact]
    public async Task BM4_QD3_ChiKhoaDatTruoc()
    {
        var cap = await _web.TaoCapAsync(5);
        var (client, _) = await _web.DangNhapAsync(VaiTro.NhanVienBanVe);
        using var user = client;
        await Sua("UPDATE CHUYENBAY SET NgayGioKhoiHanh=DATEADD(day,1,DATEADD(hour,7,SYSUTCDATETIME())) WHERE MaChuyenBay=@cb",cap);
        const string url = "/tra-cuu?maHangVe=HV1";
        var link = "?maChuyenBay=" + cap.MaChuyenBay + "&maHangVe=HV1";
        var conHan = WebUtility.HtmlDecode(await user.GetStringAsync(url));
        Assert.Contains("/dat-ve"+link,conHan);
        await Sua("UPDATE THAMSO SET GiaTri=2 WHERE TenThamSo='SoNgayDatVeTruocToiThieu'",cap);
        var hetHan = WebUtility.HtmlDecode(await user.GetStringAsync(url));
        Assert.Contains("/ban-ve"+link,hetHan);
        Assert.DoesNotContain("/dat-ve"+link,hetHan);
        Assert.Contains("hết thời hạn đặt trước",hetHan);
        Assert.DoesNotContain("name=\"YDinh\"",await user.GetStringAsync("/dat-ve"+link));
    }

    [DbFact]
    public async Task TichHop_HanPhieu_TrenBanInVaChanThuKhiQuaHan()
    {
        var cap = await _web.TaoCapAsync(1);
        var (client, _) = await _web.DangNhapAsync(VaiTro.NhanVienBanVe);
        using var user = client;
        var form = await ChuanBi(user, "/dat-ve", cap);
        using var tao = await GuiFormAsync(user, "/dat-ve", null, form);
        Assert.Equal(HttpStatusCode.Redirect, tao.StatusCode);
        var url = tao.Headers.Location!.OriginalString;
        var phieu = url.Replace("/dat-ve/phieu?", "/dat-ve/phieu/in?");
        var xuat = url.Replace("/dat-ve/", "/ban-ve/");
        await Sua("UPDATE THAMSO SET GiaTri=1 WHERE TenThamSo='SoNgayHuyPhieuTruocKhoiHanh'", cap);
        foreach (var path in new[] { url, phieu, phieu, xuat })
        {
            var html = WebUtility.HtmlDecode(await user.GetStringAsync(path));
            Assert.Contains("31/12/2059 00:00", html);
            Assert.Contains("UTC+7", html);
            Assert.Contains("TVD", html);
            Assert.Contains("TVA", html);
            Assert.Contains("Thương gia", html);
            Assert.Contains("126.000", html);
        }
        // QĐ3 thay đổi khi đang giữ chỗ. Không sửa ngày khởi hành hoặc giá chứng từ.
        await Sua("UPDATE THAMSO SET GiaTri=20000 WHERE TenThamSo='SoNgayHuyPhieuTruocKhoiHanh'", cap);
        var tre = WebUtility.HtmlDecode(await user.GetStringAsync(xuat));
        Assert.Contains("quá hạn xuất vé", tre);
        Assert.DoesNotContain("name=\"DaThu\"", tre);
        Assert.Equal((0, 1), await new GiaoDichHttpTests(_web).DemChungTuAsync(cap));
    }


    [DbFact]
    public async Task TichHop_DoiHangGiuNhom_VanPhaiXemLai()
    {
        foreach (var path in new[] { "/ban-ve", "/dat-ve" })
        {
            var cap = await _web.TaoCapAsync(5);
            var (client, _) = await _web.DangNhapAsync(VaiTro.NhanVienBanVe);
            using var user = client;
            var form = Nhom(cap, 5);
            var token = await Nhap(user, path, cap, form);
            var cu = form["YDinh"];
            await Sua("UPDATE CT_HANGVE_CHUYENBAY SET SoGhe=0 WHERE MaChuyenBay=@cb", cap);
            await Sua("INSERT CT_HANGVE_CHUYENBAY(MaChuyenBay,MaHangVe,SoGhe) VALUES(@cb,'HV2',5)", cap);
            var het = WebUtility.HtmlDecode(await user.GetStringAsync(FormUrl(path, cap)));
            Assert.Contains("Gợi ý hạng vé khác còn đủ ghế", het);
            Assert.Contains("Phổ thông", het);
            Assert.DoesNotContain("name=\"YDinh\"", het);
            using var conflict = await GuiFormAsync(user, path, token, form);
            Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
            var html = await DocHtmlAsync(conflict);
            Assert.Contains("Gợi ý hạng vé khác còn đủ ghế", html);
            Assert.Contains("Khách thử 5", html);
            Assert.Contains("600.000", html);
            Assert.Contains("Tổng dự kiến (5 khách)", html);
            Assert.Contains("form=\"doi-hang\"", html);
            KiemTraTienTrinh(html, 1);
            Assert.DoesNotContain("name=\"DaThu\"", html);
            Assert.DoesNotContain("value=\"luu\"", html);
            var doi = Nhom(cap, 5);
            doi["Buoc"] = "chon-lai";
            doi["MaHangVe"] = "HV2";
            await Sua("UPDATE CT_HANGVE_CHUYENBAY SET SoGhe=4 WHERE MaChuyenBay=@cb AND MaHangVe='HV2'", cap);
            using var stale = await GuiFormAsync(user, path, Token(html), doi);
            Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
            Assert.DoesNotContain("name=\"YDinh\"", await DocHtmlAsync(stale));
            await Sua("UPDATE CT_HANGVE_CHUYENBAY SET SoGhe=5 WHERE MaChuyenBay=@cb AND MaHangVe='HV2'", cap);
            using var select = await GuiFormAsync(user, path, Token(html), doi);
            Assert.Equal(HttpStatusCode.OK, select.StatusCode);
            var moi = await DocHtmlAsync(select);
            Assert.Contains("Khách thử 5", moi);
            Assert.Contains("600.000", moi);
            KiemTraTienTrinh(moi, 2);
            Assert.DoesNotContain("value=\"luu\"", moi);
            Assert.NotEmpty(Id(moi));
            Assert.NotEqual(cu, Id(moi));
            doi["YDinh"] = Id(moi);
            doi["Buoc"] = "luu";
            if (path == "/ban-ve") { doi["ThanhToan"] = "QR"; doi["DaThu"] = "co"; }
            using var bypass = await GuiFormAsync(user, path, TokenGiaoDich(moi), doi);
            Assert.Equal(HttpStatusCode.BadRequest, bypass.StatusCode);
            Assert.Equal((0, 0), await new GiaoDichHttpTests(_web).DemChungTuAsync(cap));
        }
    }

}
