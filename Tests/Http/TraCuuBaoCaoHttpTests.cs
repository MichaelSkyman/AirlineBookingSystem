using System.Data;
using System.Net;
using System.Text.RegularExpressions;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.Enums;
using AirlineBooking.Common.ThoiGian;
using AirlineBooking.DAL.Data;
using AirlineBooking.DAL.GiaoDich;
using AirlineBooking.Tests.DAL;
using ClosedXML.Excel;

namespace AirlineBooking.Tests.Http;

public sealed class TraCuuBaoCaoHttpTests(GiaoDichHttpFixture fixture) : IClassFixture<GiaoDichHttpFixture>
{
    [DbFact]
    public async Task TraCuu_HienThiSoGheTheoTrangThaiPhieuVaLocChuyenHetGhe()
    {
        var cap = await fixture.TaoCapAsync(3);
        var moc = new DateTime(2059, 12, 1, 8, 0, 0);
        await using var phien = fixture.TaoPhien();
        var khoPhieu = new PhieuDatChoRepository(phien);
        var khoVe = new VeRepository(phien);
        await phien.ExecuteInTransactionAsync(async ct =>
        {
            var daXuat = await khoPhieu.ThemAsync(cap, moc, ct);
            await khoVe.ThemAsync(cap, daXuat.MaPhieuDat, moc, ct);
            Assert.True(await khoPhieu.ChuyenTuDangChoAsync(daXuat.MaPhieuDat, TrangThaiPhieuDat.DaXuatVe, ct));
            var daHuy = await khoPhieu.ThemAsync(cap, moc, ct);
            Assert.True(await khoPhieu.ChuyenTuDangChoAsync(daHuy.MaPhieuDat, TrangThaiPhieuDat.DaHuy, ct));
            await khoPhieu.ThemAsync(cap, moc, ct);
        });

        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using var clientBanVe = client;
        var url = $"/tra-cuu?maChuyenBay={cap.MaChuyenBay}&maHangVe={cap.MaHangVe}&tuNgay=2060-01-01";
        var conGhe = WebUtility.HtmlDecode(await clientBanVe.GetStringAsync(url + "&chiConGhe=true"));
        Assert.Contains($"/tra-cuu/chi-tiet/{cap.MaChuyenBay}", conGhe);
        Assert.Matches(
            """<td class="text-end">3</td>\s*<td class="text-end">1</td>\s*<td class="text-end">1</td>\s*<td[^>]*text-success[^>]*>\s*1\s*</td>""",
            conGhe);

        await phien.ExecuteInTransactionAsync(async ct => { await khoVe.ThemAsync(cap, null, moc, ct); });
        var hetGhe = WebUtility.HtmlDecode(await clientBanVe.GetStringAsync(url));
        Assert.Contains($"/tra-cuu/chi-tiet/{cap.MaChuyenBay}", hetGhe);
        Assert.Contains("Hết ghế", hetGhe);
        Assert.DoesNotContain($"/ban-ve?maChuyenBay={cap.MaChuyenBay}", hetGhe);
        Assert.DoesNotContain($"/dat-ve?maChuyenBay={cap.MaChuyenBay}", hetGhe);

        var daLoc = WebUtility.HtmlDecode(await clientBanVe.GetStringAsync(url + "&chiConGhe=true"));
        Assert.DoesNotContain($"/tra-cuu/chi-tiet/{cap.MaChuyenBay}", daLoc);
        Assert.Contains("Không tìm thấy chuyến bay phù hợp.", daLoc);
    }

