using System.Data;
using System.Diagnostics;
using AirlineBooking.BLL;
using AirlineBooking.BLL.GiaoDich;
using AirlineBooking.BLL.HeThong;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Enums;
using AirlineBooking.Common.HeThong;
using AirlineBooking.Common.Loi;
using AirlineBooking.Common.ThoiGian;
using AirlineBooking.DAL;
using AirlineBooking.DAL.Data;
using AirlineBooking.DAL.GiaoDich;
using AirlineBooking.Tests.DAL;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Xunit.Abstractions;

namespace AirlineBooking.Tests.BLL;

public sealed class GiaoDichTaiTests(GiaoDichSqlFixture fixture, ITestOutputHelper output) : IClassFixture<GiaoDichSqlFixture>
{
    private static readonly DateTime GioGiaoDich = new(2059, 12, 30, 12, 0, 0);
    private const int SoLuot = 4;

    [DbFact]
    public Task BanBan_TranhGheCuoi() => ChayTranhAsync("Ban-Ban", ThaoTac.Ban, ThaoTac.Ban);

    [DbFact]
    public Task DatDat_TranhGheCuoi() => ChayTranhAsync("Dat-Dat", ThaoTac.Dat, ThaoTac.Dat);

    [DbFact]
    public Task BanDat_TranhGheCuoi() => ChayTranhAsync("Ban-Dat", ThaoTac.Ban, ThaoTac.Dat);

    [DbFact]
    public Task XuatXuat_CungPhieu() => ChayTranhAsync("Xuat-Xuat", ThaoTac.Xuat, ThaoTac.Xuat);

    [DbFact]
    public Task HuyHuy_CungPhieu() => ChayTranhAsync("Huy-Huy", ThaoTac.Huy, ThaoTac.Huy);

    [DbFact]
    public Task XuatHuy_CungPhieu() => ChayTranhAsync("Xuat-Huy", ThaoTac.Xuat, ThaoTac.Huy);

    [DbFact]
    public Task NhieuCap_BanVaCapMaVe() => ChayNhieuCapAsync("Ban-nhieu-cap", ThaoTac.Ban);

    [DbFact]
    public Task NhieuCap_DatVaCapMaPhieu() => ChayNhieuCapAsync("Dat-nhieu-cap", ThaoTac.Dat);

    [DbFact]
    public Task NhieuCap_XuatVe() => ChayNhieuCapAsync("Xuat-nhieu-cap", ThaoTac.Xuat);

    [DbFact]
    public Task NhieuCap_HuyPhieu() => ChayNhieuCapAsync("Huy-nhieu-cap", ThaoTac.Huy);

    private async Task ChayTranhAsync(string ten, ThaoTac thaoTacDau, ThaoTac thaoTacSau)
    {
        var tacNhan = await TaoTacNhanAsync();
        await using var provider = TaoProvider();
        await ChayLuotTranhAsync(provider, tacNhan, 2, thaoTacDau, thaoTacSau, 0);
        foreach (var muc in new[] { 2, 10, 20 })
        {
            var mau = new List<KetQua>(muc * SoLuot);
            for (var luot = 0; luot < SoLuot; luot++)
            {
                mau.AddRange(await ChayLuotTranhAsync(provider, tacNhan, muc, thaoTacDau, thaoTacSau, luot));
            }

            BaoCao(ten, muc, mau);
        }
    }

    private async Task<KetQua[]> ChayLuotTranhAsync(ServiceProvider provider, int[] tacNhan, int muc,
        ThaoTac thaoTacDau, ThaoTac thaoTacSau, int luot)
    {
        var cap = await fixture.TaoCapAsync(1);
        var phieu = await TaoPhieuNeuCanAsync(cap, thaoTacDau);
        var yeuCau = Enumerable.Range(0, muc).Select(i =>
            new YeuCau((i + luot) % 2 == 0 ? thaoTacDau : thaoTacSau, cap, phieu)).ToArray();
        var moc = await LayMocAuditAsync();
        var ketQua = await ChayDongThoiAsync(provider, tacNhan, yeuCau);
        var thanhCong = Assert.Single(ketQua.Where(k => k.Ma is not null));
        Assert.All(ketQua.Where(k => k.Ma is null), k => Assert.Equal("409", k.Loi));
        await XacNhanChungTuAsync(cap, phieu, [thanhCong]);
        await XacNhanAuditAsync(moc, [thanhCong]);
        return ketQua;
    }

