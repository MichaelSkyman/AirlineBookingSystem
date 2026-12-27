using System.Data;
using System.Net;
using System.Text.RegularExpressions;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Enums;
using AirlineBooking.Common.HeThong;
using AirlineBooking.DAL.GiaoDich;
using AirlineBooking.Tests.DAL;
using static AirlineBooking.Tests.Http.GiaoDichHttpFixture;

namespace AirlineBooking.Tests.Http;

public sealed class GiaoDichHttpTests(GiaoDichHttpFixture fixture) : IClassFixture<GiaoDichHttpFixture>
{
    [DbFact]
    public async Task ChuaDangNhap_DocVaGhiYeuCauDangNhap()
    {
        using var client = fixture.TaoClient();
        using var doc = await client.GetAsync("/ban-ve/in?maVe=VE2059010100001");
        using var ghi = await GuiFormAsync(client, "/dat-ve", null, new());
        foreach (var ketQua in new[] { doc, ghi })
        {
            Assert.Equal(HttpStatusCode.Found, ketQua.StatusCode);
            Assert.Contains("/dang-nhap?", ketQua.Headers.Location?.OriginalString);
        }
    }

    [DbFact]
    public async Task NhanVienDieuHanh_DocVaGhiBiTuChoi403()
    {
        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienDieuHanh);
        using (client)
        {
            using var doc = await client.GetAsync("/dat-ve/phieu");
            using var ghi = await GuiFormAsync(client, "/ban-ve/phieu/xuat", null, new());
            Assert.Equal(HttpStatusCode.Forbidden, doc.StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, ghi.StatusCode);
        }
    }

    [DbFact]
    public async Task Ghi_ThieuAntiforgeryTra400()
    {
        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using (client)
        {
            foreach (var path in new[] { "/ban-ve", "/dat-ve", "/ban-ve/phieu/xuat", "/dat-ve/phieu/huy", "/dat-ve/phieu/tim-hanh-khach" })
            {
                using var phanHoi = await GuiFormAsync(client, path, null, new());
                Assert.Equal(HttpStatusCode.BadRequest, phanHoi.StatusCode);
                Assert.Contains("Phiên biểu mẫu", await DocHtmlAsync(phanHoi));
            }
        }
    }

    [DbFact]
    public async Task FormNhapLieu_400GiuLoiTrenBieuMau()
    {
        var cap = await fixture.TaoCapAsync(2);
        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using (client)
        {
            var token = Token(await client.GetStringAsync(FormUrl("/ban-ve", cap)));
            var truong = TruongHanhKhach(cap);
            truong.Remove("HoTenHanhKhach");
            using var thieuTen = await GuiFormAsync(client, "/ban-ve", token, truong);
            Assert.Equal(HttpStatusCode.BadRequest, thieuTen.StatusCode);
            Assert.Contains("Nhập họ tên hành khách.", await DocHtmlAsync(thieuTen));

            truong["HoTenHanhKhach"] = "Hanh Khach Test";
            truong["CMND"] = "ABC";
            using var saiCmnd = await GuiFormAsync(client, "/ban-ve", token, truong);
            Assert.Equal(HttpStatusCode.BadRequest, saiCmnd.StatusCode);
            Assert.Contains("CMND/CCCD phải gồm 9 hoặc 12 chữ số.", await DocHtmlAsync(saiCmnd));
            Assert.Equal((0, 0), await DemChungTuAsync(cap));
        }
    }

    [DbFact]
    public async Task TimPhieuTheoHanhKhach_TheoTungTieuChiVaTheoCap()
    {
        var cap = await fixture.TaoCapAsync(3);
        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using (client)
        {
            const string cmnd = "223456789";
            const string dienThoai = "0987654321";
            const string urlTim = "/dat-ve/phieu/tim-hanh-khach";
            var token = Token(await client.GetStringAsync(FormUrl("/dat-ve", cap)));
            var truong = TruongHanhKhach(cap);
            truong["CMND"] = cmnd;
            truong["DienThoai"] = dienThoai;
            using var tao = await GuiFormAsync(client, "/dat-ve", token, truong);
            var (_, maPhieu) = LayMaSauRedirect(tao, "/dat-ve/phieu", "maPhieuDat", "PD");
            var tokenTim = Token(await client.GetStringAsync("/dat-ve/phieu"));

            using var theoCmnd = await GuiFormAsync(client, urlTim, tokenTim, new() { ["cmnd"] = cmnd });
            using var theoDienThoai = await GuiFormAsync(client, urlTim, tokenTim, new() { ["dienThoai"] = dienThoai });
            Assert.Equal(HttpStatusCode.OK, theoCmnd.StatusCode);
            Assert.Equal(HttpStatusCode.OK, theoDienThoai.StatusCode);
            Assert.Contains(maPhieu, await DocHtmlAsync(theoCmnd));
            Assert.Contains(maPhieu, await DocHtmlAsync(theoDienThoai));

            using var saiCap = await GuiFormAsync(client, urlTim, tokenTim,
                new() { ["cmnd"] = cmnd, ["dienThoai"] = "0900000000" });
            Assert.Equal(HttpStatusCode.OK, saiCap.StatusCode);
            Assert.Contains("Không tìm thấy phiếu đặt chỗ phù hợp", await DocHtmlAsync(saiCap));

            using var trong = await GuiFormAsync(client, urlTim, tokenTim, new());
            Assert.Equal(HttpStatusCode.BadRequest, trong.StatusCode);
        }
    }

    [DbFact]
    public async Task BanVe_PrgGiaVaActorTuServer_InLaiChiDoc()
    {
        var cap = await fixture.TaoCapAsync(3);
        var (client, actor) = await fixture.DangNhapAsync(VaiTro.QuanLy);
        using (client)
        {
            var form = WebUtility.HtmlDecode(await client.GetStringAsync(FormUrl("/ban-ve", cap)));
            Assert.Contains("Giá dự kiến", form);
            Assert.Contains("126.000 VNĐ", form);
            Assert.Contains("3 / 3", form);
            var truong = TruongHanhKhach(cap);
            truong["GiaTien"] = "1";
            truong["MaNguoiDung"] = cap.MaNguoiDung.ToString();
            truong["MaPhieuDat"] = "PD2059010100001";
            truong["ChuyenHang.GiaDuKien"] = "1";
            using var phanHoi = await GuiFormAsync(client, "/ban-ve", Token(form), truong);
            var (url, maVe) = LayMaSauRedirect(phanHoi, "/ban-ve/chi-tiet", "maVe", "VE");

            await using var phien = fixture.TaoPhien();
            var ve = Assert.IsType<VeDto>(await new VeRepository(phien).LayAsync(maVe));
            Assert.Equal(actor, ve.MaNguoiDung);
            Assert.Equal(126_000m, ve.GiaTien);
            Assert.Null(ve.MaPhieuDat);
            var auditTruoc = await DocAuditAsync($"VE {maVe}");
            Assert.Equal(new[] { (HanhDong.BanVe, actor) }, auditTruoc);

            Assert.Contains(maVe, await client.GetStringAsync(url));
            Assert.Contains(maVe, await client.GetStringAsync(url));
            var inUrl = $"/ban-ve/in?maVe={maVe}";
            var trangIn = await client.GetStringAsync(inUrl);
            Assert.Contains("in-ve.css", trangIn);
            Assert.Contains("window.print()", trangIn);
            Assert.Contains(maVe, await client.GetStringAsync(inUrl));
            Assert.Equal((1, 0), await DemChungTuAsync(cap));
            Assert.Equal(auditTruoc, await DocAuditAsync($"VE {maVe}"));
        }
    }

    [DbFact]
    public async Task DatVaXuatVe_PrgBangDuLieuPhieuDaLuu()
    {
        var cap = await fixture.TaoCapAsync(1);
        var (client, actor) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using (client)
        {
            var (urlPhieu, maPhieu) = await TaoPhieuAsync(client, cap);
            var trangPhieu = WebUtility.HtmlDecode(await client.GetStringAsync(urlPhieu));
            Assert.Contains("Chờ xuất vé", trangPhieu);
            Assert.Contains("Hanh Khach Test", trangPhieu);
            Assert.Contains(maPhieu, await client.GetStringAsync(urlPhieu));
            Assert.Equal((0, 1), await DemChungTuAsync(cap));

            var trangXuat = await client.GetStringAsync($"/ban-ve/phieu?maPhieuDat={maPhieu}");
            var token = Token(trangXuat);
            using var daXuat = await GuiFormAsync(client, "/ban-ve/phieu/xuat", token, new()
            {
                ["maPhieuDat"] = maPhieu,
                ["GiaTien"] = "2",
                ["HoTenHanhKhach"] = "Du lieu khong duoc dung",
            });
            var (urlVe, maVe) = LayMaSauRedirect(daXuat, "/ban-ve/chi-tiet", "maVe", "VE");
            Assert.Contains(maVe, await client.GetStringAsync(urlVe));
            await using var phien = fixture.TaoPhien();
            var ve = Assert.IsType<VeDto>(await new VeRepository(phien).LayAsync(maVe));
            var phieu = Assert.IsType<PhieuDatChoDto>(await new PhieuDatChoRepository(phien).LayAsync(maPhieu));
            Assert.Equal(TrangThaiPhieuDat.DaXuatVe, phieu.TrangThai);
            Assert.Equal(actor, phieu.MaNguoiDung);
            Assert.Equal(actor, ve.MaNguoiDung);
            Assert.Equal(126_000m, phieu.GiaTien);
            Assert.Equal(phieu.GiaTien, ve.GiaTien);
            Assert.Equal(phieu.HoTenHanhKhach, ve.HoTenHanhKhach);
            Assert.Equal(maPhieu, ve.MaPhieuDat);
            using var xuatLap = await GuiFormAsync(client, "/ban-ve/phieu/xuat", token, new() { ["maPhieuDat"] = maPhieu });
            Assert.Equal(HttpStatusCode.Conflict, xuatLap.StatusCode);
            Assert.Equal((1, 1), await DemChungTuAsync(cap));
            Assert.Equal(new[] { (HanhDong.DatVe, actor) }, await DocAuditAsync($"PHIEUDATCHO {maPhieu}"));
            Assert.Equal(new[] { (HanhDong.XuatVeTuPhieu, actor) }, await DocAuditAsync($"VE {maVe}"));
        }
    }

    [DbFact]
    public async Task HuyPhieu_GetChiXacNhan_PostHuyVaHuyLapTra409()
    {
        var cap = await fixture.TaoCapAsync(2);
        var (client, actor) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using (client)
        {
            var (_, maPhieu) = await TaoPhieuAsync(client, cap);
            var xacNhan = await client.GetStringAsync($"/dat-ve/phieu/xac-nhan-huy?maPhieuDat={maPhieu}");
            Assert.Contains("Xác nhận hủy", WebUtility.HtmlDecode(xacNhan));
            using var getHuy = await client.GetAsync($"/dat-ve/phieu/huy?maPhieuDat={maPhieu}");
            Assert.Equal(HttpStatusCode.MethodNotAllowed, getHuy.StatusCode);
            await using var phien = fixture.TaoPhien();
            var kho = new PhieuDatChoRepository(phien);
            Assert.Equal(TrangThaiPhieuDat.DangCho, (await kho.LayAsync(maPhieu))?.TrangThai);

            var token = Token(xacNhan);
            using var daHuy = await GuiFormAsync(client, "/dat-ve/phieu/huy", token, new() { ["maPhieuDat"] = maPhieu });
            var (url, _) = LayMaSauRedirect(daHuy, "/dat-ve/phieu", "maPhieuDat", "PD");
            Assert.Contains("Đã hủy", WebUtility.HtmlDecode(await client.GetStringAsync(url)));
            Assert.Equal(TrangThaiPhieuDat.DaHuy, (await kho.LayAsync(maPhieu))?.TrangThai);
            using var huyLap = await GuiFormAsync(client, "/dat-ve/phieu/huy", token, new() { ["maPhieuDat"] = maPhieu });
            Assert.Equal(HttpStatusCode.Conflict, huyLap.StatusCode);
            Assert.Equal(new[] { (HanhDong.DatVe, actor), (HanhDong.HuyPhieu, actor) },
                await DocAuditAsync($"PHIEUDATCHO {maPhieu}"));
        }
    }

    [DbFact]
    public async Task HetGhe_409_VaChungTuKhongTonTai_404()
    {
        var cap = await fixture.TaoCapAsync(0);
        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using (client)
        {
            foreach (var path in new[] { "/ban-ve", "/dat-ve" })
            {
                var form = await client.GetStringAsync(FormUrl(path, cap));
                using var hetGhe = await GuiFormAsync(client, path, Token(form), TruongHanhKhach(cap));
                Assert.Equal(HttpStatusCode.Conflict, hetGhe.StatusCode);
                Assert.Contains("đã hết ghế", await DocHtmlAsync(hetGhe));
            }

            using var thieuVe = await client.GetAsync("/ban-ve/in?maVe=VE2059010100001");
            using var thieuPhieu = await client.GetAsync("/dat-ve/phieu?maPhieuDat=PD2059010100001");
            Assert.Equal(HttpStatusCode.NotFound, thieuVe.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, thieuPhieu.StatusCode);
            Assert.Equal((0, 0), await DemChungTuAsync(cap));
        }
    }

    [DbFact]
    public async Task BanVe_NutLuuChiBatKhiHangConGhe()
    {
        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using (client)
        {
            foreach (var soGhe in new[] { 0, 1 })
            {
                var cap = await fixture.TaoCapAsync(soGhe);
                var html = WebUtility.HtmlDecode(await client.GetStringAsync(FormUrl("/ban-ve", cap)));
                var nut = Assert.Single(Regex.Matches(html, """<button\b[^>]*>\s*Lưu vé\s*</button>""").Cast<Match>());
                Assert.Equal(soGhe == 0, Regex.IsMatch(nut.Value, """\sdisabled(?:[=\s>])"""));
            }
        }
    }

    [DbFact]
    public async Task TaiKhoan_ChiHienNutDoiTrangThaiPhuHop()
    {
        var (client, _) = await fixture.DangNhapAsync(VaiTro.QuanTriHeThong);
        using var quanTri = client;
        var (taiKhoan, maNguoiDung) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using var nhanVien = taiKhoan;
        var url = $"/tai-khoan/{maNguoiDung}/trang-thai";

        var dangHoatDong = await quanTri.GetStringAsync("/tai-khoan");
        var mauForm = $"""<form\b[^>]*\baction="{url}"[^>]*>[\s\S]*?</form>""";
        var nutKhoa = Assert.Single(Regex.Matches(WebUtility.HtmlDecode(dangHoatDong), mauForm).Cast<Match>());
        Assert.Contains("name=\"hoatDong\" value=\"false\"", nutKhoa.Value);
        Assert.Contains(">Khóa</button>", nutKhoa.Value);

        using var khoa = await GuiFormAsync(quanTri, url, Token(dangHoatDong), new() { ["hoatDong"] = "false" });
        Assert.Equal(HttpStatusCode.Found, khoa.StatusCode);

        var daKhoa = WebUtility.HtmlDecode(await quanTri.GetStringAsync("/tai-khoan"));
        var nutMoKhoa = Assert.Single(Regex.Matches(daKhoa, mauForm).Cast<Match>());
        Assert.Contains("name=\"hoatDong\" value=\"true\"", nutMoKhoa.Value);
        Assert.Contains(">Mở khóa</button>", nutMoKhoa.Value);
    }

    [DbFact]
    public async Task GioiHanTaiKhoan_QuaNguongTra429()
    {
        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using (client)
        {
            var token = Token(await client.GetStringAsync("/ban-ve"));
            for (var i = 0; i < 21; i++)
            {
                using var phanHoi = await GuiFormAsync(client, "/ban-ve", token, new());
                Assert.Equal(i == 20 ? HttpStatusCode.TooManyRequests : HttpStatusCode.BadRequest, phanHoi.StatusCode);
            }
        }
    }

    [DbFact]
    public async Task LoiKyThuat_500AnChiTietNoiBo()
    {
        var cap = await fixture.TaoCapAsync(1);
        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using (client)
        {
            var token = Token(await client.GetStringAsync(FormUrl("/dat-ve", cap)));
            await DoiHanDatAsync(0);
            try
            {
                using var phanHoi = await GuiFormAsync(client, "/dat-ve", token, TruongHanhKhach(cap));
                Assert.Equal(HttpStatusCode.InternalServerError, phanHoi.StatusCode);
                var html = await DocHtmlAsync(phanHoi);
                Assert.Contains("Hệ thống gặp lỗi khi xử lý", html);
                Assert.DoesNotContain("InvalidOperationException", html);
                Assert.DoesNotContain(TenThamSo.SoNgayDatVeTruocToiThieu, html);
            }
            finally
            {
                await DoiHanDatAsync(1);
            }
        }
    }

    private static async Task<(string Url, string Ma)> TaoPhieuAsync(HttpClient client, DuLieuChungTu cap)
    {
        var token = Token(await client.GetStringAsync(FormUrl("/dat-ve", cap)));
        var truong = TruongHanhKhach(cap);
        truong["TrangThai"] = "3";
        truong["MaNguoiDung"] = cap.MaNguoiDung.ToString();
        truong["GiaTien"] = "1";
        using var phanHoi = await GuiFormAsync(client, "/dat-ve", token, truong);
        return LayMaSauRedirect(phanHoi, "/dat-ve/phieu", "maPhieuDat", "PD");
    }

    private static (string Url, string Ma) LayMaSauRedirect(HttpResponseMessage phanHoi, string path, string khoa, string tienTo)
    {
        Assert.Equal(HttpStatusCode.Found, phanHoi.StatusCode);
        var url = Assert.IsType<Uri>(phanHoi.Headers.Location).OriginalString;
        var match = Regex.Match(url, $"^{Regex.Escape(path)}\\?{khoa}=({tienTo}[0-9]{{13}})$", RegexOptions.IgnoreCase);
        Assert.True(match.Success, $"Redirect sai route: {url}");
        return (url, match.Groups[1].Value);
    }

    private static async Task<string> DocHtmlAsync(HttpResponseMessage phanHoi) =>
        WebUtility.HtmlDecode(await phanHoi.Content.ReadAsStringAsync());

    private static string FormUrl(string path, DuLieuChungTu cap) => $"{path}?maChuyenBay={cap.MaChuyenBay}&maHangVe={cap.MaHangVe}";

    private static Dictionary<string, string> TruongHanhKhach(DuLieuChungTu cap) => new()
    {
        ["MaChuyenBay"] = cap.MaChuyenBay,
        ["MaHangVe"] = cap.MaHangVe,
        ["HoTenHanhKhach"] = "Hanh Khach Test",
        ["CMND"] = "012345678901",
        ["DienThoai"] = "0123456789",
    };

    private async Task<(int Ve, int Phieu)> DemChungTuAsync(DuLieuChungTu cap)
    {
        await using var phien = fixture.TaoPhien();
        await using var cmd = await phien.CreateCommandAsync(
            """
            SELECT (SELECT COUNT(*) FROM VE WHERE MaChuyenBay = @Chuyen),
                (SELECT COUNT(*) FROM PHIEUDATCHO WHERE MaChuyenBay = @Chuyen);
            """);
        cmd.Parameters.Add("@Chuyen", SqlDbType.VarChar, 10).Value = cap.MaChuyenBay;
        await using var reader = await cmd.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        return (reader.GetInt32(0), reader.GetInt32(1));
    }

    private async Task<IReadOnlyList<(string HanhDong, int Actor)>> DocAuditAsync(string doiTuong)
    {
        await using var phien = fixture.TaoPhien();
        await using var cmd = await phien.CreateCommandAsync(
            "SELECT HanhDong, MaNguoiDung FROM NHATKY WHERE DoiTuong = @DoiTuong ORDER BY MaNhatKy;");
        cmd.Parameters.Add("@DoiTuong", SqlDbType.NVarChar, 100).Value = doiTuong;
        await using var reader = await cmd.ExecuteReaderAsync();
        var audit = new List<(string HanhDong, int Actor)>();
        while (await reader.ReadAsync())
        {
            audit.Add((reader.GetString(0), reader.GetInt32(1)));
        }

        return audit;
    }

    private async Task DoiHanDatAsync(int soNgay)
    {
        await using var phien = fixture.TaoPhien();
        await using var cmd = await phien.CreateCommandAsync("UPDATE THAMSO SET GiaTri = @GiaTri WHERE TenThamSo = @Ten;");
        cmd.Parameters.Add("@GiaTri", SqlDbType.Int).Value = soNgay;
        cmd.Parameters.Add("@Ten", SqlDbType.VarChar, 50).Value = TenThamSo.SoNgayDatVeTruocToiThieu;
        Assert.Equal(1, await cmd.ExecuteNonQueryAsync());
    }
}
