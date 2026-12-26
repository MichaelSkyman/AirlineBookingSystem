using System.Data;
using System.Diagnostics;
using System.Net;
using AirlineBooking.BLL.BaoMat;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.DAL.Data;
using AirlineBooking.Tests.DAL;
using Xunit.Abstractions;
using static AirlineBooking.Tests.Http.GiaoDichHttpFixture;

namespace AirlineBooking.Tests.Http;

public sealed class TaiHeThongTv1HttpTests(GiaoDichHttpFixture fixture, ITestOutputHelper output)
    : IClassFixture<GiaoDichHttpFixture>
{
    [DbFact]
    public Task Tai10NguoiDungDongThoi_DangNhapTraCuuBaoCaoVaPhanQuyen() => ChayTaiAsync(10);

    [DbFact]
    public Task Tai20NguoiDungDongThoi_DangNhapTraCuuBaoCaoVaPhanQuyen() => ChayTaiAsync(20);

    private async Task ChayTaiAsync(int soNguoi)
    {
        var nguoiDung = await TaoTaiKhoanQuanLyAsync(soNguoi);
        var clients = new List<HttpClient>(soNguoi);
        var tokens = new List<string>(soNguoi);

        try
        {
            for (var i = 0; i < soNguoi; i++)
            {
                var client = fixture.TaoClient();
                clients.Add(client);
                var html = await client.GetStringAsync("/dang-nhap");
                tokens.Add(Token(html));
            }

            // 1. Đăng nhập đồng thời (BCrypt + Cookie Auth).
            // Tổng số POST qua hai lượt (10 + 20 = 30) nằm dưới ngưỡng mặc định RateLimitIPMoiPhut = 60.
            var mauDangNhap = await DoDongThoiAsync("dang-nhap", soNguoi, async i =>
            {
                using var res = await GuiFormAsync(clients[i], "/dang-nhap", tokens[i], new()
                {
                    ["TenDangNhap"] = nguoiDung[i].Ten,
                    ["MatKhau"] = nguoiDung[i].MatKhau,
                });
                Assert.Equal(HttpStatusCode.Found, res.StatusCode);
                Assert.DoesNotContain("/dang-nhap", res.Headers.Location?.OriginalString ?? "", StringComparison.OrdinalIgnoreCase);
            });
            Assert.Equal(soNguoi, mauDangNhap.Count);

            // 2. Tra cứu chuyến bay đồng thời (PE-1 < 2s).
            var mauTraCuu = await DoDongThoiAsync("tra-cuu", soNguoi, async i =>
            {
                using var res = await clients[i].GetAsync("/tra-cuu");
                Assert.Equal(HttpStatusCode.OK, res.StatusCode);
            });
            Assert.True(TinhP95(mauTraCuu) < 2000, $"PE-1 vượt 2000ms với {soNguoi} user (p95={TinhP95(mauTraCuu):F2}ms).");

            // 3. Báo cáo tháng đồng thời (PE-2 < 5s).
            var mauBaoCao = await DoDongThoiAsync("bao-cao", soNguoi, async i =>
            {
                using var res = await clients[i].GetAsync("/bao-cao");
                Assert.Equal(HttpStatusCode.OK, res.StatusCode);
            });
            Assert.True(TinhP95(mauBaoCao) < 5000, $"PE-2 vượt 5000ms với {soNguoi} user (p95={TinhP95(mauBaoCao):F2}ms).");

            // 4. Kiểm tra từ chối quyền quản trị tài khoản đồng thời (SE-3 -> HTTP 403).
            var mauCam = await DoDongThoiAsync("tai-khoan-403", soNguoi, async i =>
            {
                using var res = await clients[i].GetAsync("/tai-khoan");
                Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
            });
            Assert.Equal(soNguoi, mauCam.Count);
        }
        finally
        {
            foreach (var client in clients)
            {
                client.Dispose();
            }
        }
    }

    private async Task<List<(string Ten, string MatKhau)>> TaoTaiKhoanQuanLyAsync(int soLuong)
    {
        var hasher = new BcryptMatKhauHasher();
        var ketQua = new List<(string Ten, string MatKhau)>(soLuong);
        await using var phien = fixture.TaoPhien();
        await phien.ExecuteInTransactionAsync(async ct =>
        {
            for (var i = 0; i < soLuong; i++)
            {
                var ten = "t1load" + Guid.NewGuid().ToString("N")[..12];
                var matKhau = "T1!" + Guid.NewGuid().ToString("N")[..12];
                await using var cmd = await phien.CreateCommandAsync(
                    """
                    INSERT INTO NGUOIDUNG (TenDangNhap, MatKhauBam, HoTen, VaiTro)
                    VALUES (@Ten, @Bam, N'TV1 Load Test', @VaiTro);
                    """, ct);
                cmd.Parameters.Add("@Ten", SqlDbType.VarChar, 50).Value = ten;
                cmd.Parameters.Add("@Bam", SqlDbType.VarChar, 255).Value = hasher.Bam(matKhau);
                cmd.Parameters.Add("@VaiTro", SqlDbType.NVarChar, 30).Value = VaiTro.QuanLy;
                await cmd.ExecuteNonQueryAsync(ct);
                ketQua.Add((ten, matKhau));
            }
        });
        return ketQua;
    }

    private async Task<List<double>> DoDongThoiAsync(string buoc, int soNguoi, Func<int, Task> thaoTac)
    {
        var batDau = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var tacVu = Enumerable.Range(0, soNguoi).Select(async i =>
        {
            await batDau.Task;
            var sw = Stopwatch.StartNew();
            await thaoTac(i);
            sw.Stop();
            return sw.Elapsed.TotalMilliseconds;
        }).ToArray();

        batDau.SetResult();
        var mau = (await Task.WhenAll(tacVu)).OrderBy(x => x).ToList();
        var p95 = TinhP95(mau);
        output.WriteLine(
            $"TV1_METRIC,{buoc},{soNguoi},{mau.Average():F2},{p95:F2},{mau[^1]:F2}");
        return mau;
    }

    private static double TinhP95(IReadOnlyList<double> sortedMs) =>
        sortedMs[Math.Clamp((int)Math.Ceiling(sortedMs.Count * 0.95) - 1, 0, sortedMs.Count - 1)];
}