    private async Task ChayNhieuCapAsync(string ten, ThaoTac thaoTac)
    {
        var tacNhan = await TaoTacNhanAsync();
        await using var provider = TaoProvider();
        await ChayLuotNhieuCapAsync(provider, tacNhan, 1, thaoTac);
        var maDaCap = new HashSet<string>(StringComparer.Ordinal);
        foreach (var muc in new[] { 1, 10, 20 })
        {
            var mau = new List<KetQua>(muc * SoLuot);
            for (var luot = 0; luot < SoLuot; luot++)
            {
                var ketQua = await ChayLuotNhieuCapAsync(provider, tacNhan, muc, thaoTac);
                foreach (var k in ketQua.Where(k => k.YeuCau.ThaoTac != ThaoTac.Huy))
                {
                    Assert.True(maDaCap.Add(k.Ma!), $"Mã đã cấp trùng: {k.Ma}");
                }

                mau.AddRange(ketQua);
            }

            BaoCao(ten, muc, mau);
        }
    }

    private async Task<KetQua[]> ChayLuotNhieuCapAsync(ServiceProvider provider, int[] tacNhan, int muc, ThaoTac thaoTac)
    {
        var yeuCau = new YeuCau[muc];
        for (var i = 0; i < muc; i++)
        {
            var cap = await fixture.TaoCapAsync(1);
            yeuCau[i] = new YeuCau(thaoTac, cap, await TaoPhieuNeuCanAsync(cap, thaoTac));
        }

        var moc = await LayMocAuditAsync();
        var ketQua = await ChayDongThoiAsync(provider, tacNhan, yeuCau);
        Assert.All(ketQua, k => Assert.True(k.Ma is not null, $"{k.YeuCau.ThaoTac}: {k.Loi}"));
        foreach (var k in ketQua)
        {
            await XacNhanChungTuAsync(k.YeuCau.Cap, k.YeuCau.MaPhieu, [k]);
        }

        await XacNhanAuditAsync(moc, ketQua);
        return ketQua;
    }

    private ServiceProvider TaoProvider()
    {
        var services = new ServiceCollection();
        services.AddDal(fixture.ChuoiKetNoi).AddBll();
        services.AddSingleton<IDongHo>(new DongHoGia { BayGio = GioGiaoDich });
        services.AddScoped<AuthGia>();
        services.AddScoped<IAuthContext>(p => p.GetRequiredService<AuthGia>());
        return services.BuildServiceProvider(validateScopes: true);
    }

    private static Task<KetQua[]> ChayDongThoiAsync(ServiceProvider provider, int[] tacNhan, YeuCau[] cacYeuCau)
    {
        var batDau = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        async Task<KetQua> ChayAsync(YeuCau yeuCau, int actor)
        {
            await using var scope = provider.CreateAsyncScope();
            var dichVu = scope.ServiceProvider;
            var auth = dichVu.GetRequiredService<AuthGia>();
            auth.MaNguoiDung = actor;
            auth.VaiTro = VaiTro.NhanVienBanVe;
            var banVe = dichVu.GetRequiredService<IBanVeService>();
            var datVe = dichVu.GetRequiredService<IDatVeService>();
            var cap = yeuCau.Cap;
            var form = new YeuCauGiaoDichDto(cap.MaChuyenBay, cap.MaHangVe,
                cap.HanhKhach.HoTenHanhKhach, cap.HanhKhach.CMND, cap.HanhKhach.DienThoai);

            await batDau.Task;
            var batDauXuLy = Stopwatch.GetTimestamp();
            string? ma = null;
            string? loi = null;
            try
            {
                switch (yeuCau.ThaoTac)
                {
                    case ThaoTac.Ban:
                        ma = (await banVe.BanTrucTiepAsync(form)).MaVe;
                        break;
                    case ThaoTac.Dat:
                        ma = (await datVe.TaoPhieuAsync(form)).MaPhieuDat;
                        break;
                    case ThaoTac.Xuat:
                        ma = (await banVe.XuatTuPhieuAsync(yeuCau.MaPhieu!)).MaVe;
                        break;
                    case ThaoTac.Huy:
                        await datVe.HuyPhieuAsync(yeuCau.MaPhieu!);
                        ma = yeuCau.MaPhieu;
                        break;
                }
            }
            catch (XungDotException e) when (e.MaHttp == 409)
            {
                loi = "409";
            }
            catch (SqlException e)
            {
                loi = e.Number switch { 1205 => "deadlock", 1222 or -2 => "timeout", _ => $"SQL {e.Number}" };
            }
            catch (TimeoutException)
            {
                loi = "timeout";
            }
            catch (InvalidOperationException e) when (e.Message.Contains("(mã -3)", StringComparison.Ordinal))
            {
                loi = "deadlock";
            }

            return new KetQua(yeuCau, actor, ma, loi, Stopwatch.GetElapsedTime(batDauXuLy).TotalMilliseconds);
        }

        // Mỗi tác nhân đã tạo scope riêng và đang chờ cùng cổng trước khi mở kết nối hoặc ghi SQL.
        var tasks = cacYeuCau.Select((yeuCau, i) => ChayAsync(yeuCau, tacNhan[i])).ToArray();
        batDau.SetResult();
        return Task.WhenAll(tasks);
    }