    [DbFact]
    public async Task BaoCao_ExcelThangVaNam_KhopDoanhThuVeVaGomChuyenKhongCoVe()
    {
        var thangMot = await fixture.TaoCapAsync(10);
        var thangHai = await fixture.TaoCapAsync(10);
        var chuyenKhongVe = await fixture.TaoCapAsync(10);
        var ngayBan = new DateTime(2000, 12, 30);
        await using var phien = fixture.TaoPhien();
        await phien.ExecuteInTransactionAsync(async ct =>
        {
            foreach (var (cap, ngayBay) in new[]
            {
                (thangMot, new DateTime(2001, 1, 31, 23, 59, 59)),
                (thangHai, new DateTime(2001, 2, 1)),
                (chuyenKhongVe, new DateTime(2001, 1, 1))
            })
            {
                await using var cmd = await phien.CreateCommandAsync(
                    "UPDATE CHUYENBAY SET NgayGioKhoiHanh = @Gio WHERE MaChuyenBay = @Ma;", ct);
                cmd.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = cap.MaChuyenBay;
                cmd.Parameters.Add("@Gio", SqlDbType.DateTime2).Value = ngayBay;
                Assert.Equal(1, await cmd.ExecuteNonQueryAsync(ct));
            }

            var khoVe = new VeRepository(phien);
            await khoVe.ThemAsync(thangMot with { GiaTien = 1_500_000m }, null, ngayBan, ct);
            await khoVe.ThemAsync(thangHai with { GiaTien = 2_500_000m }, null, ngayBan, ct);
            await new PhieuDatChoRepository(phien).ThemAsync(chuyenKhongVe with { GiaTien = 9_000_000m }, ngayBan, ct);
        });

        var (client, _) = await fixture.DangNhapAsync(VaiTro.QuanLy);
        using var clientQuanLy = client;
        using var fileThang = new MemoryStream(await clientQuanLy.GetByteArrayAsync(
            "/bao-cao/xuat-excel?loai=TheoThang&thang=1&nam=2001"));
        using var fileNam = new MemoryStream(await clientQuanLy.GetByteArrayAsync(
            "/bao-cao/xuat-excel?loai=TheoNam&nam=2001"));
        using var excelThang = new XLWorkbook(fileThang);
        using var excelNam = new XLWorkbook(fileNam);
        var bm51 = excelThang.Worksheet(1);
        var bm52 = excelNam.Worksheet(1);

        Assert.Equal(thangMot.MaChuyenBay, bm51.Cell(4, 2).GetString());
        Assert.Equal(1, bm51.Cell(4, 3).GetValue<int>());
        Assert.Equal(1_500_000m, bm51.Cell(4, 4).GetValue<decimal>());
        Assert.Equal(chuyenKhongVe.MaChuyenBay, bm51.Cell(5, 2).GetString());
        Assert.Equal(0, bm51.Cell(5, 3).GetValue<int>());
        Assert.Equal(0m, bm51.Cell(5, 4).GetValue<decimal>());
        Assert.Equal("Tổng cộng", bm51.Cell(6, 1).GetString());
        var tongThang = bm51.Cell(6, 4).GetValue<decimal>();
        Assert.Equal(1_500_000m, tongThang);

        for (var thang = 1; thang <= 12; thang++)
        {
            Assert.Equal($"Tháng {thang}", bm52.Cell(thang + 3, 2).GetString());
        }
        Assert.Equal(2, bm52.Cell(4, 3).GetValue<int>());
        Assert.Equal(tongThang, bm52.Cell(4, 4).GetValue<decimal>());
        Assert.Equal(2_500_000m, bm52.Cell(5, 4).GetValue<decimal>());
        Assert.Equal(0m, bm52.Cell(6, 4).GetValue<decimal>());
        Assert.Equal("Tổng cộng", bm52.Cell(16, 1).GetString());
        Assert.Equal(4_000_000m, bm52.Cell(16, 4).GetValue<decimal>());
        Assert.Equal(100m, bm52.Cell(16, 5).GetValue<decimal>());
    }

    [DbFact]
    public Task TraCuu_ChiTuNgay_GioiHan30NgayVaGiuKhoangKhiPhanTrang() => KiemTraKhoangNgayMotDauAsync(true);

    [DbFact]
    public Task TraCuu_ChiDenNgay_GioiHan30NgayVaGiuKhoangKhiPhanTrang() => KiemTraKhoangNgayMotDauAsync(false);

