using System.Data;
using System.Diagnostics;
using System.Net;
using System.Text.RegularExpressions;
using AirlineBooking.BLL.BaoMat;
using AirlineBooking.DAL.Data;
using AirlineBooking.DAL.GiaoDich;
using AirlineBooking.Tests.DAL;

namespace AirlineBooking.Tests.Http;

public sealed class GiaoDichHttpFixture : IAsyncLifetime
{
    private readonly GiaoDichSqlFixture _db = new();
    private Process? _web;
    private Uri? _diaChi;

    public async Task InitializeAsync()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(DbFactAttribute.TenBien)))
        {
            return;
        }

        await _db.InitializeAsync();
        try
        {
            _diaChi = await KhoiDongWebAsync();
        }
        catch
        {
            await DisposeAsync();
            throw;
        }
    }

    public HttpClient TaoClient() => new(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = true })
    {
        BaseAddress = _diaChi,
    };

    public DbSession TaoPhien() => _db.TaoPhien();

    public Task<DuLieuChungTu> TaoCapAsync(int soGhe) => _db.TaoCapAsync(soGhe);

    public async Task<(HttpClient Client, int Actor)> DangNhapAsync(string vaiTro)
    {
        var ten = "ui" + Guid.NewGuid().ToString("N");
        var matKhau = "Ui9!" + Guid.NewGuid().ToString("N");
        await using var phien = TaoPhien();
        await using var cmd = await phien.CreateCommandAsync(
            """
            INSERT INTO NGUOIDUNG (TenDangNhap, MatKhauBam, HoTen, VaiTro)
            OUTPUT INSERTED.MaNguoiDung VALUES (@Ten, @Bam, 'UI Fixture', @VaiTro);
            """);
        cmd.Parameters.Add("@Ten", SqlDbType.VarChar, 50).Value = ten;
        cmd.Parameters.Add("@Bam", SqlDbType.VarChar, 255).Value = new BcryptMatKhauHasher().Bam(matKhau);
        cmd.Parameters.Add("@VaiTro", SqlDbType.NVarChar, 30).Value = vaiTro;
        var actor = (int)(await cmd.ExecuteScalarAsync())!;

        var client = TaoClient();
        try
        {
            var form = await client.GetStringAsync("/dang-nhap");
            using var ketQua = await GuiFormAsync(client, "/dang-nhap", Token(form),
                new() { ["TenDangNhap"] = ten, ["MatKhau"] = matKhau });
            Assert.Equal(HttpStatusCode.Found, ketQua.StatusCode);
            return (client, actor);
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    public static string Token(string html)
    {
        var match = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.True(match.Success, "Trang phải có antiforgery token.");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    public static async Task<HttpResponseMessage> GuiFormAsync(
        HttpClient client, string path, string? token, Dictionary<string, string> truong)
    {
        if (token is not null)
        {
            truong["__RequestVerificationToken"] = token;
        }

        using var form = new FormUrlEncodedContent(truong);
        return await client.PostAsync(path, form);
    }

    public async Task DisposeAsync()
    {
        try
        {
            if (_web is { } web)
            {
                if (!web.HasExited)
                {
                    web.Kill(entireProcessTree: true);
                    await web.WaitForExitAsync();
                }

                web.Dispose();
                _web = null;
            }
        }
        finally
        {
            await _db.DisposeAsync();
        }
    }

    internal async Task<Uri> KhoiDongLaiAsync()
    {
        var host = _web!;
        host.Kill(entireProcessTree: true);
        await host.WaitForExitAsync();
        host.Dispose();
        _web = null;
        _diaChi = await KhoiDongWebAsync();
        return _diaChi;
    }

    internal async Task VoiWorkerKhacAsync(Func<Uri,Task> test)
    {
        Process? phu = null;
        try { await test(await KhoiDongWebAsync(p => phu = p)); }
        finally
        {
            if (phu != null)
            {
                if (!phu.HasExited) phu.Kill(entireProcessTree: true);
                await phu.WaitForExitAsync();
                phu.Dispose();
            }
        }
    }

    private async Task<Uri> KhoiDongWebAsync(Action<Process>? nhan = null)
    {
        var bin = new DirectoryInfo(AppContext.BaseDirectory);
        var config = bin.Parent!.Name;
        var goc = bin.Parent;
        while (goc is not null && !File.Exists(Path.Combine(goc.FullName, "AirlineBookingSystem.sln")))
        {
            goc = goc.Parent;
        }

        var web = Path.Combine(goc?.FullName ?? throw new DirectoryNotFoundException("Thiếu solution."), "Web");
        var dll = Path.Combine(web, "bin", config, "net8.0", "AirlineBooking.Web.dll");
        if (!File.Exists(dll))
        {
            throw new FileNotFoundException("Build toàn bộ solution trước khi chạy HTTP integration tests.", dll);
        }

        var info = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
        {
            WorkingDirectory = web,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        info.ArgumentList.Add(dll);
        info.Environment["DOTNET_ENVIRONMENT"] = "Development";
        info.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        info.Environment["ASPNETCORE_URLS"] = "http://127.0.0.1:0";
        info.Environment["ConnectionStrings__AirlineBooking"] = _db.ChuoiKetNoi;
        info.Environment["Logging__LogLevel__Microsoft.Hosting.Lifetime"] = "Information";

        var diaChi = new TaskCompletionSource<Uri>(TaskCreationOptions.RunContinuationsAsynchronously);
        var host = Process.Start(info) ?? throw new InvalidOperationException("Không khởi động được host MVC.");
        if (nhan == null) _web = host;
        else nhan(host);
        host.OutputDataReceived += (_, args) =>
        {
            const string dauDong = "Now listening on: ";
            var dong = args.Data?.Trim();
            if (dong?.StartsWith(dauDong, StringComparison.Ordinal) == true
                && Uri.TryCreate(dong[dauDong.Length..], UriKind.Absolute, out var uri))
            {
                diaChi.TrySetResult(uri);
            }
        };
        host.ErrorDataReceived += (_, _) => { };
        host.Exited += (_, _) => diaChi.TrySetException(new InvalidOperationException($"Host MVC dừng với mã {host.ExitCode}."));
        host.EnableRaisingEvents = true;
        host.BeginOutputReadLine();
        host.BeginErrorReadLine();
        return await diaChi.Task.WaitAsync(TimeSpan.FromSeconds(30));
    }
}