    private async Task<int[]> TaoTacNhanAsync()
    {
        await using var phien = fixture.TaoPhien();
        await using var cmd = await phien.CreateCommandAsync(
            """
            DECLARE @Actor TABLE (MaNguoiDung int);
            DECLARE @i int = 0;
            WHILE @i < 20
            BEGIN
                INSERT INTO NGUOIDUNG (TenDangNhap, MatKhauBam, HoTen, VaiTro)
                OUTPUT INSERTED.MaNguoiDung INTO @Actor VALUES (CONCAT(@TienTo, @i), 'fixture', 'Fixture tai', @VaiTro);
                SET @i += 1;
            END;
            SELECT MaNguoiDung FROM @Actor ORDER BY MaNguoiDung;
            """);
        cmd.Parameters.Add("@TienTo", SqlDbType.VarChar, 45).Value = "tai" + Guid.NewGuid().ToString("N");
        cmd.Parameters.Add("@VaiTro", SqlDbType.NVarChar, 30).Value = VaiTro.NhanVienBanVe;
        await using var reader = await cmd.ExecuteReaderAsync();
        var actors = new List<int>();
        while (await reader.ReadAsync())
        {
            actors.Add(reader.GetInt32(0));
        }

        Assert.Equal(20, actors.Count);
        return actors.ToArray();
    }

    private async Task<string?> TaoPhieuNeuCanAsync(DuLieuChungTu cap, ThaoTac thaoTac)
    {
        if (thaoTac is not (ThaoTac.Xuat or ThaoTac.Huy))
        {
            return null;
        }

        await using var phien = fixture.TaoPhien();
        var phieu = await phien.ExecuteInTransactionAsync(async ct =>
        {
            await new SucChuaRepository(phien).KhoaVaDocAsync(cap.MaChuyenBay, cap.MaHangVe, ct);
            return await new PhieuDatChoRepository(phien).ThemAsync(cap, GioGiaoDich.AddDays(-1), ct);
        });
        return phieu.MaPhieuDat;
    }

    private async Task XacNhanChungTuAsync(DuLieuChungTu cap, string? phieuGoc, KetQua[] thanhCong)
    {
        await using var phien = fixture.TaoPhien();
        await using var cmd = await phien.CreateCommandAsync(
            """
            SELECT MaVe, MaPhieuDat, MaNguoiDung FROM VE WHERE MaChuyenBay = @Chuyen AND MaHangVe = @Hang ORDER BY MaVe;
            SELECT MaPhieuDat, TrangThai FROM PHIEUDATCHO WHERE MaChuyenBay = @Chuyen AND MaHangVe = @Hang ORDER BY MaPhieuDat;
            """);
        cmd.Parameters.Add("@Chuyen", SqlDbType.VarChar, 10).Value = cap.MaChuyenBay;
        cmd.Parameters.Add("@Hang", SqlDbType.VarChar, 10).Value = cap.MaHangVe;
        var ve = new List<DongVe>();
        var phieu = new List<DongPhieu>();
        await using (var reader = await cmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                ve.Add(new DongVe(reader.GetString(0), reader.IsDBNull(1) ? null : reader.GetString(1), reader.GetInt32(2)));
            }

            Assert.True(await reader.NextResultAsync());
            while (await reader.ReadAsync())
            {
                phieu.Add(new DongPhieu(reader.GetString(0), (TrangThaiPhieuDat)reader.GetByte(1)));
            }
        }

        var veKyVong = thanhCong.Where(k => k.YeuCau.ThaoTac is ThaoTac.Ban or ThaoTac.Xuat)
            .Select(k => new DongVe(k.Ma!, k.YeuCau.MaPhieu, k.Actor));
        var phieuKyVong = thanhCong.Where(k => k.YeuCau.ThaoTac == ThaoTac.Dat)
            .Select(k => new DongPhieu(k.Ma!, TrangThaiPhieuDat.DangCho)).ToList();
        if (phieuGoc is not null)
        {
            var thaoTac = Assert.Single(thanhCong).YeuCau.ThaoTac;
            phieuKyVong.Add(new DongPhieu(phieuGoc, thaoTac == ThaoTac.Xuat ? TrangThaiPhieuDat.DaXuatVe : TrangThaiPhieuDat.DaHuy));
        }