    private async Task KiemTraKhoangNgayMotDauAsync(bool chiTuNgay)
    {
        var tienTo = chiTuNgay ? "DF" : "DT";
        var maSanBay = chiTuNgay ? "DFR" : "DTR";
        await using (var phien = fixture.TaoPhien())
        await using (var cmd = await phien.CreateCommandAsync("""
            INSERT INTO SANBAY (MaSanBay, TenSanBay, ThanhPho) VALUES (@SanBay, CONCAT(N'Sân bay kiểm thử khoảng ngày ', @SanBay), N'Test');
            INSERT INTO CHUYENBAY (MaChuyenBay, MaSanBayDi, MaSanBayDen, NgayGioKhoiHanh, ThoiGianBay, DonGia)
            SELECT @TienTo + RIGHT('000' + CAST(n AS varchar(3)), 3), @SanBay, 'TVA',
                   DATEADD(day, n, CAST('2060-01-01T09:00:00' AS datetime2)), 90, 1000000
            FROM (VALUES (0),(1),(2),(3),(4),(5),(6),(7),(8),(9),(10),(11),(12),(13),(14),(15),(16),(17),(18),(19),(20)) x(n);
            INSERT INTO CHUYENBAY (MaChuyenBay, MaSanBayDi, MaSanBayDen, NgayGioKhoiHanh, ThoiGianBay, DonGia)
            SELECT @TienTo + Ma, @SanBay, 'TVA', Gio, 90, 1000000
            FROM (VALUES ('END',CAST('2060-01-31T23:59:00' AS datetime2)), ('BEF','2059-12-31T23:59:00'),
                         ('AFT','2060-02-01T00:00:00'), ('OLD','2058-01-01T09:00:00'), ('FUT','2062-01-01T09:00:00')) x(Ma,Gio);
            INSERT INTO CT_HANGVE_CHUYENBAY (MaChuyenBay, MaHangVe, SoGhe)
            SELECT MaChuyenBay, 'HV1', 10 FROM CHUYENBAY WHERE MaSanBayDi = @SanBay;
            """))
        {
            cmd.Parameters.Add("@SanBay", SqlDbType.VarChar, 10).Value = maSanBay;
            cmd.Parameters.Add("@TienTo", SqlDbType.VarChar, 2).Value = tienTo;
            await cmd.ExecuteNonQueryAsync();
        }

        var (client, _) = await fixture.DangNhapAsync(VaiTro.QuanLy);
        using (client)
        {
            var ngay = chiTuNgay ? "tuNgay=2060-01-01" : "denNgay=2060-01-31";
            var html = WebUtility.HtmlDecode(await client.GetStringAsync($"/tra-cuu?maSanBayDi={maSanBay}&{ngay}"));
            Assert.Contains("Tìm thấy <strong>22</strong>", html);
            Assert.Matches("id=\"tuNgay\"[^>]*value=\"2060-01-01\"", html);
            Assert.Matches("id=\"denNgay\"[^>]*value=\"2060-01-31\"", html);

            var trangHai = Regex.Match(html, "href=\"([^\"]*trang=2[^\"]*)\"");
            Assert.True(trangHai.Success);
            var lienKet = trangHai.Groups[1].Value;
            Assert.Contains($"maSanBayDi={maSanBay}", lienKet);
            Assert.Contains("tuNgay=2060-01-01", lienKet);
            Assert.Contains("denNgay=2060-01-31", lienKet);
            var htmlHai = WebUtility.HtmlDecode(await client.GetStringAsync(lienKet));
            Assert.Contains("Tìm thấy <strong>22</strong>", htmlHai);

            string[] MaKetQua(string noiDung) => Regex.Matches(noiDung, "/tra-cuu/chi-tiet/(" + tienTo + "[A-Z0-9]+)")
                .Select(x => x.Groups[1].Value).Distinct().ToArray();
            var trangMot = MaKetQua(html);
            var trangCuoi = MaKetQua(htmlHai);
            Assert.Equal(20, trangMot.Length);
            Assert.Equal(2, trangCuoi.Length);
            Assert.Empty(trangMot.Intersect(trangCuoi));
            var tatCa = trangMot.Concat(trangCuoi).ToHashSet();
            Assert.True(tatCa.SetEquals(Enumerable.Range(0, 21).Select(n => tienTo + n.ToString("000")).Append(tienTo + "END")));
        }
    }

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
            Assert.Contains("Đặt trước", html);
            using var lich = await client.GetAsync("/chuyen-bay");
            Assert.Equal(HttpStatusCode.Forbidden, lich.StatusCode);
        }
    }

    [DbFact]
    public async Task TraCuu_QuaHanDatNhungChuaKhoiHanh_ChiBatBanVe()
    {
        // Một giờ nữa có thể sang ngày hôm sau, nhưng luôn chưa đủ quy định đặt trước hai ngày.
        var soNgayDatCu = await DoiSoNgayDatAsync(2);
        try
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
        finally { await DoiSoNgayDatAsync(soNgayDatCu); }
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

    [DbFact]
    public Task TraCuu_TimeoutSanBay_HienLoiNghiepVuVaPhucHoi() => KiemTraTimeoutBoLocAsync("SANBAY");

    [DbFact]
    public Task TraCuu_TimeoutHangVe_HienLoiNghiepVuVaPhucHoi() => KiemTraTimeoutBoLocAsync("HANGVE");

    [DbFact]
    public Task TraCuu_TimeoutThamSo_HienLoiNghiepVuVaPhucHoi() => KiemTraTimeoutBoLocAsync("THAMSO");

    private async Task KiemTraTimeoutBoLocAsync(string bang)
    {
        var (client, _) = await fixture.DangNhapAsync(VaiTro.QuanLy);
        using (client)
        {
            await using var khoa = fixture.TaoPhien();
            await khoa.BeginTransactionAsync();
            try
            {
                // Tên bảng chỉ lấy từ ba ca kiểm thử cố định ở trên.
                await using (var cmd = await khoa.CreateCommandAsync($"SELECT TOP 1 * FROM {bang} WITH (TABLOCKX, HOLDLOCK);"))
                    await cmd.ExecuteScalarAsync();
                using var phanHoi = await client.GetAsync("/tra-cuu");
                Assert.Equal(HttpStatusCode.OK, phanHoi.StatusCode);
                Assert.Contains("thu hẹp", WebUtility.HtmlDecode(await phanHoi.Content.ReadAsStringAsync()));
            }
            finally { await khoa.RollbackAsync(); }
            var binhThuong = WebUtility.HtmlDecode(await client.GetStringAsync("/tra-cuu"));
            Assert.DoesNotContain("thu hẹp", binhThuong);
            Assert.Contains("Tìm thấy", binhThuong);
        }
    }

    [DbFact]
    public async Task TraCuu_MaQuaDaiKhongDuocCatThanhMaHopLe()
    {
        const string maCb = "TV2MAX001";
        await using (var phien = fixture.TaoPhien())
        await using (var cmd = await phien.CreateCommandAsync("""
            INSERT INTO SANBAY (MaSanBay,TenSanBay,ThanhPho) VALUES ('ABCDEFGHIJ', N'Sân bay biên độ dài', N'Test');
            INSERT INTO HANGVE (MaHangVe,TenHangVe,TiLeDonGia) VALUES ('ZYXWVUTSRQ', N'Hạng biên độ dài',100);
            INSERT INTO CHUYENBAY (MaChuyenBay,MaSanBayDi,MaSanBayDen,NgayGioKhoiHanh,ThoiGianBay,DonGia)
            VALUES ('TV2MAX001','ABCDEFGHIJ','TVA','2060-01-10T09:00:00',90,1000000);
            INSERT INTO CT_HANGVE_CHUYENBAY (MaChuyenBay,MaHangVe,SoGhe) VALUES ('TV2MAX001','ZYXWVUTSRQ',10);
            """))
            await cmd.ExecuteNonQueryAsync();
        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using (client)
        {
            const string ky = "tuNgay=2060-01-01&denNgay=2060-01-31";
            var hopLe = WebUtility.HtmlDecode(await client.GetStringAsync($"/tra-cuu?{ky}&maSanBayDi=ABCDEFGHIJ&maHangVe=ZYXWVUTSRQ"));
            Assert.Contains($"/tra-cuu/chi-tiet/{maCb}", hopLe);
            foreach (var (loc, nhan) in new[] { ("maSanBayDi=ABCDEFGHIJK", "Mã sân bay đi"), ("maHangVe=ZYXWVUTSRQX", "Mã hạng vé") })
            {
                var html = WebUtility.HtmlDecode(await client.GetStringAsync($"/tra-cuu?{ky}&{loc}"));
                Assert.Contains(nhan, html);
                Assert.DoesNotContain($"/tra-cuu/chi-tiet/{maCb}", html);
            }
        }
    }

    private async Task<int> DoiSoNgayDatAsync(int giaTri)
    {
        await using var phien = fixture.TaoPhien();
        await using var cmd = await phien.CreateCommandAsync("""
            UPDATE THAMSO SET GiaTri=@Moi OUTPUT DELETED.GiaTri
            WHERE TenThamSo='SoNgayDatVeTruocToiThieu';
            """);
        cmd.Parameters.Add("@Moi", SqlDbType.Int).Value = giaTri;
        return (int)(await cmd.ExecuteScalarAsync())!;
    }
}
