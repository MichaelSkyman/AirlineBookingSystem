using System.Data;
using System.Diagnostics;
using System.Net;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.Enums;
using AirlineBooking.Common.TienIch;
using AirlineBooking.DAL.Data;
using AirlineBooking.DAL.GiaoDich;
using AirlineBooking.Tests.DAL;
using Xunit.Abstractions;

namespace AirlineBooking.Tests.Http;

public sealed class InLaiPhieuSqlHttpTests(GiaoDichHttpFixture fixture, ITestOutputHelper log)
    : IClassFixture<GiaoDichHttpFixture>
{
    [DbFact]
    public Task KhoaPhanBo_VanInPhieuVaHanDaXacMinh() => KiemTraKhiKhoaAsync(Bang.PhanBo);

    [DbFact]
    public Task KhoaQuyDinh_VanInPhieu_NhungKhongTheThuTien() => KiemTraKhiKhoaAsync(Bang.QuyDinh);

    [DbFact]
    public Task KhoaLich_VanInPhieuVaGiaDaLuu() => KiemTraKhiKhoaAsync(Bang.Lich);

    private enum Bang { PhanBo, QuyDinh, Lich }

    private async Task KiemTraKhiKhoaAsync(Bang bang)
    {
        var cap = await fixture.TaoCapAsync(2);
        using var client = (await fixture.DangNhapAsync(VaiTro.NhanVienBanVe)).Client;
        await using var phien = fixture.TaoPhien();
        var repo = new PhieuDatChoRepository(phien);
        var phieu = await phien.ExecuteInTransactionAsync(ct => repo.ThemAsync(cap, DateTime.UtcNow.AddHours(7), ct));
        await using (var suaGia = await phien.CreateCommandAsync("UPDATE CHUYENBAY SET DonGia=900000 WHERE MaChuyenBay=@Ma;"))
        {
            suaGia.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = cap.MaChuyenBay;
            Assert.Equal(1, await suaGia.ExecuteNonQueryAsync());
        }

        async Task DocBanInAsync(string moc, bool coLich, bool coHan)
        {
            var watch = Stopwatch.StartNew();
            using var response = await client.GetAsync($"/dat-ve/phieu/in?maPhieuDat={phieu.MaPhieuDat}");
            var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
            log.WriteLine($"{bang} {moc}: print HTTP {(int)response.StatusCode}, {watch.ElapsedMilliseconds} ms");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains(phieu.MaPhieuDat, html);
            Assert.Contains(DinhDangHelper.TienVnd(phieu.GiaTien), html);
            Assert.DoesNotContain("945.000 VNĐ", html);
            Assert.Contains("window.print()", html);
            Assert.DoesNotContain("name=\"DaThu\"", html);
            Assert.Equal(coLich, html.Contains("TVD → TVA", StringComparison.Ordinal));
            Assert.Equal(coHan, html.Contains("Xuất vé trước", StringComparison.Ordinal));
            if (!coLich) Assert.Contains("Chưa tải được lịch bay bổ sung", html);
            if (coLich && !coHan) Assert.Contains("Chưa xác minh được hạn xuất vé", html);
        }

        async Task KiemTraThuTienAsync(string moc, HttpStatusCode status, bool hien)
        {
            using var response = await client.GetAsync($"/ban-ve/phieu?maPhieuDat={phieu.MaPhieuDat}");
            string html = await response.Content.ReadAsStringAsync();
            log.WriteLine($"{bang} {moc}: issue screen HTTP {(int)response.StatusCode}, expect payment controls={hien}");
            Assert.Equal(status, response.StatusCode);
            foreach (var field in new[] { "name=\"ThanhToan\"", "name=\"DaThu\"", "name=\"DauPhieu\"", "/ban-ve/phieu/xuat", "data-tv4-payment" })
                Assert.Equal(hien, html.Contains(field, StringComparison.OrdinalIgnoreCase));
        }

        await DocBanInAsync("before", true, true);
        if (bang == Bang.QuyDinh)
            await KiemTraThuTienAsync("before", HttpStatusCode.OK, true);

        await using var blocker = fixture.TaoPhien();
        await blocker.ExecuteInTransactionAsync(async ct =>
        {
            var sql = bang switch
            {
                Bang.PhanBo => "SELECT COUNT(*) FROM CT_HANGVE_CHUYENBAY WITH (TABLOCKX,HOLDLOCK);",
                Bang.QuyDinh => "SELECT COUNT(*) FROM THAMSO WITH (TABLOCKX,HOLDLOCK);",
                Bang.Lich => "SELECT COUNT(*) FROM CHUYENBAY WITH (TABLOCKX,HOLDLOCK);",
                _ => throw new ArgumentOutOfRangeException(nameof(bang))
            };
            await using var hold = await blocker.CreateCommandAsync(sql, ct);
            Assert.True((int)(await hold.ExecuteScalarAsync(ct))! > 0);
            if (bang == Bang.QuyDinh)
                await KiemTraThuTienAsync("locked", HttpStatusCode.InternalServerError, false);
            await DocBanInAsync("locked", bang != Bang.Lich, bang == Bang.PhanBo);
            return true;
        });

        await DocBanInAsync("released", true, true);
        if (bang == Bang.QuyDinh)
            await KiemTraThuTienAsync("released", HttpStatusCode.OK, true);
        Assert.Equal(phieu, await repo.LayAsync(phieu.MaPhieuDat));
        Assert.Equal(TrangThaiPhieuDat.DangCho, phieu.TrangThai);
        Assert.Null(await new VeRepository(phien).MaVeTheoPhieuAsync(phieu.MaPhieuDat));
    }
}
