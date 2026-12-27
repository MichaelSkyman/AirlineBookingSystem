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

using static AirlineBooking.Tests.Http.GiaoDichHttpTests;

namespace AirlineBooking.Tests.Http;

public sealed class GiaoDichHttpTests(GiaoDichHttpFixture fixture) : IClassFixture<GiaoDichHttpFixture>
{
    [DbFact]
    public async Task TuBM4_ChiMaChuyen_ChonHangConGhe_PostVanKiemTraLai()
    {
        var cap = await fixture.TaoCapAsync(1);
        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using (client)
        {
            foreach (var path in new[] { "/ban-ve", "/dat-ve" })
            {
                var html = await client.GetStringAsync($"{path}?maChuyenBay={cap.MaChuyenBay}");
                // Giao diện chọn trực tiếp trên thẻ, thay cho dropdown cũ.
                var lienKet = WebUtility.HtmlDecode(html);
                Assert.DoesNotContain("<select", html);
                Assert.Contains($"href=\"{FormUrl(path, cap)}\"", lienKet);
                Assert.DoesNotContain($"href=\"{path}?maChuyenBay={cap.MaChuyenBay}&maHangVe=HV2\"", lienKet);
                KiemTraTienTrinh(html, 1);
                Assert.DoesNotContain("HoTenHanhKhach", html);
                var preview = await client.GetStringAsync(FormUrl(path, cap));
                Assert.Contains("HoTenHanhKhach", preview);
                KiemTraTienTrinh(preview, 2);
                Assert.Contains("data-tv4-total", preview);
                Assert.Contains("data-tv4-count", preview);
                Assert.Contains("data-tv4-form=\"entry\"", preview);
                Assert.Contains("data-tv4-return-search", preview);
                var form = TruongHanhKhach(cap);
                form["YDinh"] = Id(preview);
                form["Buoc"] = "xem";
                form.Remove("MaHangVe");
                using var thieu = await GuiFormAsync(client, path, Token(preview), form);
                Assert.Equal(HttpStatusCode.BadRequest, thieu.StatusCode);
                form["MaHangVe"] = "HV2";
                using var sai = await GuiFormAsync(client, path, Token(preview), form);
                Assert.Equal(HttpStatusCode.NotFound, sai.StatusCode);
            }
            Assert.Equal((0, 0), await DemChungTuAsync(cap));
            var ban = await ChuanBi(client,"/ban-ve",cap);
            var dat = await ChuanBi(client,"/dat-ve",cap);
            await TaoPhieuAsync(client, cap);
            foreach (var path in new[] { "/ban-ve", "/dat-ve" })
            {
                var het = await client.GetStringAsync($"{path}?maChuyenBay={cap.MaChuyenBay}");
                Assert.Contains("Không còn hạng vé", WebUtility.HtmlDecode(het));
                Assert.DoesNotContain("<select", het);
                Assert.DoesNotContain($"href=\"{FormUrl(path, cap)}\"", WebUtility.HtmlDecode(het));
                using var xungDot = await GuiFormAsync(client, path, null, path=="/ban-ve"?ban:dat);
                Assert.Equal(HttpStatusCode.Conflict, xungDot.StatusCode);
            }
            Assert.Equal((0, 1), await DemChungTuAsync(cap));
        }
    }

