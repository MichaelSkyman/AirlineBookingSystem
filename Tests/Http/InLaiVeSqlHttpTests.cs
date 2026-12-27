using System.Diagnostics;
using System.Net;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.TienIch;
using AirlineBooking.DAL.Data;
using AirlineBooking.DAL.GiaoDich;
using AirlineBooking.Tests.DAL;
using Xunit.Abstractions;

namespace AirlineBooking.Tests.Http;

public sealed class InLaiVeSqlHttpTests(GiaoDichHttpFixture fixture, ITestOutputHelper log)
    : IClassFixture<GiaoDichHttpFixture>
{
    [DbFact]
    public Task BanVe_InLai_KhoaPhanBo_VanCoLichVaGiaDaLuu() => KiemTraKhiKhoaAsync(khoaLich: false);

    [DbFact]
    public Task BanVe_InLai_KhoaLich_VanCoMaVeVaGiaDaLuu() => KiemTraKhiKhoaAsync(khoaLich: true);

    private async Task KiemTraKhiKhoaAsync(bool khoaLich)
    {
        var cap = await fixture.TaoCapAsync(4);
        var (client, _) = await fixture.DangNhapAsync(VaiTro.NhanVienBanVe);
        using var user = client;
        await using var phien = fixture.TaoPhien();
        var khoVe = new VeRepository(phien);
        var ve = await phien.ExecuteInTransactionAsync(
            ct => khoVe.ThemAsync(cap, null, DateTime.UtcNow.AddHours(7), ct));

        // Giá niêm yết đã đổi sau khi xuất. Mọi bản in phải dùng lại giá vé đã lưu.
        await using (var suaGia = await phien.CreateCommandAsync("UPDATE CHUYENBAY SET DonGia=900000 WHERE MaChuyenBay=@Ma;"))
        {
            suaGia.Parameters.Add("@Ma", System.Data.SqlDbType.VarChar, 10).Value = cap.MaChuyenBay;
            Assert.Equal(1, await suaGia.ExecuteNonQueryAsync());
        }

        async Task DocVeAsync(string route, string moc, bool coLich)
        {
            var watch = Stopwatch.StartNew();
            using var phanHoi = await user.GetAsync($"/ban-ve/{route}?maVe={ve.MaVe}");
            var html = WebUtility.HtmlDecode(await phanHoi.Content.ReadAsStringAsync());
            log.WriteLine($"{moc} {route}: HTTP {(int)phanHoi.StatusCode}, {watch.ElapsedMilliseconds} ms");
            Assert.Equal(HttpStatusCode.OK, phanHoi.StatusCode);
            Assert.Contains(ve.MaVe, html);
            Assert.Contains(ve.MaChuyenBay, html);
            Assert.Contains(ve.MaHangVe, html);
            Assert.Contains(DinhDangHelper.TienVnd(ve.GiaTien), html);
            Assert.DoesNotContain("945.000 VNĐ", html);
            if (route == "in") Assert.Contains("window.print()", html);
            if (coLich)
            {
                Assert.Contains("TVD → TVA", html);
                Assert.Contains("Thương gia", html);
            }
            else
            {
                Assert.Contains("Chưa tải được lịch bay bổ sung", html);
                Assert.DoesNotContain("TVD → TVA", html);
            }
        }

        await DocVeAsync("in", "before", coLich: true);
        await using var blocker = fixture.TaoPhien();
        await blocker.ExecuteInTransactionAsync(async ct =>
        {
            // TABLOCKX giữ đến cuối transaction và do fixture riêng sở hữu.
            var sql = khoaLich
                ? "SELECT COUNT(*) FROM CHUYENBAY WITH (TABLOCKX, HOLDLOCK);"
                : "SELECT COUNT(*) FROM CT_HANGVE_CHUYENBAY WITH (TABLOCKX, HOLDLOCK);";
            await using var hold = await blocker.CreateCommandAsync(sql, ct);
            Assert.True((int)(await hold.ExecuteScalarAsync(ct))! > 0);
            await DocVeAsync("in", "locked", coLich: !khoaLich);
            await DocVeAsync("chi-tiet", "locked", coLich: !khoaLich);
            return true;
        });

        await DocVeAsync("in", "released", coLich: true);
        Assert.Equal(ve, await khoVe.LayAsync(ve.MaVe));
        Assert.Equal((1, 0), await new GiaoDichHttpTests(fixture).DemChungTuAsync(cap));
    }
}