        Assert.Equal(veKyVong.OrderBy(v => v.Ma, StringComparer.Ordinal), ve);
        Assert.Equal(phieuKyVong.OrderBy(p => p.Ma, StringComparer.Ordinal), phieu);
        Assert.All(ve, v => Assert.Matches("^VE[0-9]{13}$", v.Ma));
        Assert.All(phieu, p => Assert.Matches("^PD[0-9]{13}$", p.Ma));
        Assert.Equal(phieu.Where(p => p.TrangThai == TrangThaiPhieuDat.DaXuatVe).Select(p => p.Ma)
            .Order(StringComparer.Ordinal), ve.Where(v => v.MaPhieu is not null).Select(v => v.MaPhieu!).Order(StringComparer.Ordinal));

        var sucChua = Assert.IsType<SucChuaGiaoDich>(await new SucChuaRepository(phien).DocAsync(cap.MaChuyenBay, cap.MaHangVe));
        var soGheTrong = sucChua.SoGhe - ve.Count - phieu.Count(p => p.TrangThai == TrangThaiPhieuDat.DangCho);
        Assert.InRange(soGheTrong, 0, sucChua.SoGhe);
        Assert.Equal(soGheTrong, sucChua.SoGheTrong);
    }

    private async Task<long> LayMocAuditAsync()
    {
        await using var phien = fixture.TaoPhien();
        await using var cmd = await phien.CreateCommandAsync("SELECT ISNULL(MAX(MaNhatKy), 0) FROM NHATKY;");
        return (long)(await cmd.ExecuteScalarAsync())!;
    }

    private async Task XacNhanAuditAsync(long moc, KetQua[] thanhCong)
    {
        await using var phien = fixture.TaoPhien();
        await using var cmd = await phien.CreateCommandAsync(
            "SELECT DoiTuong, HanhDong, MaNguoiDung FROM NHATKY WHERE MaNhatKy > @Moc;");
        cmd.Parameters.Add("@Moc", SqlDbType.BigInt).Value = moc;
        await using var reader = await cmd.ExecuteReaderAsync();
        var audit = new List<DongAudit>();
        while (await reader.ReadAsync())
        {
            audit.Add(new DongAudit(reader.GetString(0), reader.GetString(1), reader.GetInt32(2)));
        }

        var kyVong = thanhCong.Select(k => k.YeuCau.ThaoTac switch
        {
            ThaoTac.Ban => new DongAudit($"VE {k.Ma}", HanhDong.BanVe, k.Actor),
            ThaoTac.Dat => new DongAudit($"PHIEUDATCHO {k.Ma}", HanhDong.DatVe, k.Actor),
            ThaoTac.Xuat => new DongAudit($"VE {k.Ma}", HanhDong.XuatVeTuPhieu, k.Actor),
            ThaoTac.Huy => new DongAudit($"PHIEUDATCHO {k.Ma}", HanhDong.HuyPhieu, k.Actor),
            _ => throw new ArgumentOutOfRangeException(nameof(thanhCong)),
        });
        Assert.Equal(kyVong.OrderBy(a => a.DoiTuong, StringComparer.Ordinal), audit.OrderBy(a => a.DoiTuong, StringComparer.Ordinal));
    }

    private void BaoCao(string ten, int muc, List<KetQua> mau)
    {
        var ms = mau.Select(k => k.MiliGiay).Order().ToArray();
        var p95 = ms[(int)Math.Ceiling(ms.Length * .95) - 1];
        var thanhCong = mau.Count(k => k.Ma is not null);
        var xungDot = mau.Count(k => k.Loi == "409");
        var deadlock = mau.Count(k => k.Loi == "deadlock");
        var timeout = mau.Count(k => k.Loi == "timeout");
        var loiKhac = mau.Count - thanhCong - xungDot - deadlock - timeout;
        // Kịch bản, tác nhân, lượt, request, OK, 409, deadlock, timeout, lỗi khác, mean/P95/max (ms), quá 2s.
        output.WriteLine(FormattableString.Invariant(
            $"TV4_METRIC,{ten},{muc},{SoLuot},{mau.Count},{thanhCong},{xungDot},{deadlock},{timeout},{loiKhac},{ms.Average():F2},{p95:F2},{ms[^1]:F2},{ms.Count(v => v >= 2000)}"));
    }

    private enum ThaoTac { Ban, Dat, Xuat, Huy }
    private sealed record YeuCau(ThaoTac ThaoTac, DuLieuChungTu Cap, string? MaPhieu);
    private sealed record KetQua(YeuCau YeuCau, int Actor, string? Ma, string? Loi, double MiliGiay);
    private sealed record DongVe(string Ma, string? MaPhieu, int Actor);
    private sealed record DongPhieu(string Ma, TrangThaiPhieuDat TrangThai);
    private sealed record DongAudit(string DoiTuong, string HanhDong, int Actor);
}