    [DbFact]
    public async Task TuBM4_LocHangNgungHoatDong_TuChoiChuyenSaiDaXoaVaDaBay()
    {
        var cap = await fixture.TaoCapAsync(2);
        var (client, _) = await fixture.DangNhapAsync(VaiTro.QuanLy);
        using (client)
        {
            await using var phien = fixture.TaoPhien();
            await using var cmd = await phien.CreateCommandAsync(
                """
                INSERT HANGVE (MaHangVe,TenHangVe,TiLeDonGia,TrangThai) VALUES ('TV4OFF',N'Hạng tạm ngừng',100,0);
                INSERT CT_HANGVE_CHUYENBAY (MaChuyenBay,MaHangVe,SoGhe) VALUES (@Ma,'TV4OFF',3);
                """);
            cmd.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = cap.MaChuyenBay;
            await cmd.ExecuteNonQueryAsync();
            var url = $"/ban-ve?maChuyenBay={cap.MaChuyenBay}";
            Assert.DoesNotContain("TV4OFF", await client.GetStringAsync(url));
            var dat = await ChuanBi(client,"/dat-ve",cap);
            var preview = await client.GetStringAsync(FormUrl("/ban-ve",cap));
            var token = Token(preview);
            var form = TruongHanhKhach(cap);
            form["YDinh"] = Id(preview);
            form["Buoc"] = "xem";
            form["MaHangVe"] = "TV4OFF";
            using var ghiNgung = await GuiFormAsync(client, "/ban-ve", token, form);
            Assert.Equal(HttpStatusCode.BadRequest, ghiNgung.StatusCode);
            using var ngung = await client.GetAsync(url + "&maHangVe=TV4OFF");
            Assert.Equal(HttpStatusCode.BadRequest, ngung.StatusCode);
            using var sai = await client.GetAsync("/dat-ve?maChuyenBay=TV4!");
            Assert.Equal(HttpStatusCode.BadRequest, sai.StatusCode);
            using var thieu = await client.GetAsync("/dat-ve?maChuyenBay=ZZ999");
            Assert.Equal(HttpStatusCode.NotFound, thieu.StatusCode);
            cmd.CommandText = "UPDATE CHUYENBAY SET DaXoa=1 WHERE MaChuyenBay=@Ma;";
            await cmd.ExecuteNonQueryAsync();
            using var xoa = await client.GetAsync(url);
            Assert.Equal(HttpStatusCode.BadRequest, xoa.StatusCode);
            cmd.CommandText = "UPDATE CHUYENBAY SET DaXoa=0, NgayGioKhoiHanh='20200101' WHERE MaChuyenBay=@Ma;";
            await cmd.ExecuteNonQueryAsync();
            using var quaGio = await client.GetAsync(url);
            Assert.Equal(HttpStatusCode.BadRequest, quaGio.StatusCode);
            using var ghiTre = await GuiFormAsync(client, "/dat-ve", null, dat);
            Assert.Equal(HttpStatusCode.BadRequest, ghiTre.StatusCode);
            Assert.Equal((0, 0), await DemChungTuAsync(cap));
        }
    }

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
            var preview = await client.GetStringAsync(FormUrl("/ban-ve",cap));
            var token = Token(preview);
            var truong = TruongHanhKhach(cap);
            truong["YDinh"] = Id(preview);
            truong["Buoc"] = "xem";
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
            var truong = TruongHanhKhach(cap);
            truong["CMND"] = cmnd;
            truong["DienThoai"] = dienThoai;
            using var tao = await GuiFormAsync(client, "/dat-ve", null, await ChuanBi(client,"/dat-ve",cap,truong));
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
            using var phanHoi = await GuiFormAsync(client, "/ban-ve", null, await ChuanBi(client,"/ban-ve",cap,truong));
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
            var dau = Regex.Match(trangXuat,"name=\"DauPhieu\" value=\"([A-F0-9]{64})\"").Groups[1].Value;
            Assert.NotEmpty(dau);
            using var sai = await GuiFormAsync(client,"/ban-ve/phieu/xuat",token,new()
            {
                ["maPhieuDat"]=maPhieu, ["DaThu"]="co", ["ThanhToan"]="POS", ["DauPhieu"]=new string('A',64)
            });
            Assert.Equal(HttpStatusCode.BadRequest,sai.StatusCode);
            using var daXuat = await GuiFormAsync(client, "/ban-ve/phieu/xuat", token, new()
            {
                ["maPhieuDat"] = maPhieu, ["ThanhToan"]="POS", ["DaThu"]="co", ["DauPhieu"]=dau,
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
            using var xuatLap = await GuiFormAsync(client, "/ban-ve/phieu/xuat", token, new() { ["maPhieuDat"] = maPhieu, ["ThanhToan"]="POS", ["DaThu"]="co", ["DauPhieu"]=dau });
            Assert.Equal(HttpStatusCode.Conflict, xuatLap.StatusCode);
            Assert.Contains(maVe,await client.GetStringAsync(urlPhieu));
            Assert.Contains(maVe,await client.GetStringAsync($"/ban-ve/phieu?maPhieuDat={maPhieu}"));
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
        var cap = await fixture.TaoCapAsync(1);
        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using (client)
        {
            var ban = await ChuanBi(client,"/ban-ve",cap);
            var dat = await ChuanBi(client,"/dat-ve",cap);
            await using var phien = fixture.TaoPhien();
            await using var cmd = await phien.CreateCommandAsync("UPDATE CT_HANGVE_CHUYENBAY SET SoGhe=0 WHERE MaChuyenBay=@Ma");
            cmd.Parameters.AddWithValue("@Ma",cap.MaChuyenBay);
            Assert.Equal(1,await cmd.ExecuteNonQueryAsync());
            foreach (var path in new[] { "/ban-ve", "/dat-ve" })
            {
                var form = WebUtility.HtmlDecode(await client.GetStringAsync(FormUrl(path, cap)));
                Assert.Contains("Không đủ ghế", form);
                Assert.DoesNotContain("data-tv4-form=", form);
                Assert.DoesNotContain("name=\"DaThu\"", form);
                using var hetGhe = await GuiFormAsync(client, path, null, path=="/ban-ve"?ban:dat);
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
    public async Task LoiKyThuat_500AnChiTietNoiBo()
    {
        var cap = await fixture.TaoCapAsync(1);
        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using (client)
        {
            var dat = await ChuanBi(client,"/dat-ve",cap);
            await DoiHanDatAsync(0);
            try
            {
                using var phanHoi = await GuiFormAsync(client, "/dat-ve", null, dat);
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
        var truong = TruongHanhKhach(cap);
        truong["TrangThai"] = "3";
        truong["MaNguoiDung"] = cap.MaNguoiDung.ToString();
        truong["GiaTien"] = "1";
        using var phanHoi = await GuiFormAsync(client, "/dat-ve", null, await ChuanBi(client,"/dat-ve",cap,truong));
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

    internal static async Task<string> DocHtmlAsync(HttpResponseMessage phanHoi) =>
        WebUtility.HtmlDecode(await phanHoi.Content.ReadAsStringAsync());

    internal static void KiemTraTienTrinh(string html, int buoc)
    {
        Assert.Equal(1, Regex.Matches(html, "aria-current=\"step\"").Count);
        Assert.Matches($"<li[^>]*data-step=\"{buoc}\"[^>]*aria-current=\"step\"", html);
        Assert.Equal(buoc == 4 ? 4 : buoc - 1, Regex.Matches(html, "class=\"tv4-progress-step tv4-step-done\"").Count);
    }

    internal static string FormUrl(string path, DuLieuChungTu cap) => $"{path}?maChuyenBay={cap.MaChuyenBay}&maHangVe={cap.MaHangVe}";

    internal static Dictionary<string, string> TruongHanhKhach(DuLieuChungTu cap) => new()
    {
        ["MaChuyenBay"] = cap.MaChuyenBay,
        ["MaHangVe"] = cap.MaHangVe,
        ["HoTenHanhKhach"] = "Hanh Khach Test",
        ["CMND"] = "012345678901",
        ["DienThoai"] = "0123456789",
    };

    internal async Task<(int Ve, int Phieu)> DemChungTuAsync(DuLieuChungTu cap)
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

    internal static string Id(string html) => Regex.Match(html,"name=\"YDinh\" value=\"([A-F0-9]{64})\"").Groups[1].Value;

    internal static string TokenGiaoDich(string html) => Token(Regex.Matches(html,@"<form\b[^>]*>.*?</form>",RegexOptions.Singleline)
        .Select(m=>m.Value).Single(f=>f.Contains("name=\"YDinh\"")));

    internal static async Task<Dictionary<string,string>> ChuanBi(HttpClient client,string path,DuLieuChungTu cap,
        Dictionary<string,string>? fields=null)
    {
        var html = await client.GetStringAsync(FormUrl(path,cap));
        var form = fields ?? TruongHanhKhach(cap);
        form["YDinh"] = Id(html);
        Assert.NotEmpty(form["YDinh"]);
        form["Buoc"] = "xem";
        if(path=="/ban-ve") form["ThanhToan"]="CASH";
        using var xem = await GuiFormAsync(client,path,TokenGiaoDich(html),form);
        Assert.Equal(HttpStatusCode.OK,xem.StatusCode);
        var summary = await xem.Content.ReadAsStringAsync();
        Assert.Contains("value=\"luu\"",summary);
        form["Buoc"]="luu";
        if(path=="/ban-ve") form["DaThu"]="co";
        form["__RequestVerificationToken"]=TokenGiaoDich(summary);
        return form;
    }

}

public sealed class HanMucHttpTests(GiaoDichHttpFixture fixture) : IClassFixture<GiaoDichHttpFixture>
{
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

}

public sealed class XacNhanHttpTests(GiaoDichHttpFixture fixture) : IClassFixture<GiaoDichHttpFixture>
{
    [DbFact]
    public async Task YDinh_CungPhien_HaiPost_ThuLai_Tamper()
    {
        foreach(var path in new[]{"/ban-ve","/dat-ve"})
        {
            var cap = await fixture.TaoCapAsync(5);
            var (client,_) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
            using var user = client;
            var form = await ChuanBi(client,path,cap);
            var (other,_) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
            using (other)
            {
                var csrf=TokenGiaoDich(await other.GetStringAsync(FormUrl(path,cap)));
                using var stolen=await GuiFormAsync(other,path,csrf,new(form));
                Assert.Equal(HttpStatusCode.BadRequest,stolen.StatusCode);
            }
            using var forged=await GuiFormAsync(user,path,null,new(form){["YDinh"]=new string('B',64)});
            Assert.Equal(HttpStatusCode.BadRequest,forged.StatusCode);
            using var them=await GuiFormAsync(user,path,null,new(form){["Ten2"]="Khách ngoài danh sách"});
            Assert.Equal(HttpStatusCode.BadRequest,them.StatusCode);
            using var wrong=await GuiFormAsync(user,path,null,new(form){["CMND"]="987654321"});
            Assert.Equal(HttpStatusCode.Conflict,wrong.StatusCode);
            using var pay=await GuiFormAsync(user,path,null,new(form){["DaThu"]="sai"});
            Assert.Equal(HttpStatusCode.BadRequest,pay.StatusCode);
            Assert.Equal((0,0),await new GiaoDichHttpTests(fixture).DemChungTuAsync(cap));
            var posts=await Task.WhenAll(GuiFormAsync(user,path,null,new(form)),GuiFormAsync(user,path,null,new(form)));
            var url=posts.First(r=>r.StatusCode==HttpStatusCode.Found).Headers.Location;
            Assert.NotNull(url);
            foreach(var response in posts)
            {
                Assert.True(response.StatusCode==HttpStatusCode.Conflict || response.StatusCode==HttpStatusCode.Found && response.Headers.Location==url);
                response.Dispose();
            }
            using var replay=await GuiFormAsync(user,path,null,form);
            Assert.Equal(url,replay.Headers.Location);
            Assert.Equal(path=="/ban-ve"?(1,0):(0,1),await new GiaoDichHttpTests(fixture).DemChungTuAsync(cap));
            using var next=await GuiFormAsync(user,path,null,await ChuanBi(user,path,cap));
            Assert.Equal(HttpStatusCode.Found,next.StatusCode);
            Assert.NotEqual(url,next.Headers.Location);
            Assert.Equal(path=="/ban-ve"?(2,0):(0,2),await new GiaoDichHttpTests(fixture).DemChungTuAsync(cap));
        }
    }

    [DbFact]
    public async Task GiaDoi_409_XacNhanLai_NhomNamNguoi()
    {
        foreach(var path in new[]{"/ban-ve","/dat-ve"})
        {
            var cap=await fixture.TaoCapAsync(5);
            var (client,_)=await fixture.DangNhapAsync(VaiTro.QuanLy);
            using var user=client;
            var form=TruongHanhKhach(cap);
            form["SoKhach"]="5";
            for(var i=2;i<=5;i++)
            {
                form["Ten"+i]="Khách "+i;
                form["Giay"+i]="00000000"+i;
                form["Sdt"+i]="0900000000";
            }
            await ChuanBi(user,path,cap,form);
            using var sua=await GuiFormAsync(user,path,null,new(form){["Ten2"]="Khách khác"});
            Assert.Equal(HttpStatusCode.Conflict,sua.StatusCode);
            if(path=="/ban-ve")
            {
                using var doi=await GuiFormAsync(user,path,null,new(form){["ThanhToan"]="QR"});
                Assert.Equal(HttpStatusCode.Conflict,doi.StatusCode);
            }
            await using var db=fixture.TaoPhien();
            await using var cmd=await db.CreateCommandAsync("UPDATE CHUYENBAY SET DonGia=140000 WHERE MaChuyenBay=@Ma");
            cmd.Parameters.AddWithValue("@Ma",cap.MaChuyenBay);
            Assert.Equal(1,await cmd.ExecuteNonQueryAsync());
            using var cu=await GuiFormAsync(user,path,null,form);
            Assert.Equal(HttpStatusCode.Conflict,cu.StatusCode);
            var html=await DocHtmlAsync(cu);
            Assert.Contains("147.000",html);
            Assert.Contains("126.000",html);
            Assert.Equal((0,0),await new GiaoDichHttpTests(fixture).DemChungTuAsync(cap));
            var moi=Id(html);
            Assert.NotEmpty(moi);
            Assert.NotEqual(form["YDinh"],moi);
            using var lap=await GuiFormAsync(user,path,null,form);
            Assert.Equal(HttpStatusCode.Gone,lap.StatusCode);
            form["YDinh"]=moi;
            form["Buoc"]="xem";
            form.Remove("DaThu");
            using var xem=await GuiFormAsync(user,path,TokenGiaoDich(html),form);
            Assert.Contains("735.000",await DocHtmlAsync(xem));
            form["Buoc"]="luu";
            if(path=="/ban-ve") form["DaThu"]="co";
            using var ok=await GuiFormAsync(user,path,null,form);
            Assert.Equal(HttpStatusCode.Found,ok.StatusCode);
            using var replay=await GuiFormAsync(user,path,null,form);
            Assert.Equal(ok.Headers.Location,replay.Headers.Location);
            Assert.Equal(path=="/ban-ve"?(5,0):(0,5),await new GiaoDichHttpTests(fixture).DemChungTuAsync(cap));
            cmd.CommandText=path=="/ban-ve"?
                "SELECT COUNT(*) FROM NHATKY n JOIN VE v ON n.DoiTuong=CONCAT('VE ',v.MaVe) WHERE v.MaChuyenBay=@Ma AND v.GiaTien=147000 AND JSON_VALUE(n.GiaTriMoi,'$.ThanhToan')='CASH'":
                "SELECT COUNT(*) FROM NHATKY n JOIN PHIEUDATCHO p ON n.DoiTuong=CONCAT('PHIEUDATCHO ',p.MaPhieuDat) WHERE p.MaChuyenBay=@Ma AND p.GiaTien=147000 AND JSON_VALUE(n.GiaTriMoi,'$.ThanhToan') IS NULL";
            Assert.Equal(5,(int)(await cmd.ExecuteScalarAsync())!);
        }
    }
}

public sealed class PhucHoiHttpTests(GiaoDichHttpFixture fixture) : IClassFixture<GiaoDichHttpFixture>
{
    [DbFact]
    public async Task HaiWorker_KhoiDongLai_IdCuKhongTuCapLai()
    {
        var cap = await fixture.TaoCapAsync(10);
        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using var user = client;
        var form = TruongHanhKhach(cap);
        form["SoKhach"] = "3";
        for (var i = 2; i <= 3; i++)
        {
            form["Ten"+i] = "Khách "+i;
            form["Giay"+i] = "00000000"+i;
            form["Sdt"+i] = "0900000000";
        }
        const string path = "/ban-ve";
        await ChuanBi(user,path,cap,form);
        async Task Thu(Uri uri)
        {
            var url = new Uri(uri,path).AbsoluteUri;
            using var kq = await GuiFormAsync(user,url,null,new(form));
            Assert.Equal(HttpStatusCode.BadRequest,kq.StatusCode);
            Assert.Contains("Không nhận diện được biểu mẫu",await DocHtmlAsync(kq));
        }
        string? location = null;
        await fixture.VoiWorkerKhacAsync(async uri =>
        {
            await Thu(uri);
            using var thanhCong = await GuiFormAsync(user,path,null,new(form));
            Assert.Equal(HttpStatusCode.Found,thanhCong.StatusCode);
            location = thanhCong.Headers.Location!.OriginalString;
            await Thu(uri);
            var html = await user.GetStringAsync(location);
            Assert.Equal(3,Regex.Matches(html,"href=\"/ban-ve/chi-tiet\\?maVe=VE[0-9]{13}\"")
                .Select(m=>m.Value).Distinct().Count());
        });
        var moi = await fixture.KhoiDongLaiAsync();
        await Thu(moi);
        var trang = await user.GetStringAsync(new Uri(moi,location!));
        Assert.Contains("VE",trang);
        Assert.DoesNotContain("Chứng từ cùng giao dịch",WebUtility.HtmlDecode(trang));
        Assert.Equal((3,0),await new GiaoDichHttpTests(fixture).DemChungTuAsync(cap));
    }
}
