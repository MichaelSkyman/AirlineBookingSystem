using System.Data;
using AirlineBooking.BLL;
using AirlineBooking.BLL.GiaoDich;
using AirlineBooking.BLL.HeThong;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Enums;
using AirlineBooking.Common.HeThong;
using AirlineBooking.Common.Loi;
using AirlineBooking.Common.ThoiGian;
using AirlineBooking.DAL.Data;
using AirlineBooking.DAL.GiaoDich;
using AirlineBooking.DAL.HeThong;
using AirlineBooking.Tests.DAL;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;

namespace AirlineBooking.Tests.BLL;

public sealed class DatVeServiceSqlTests(GiaoDichSqlFixture fixture) : IClassFixture<GiaoDichSqlFixture>
{
    private static readonly DateTime GioGiaoDich = new(2059, 12, 30, 12, 0, 0);

    [DbFact]
    public async Task SucChua_CacFixtureDocLap_DatConBa_HuyLenNam_XuatVanBon()
    {
        var capDat = await fixture.TaoCapAsync(10);
        var capHuy = await fixture.TaoCapAsync(10);
        var capXuat = await fixture.TaoCapAsync(10);
        await TaoChungTuAsync(capDat, 4, 2);
        var phieuHuy = (await TaoChungTuAsync(capHuy, 4, 2))[0];
        var phieuXuat = (await TaoChungTuAsync(capXuat, 4, 2))[0];
        Assert.Equal(4L, await DemGheAsync(capDat));
        Assert.Equal(4L, await DemGheAsync(capHuy));
        Assert.Equal(4L, await DemGheAsync(capXuat));

        await using var provider = TaoProvider(capDat.MaNguoiDung);
        await using var scope = provider.CreateAsyncScope();
        var datVe = scope.ServiceProvider.GetRequiredService<IDatVeService>();
        var phieuDat = await datVe.TaoPhieuAsync(TaoYeuCau(capDat));
        await datVe.HuyPhieuAsync(phieuHuy.MaPhieuDat);
        var ve = await scope.ServiceProvider.GetRequiredService<IBanVeService>().XuatTuPhieuAsync(phieuXuat.MaPhieuDat);

        Assert.Equal(3L, await DemGheAsync(capDat));
        Assert.Equal(5L, await DemGheAsync(capHuy));
        Assert.Equal(4L, await DemGheAsync(capXuat));
        Assert.Equal(phieuXuat.GiaTien, ve.GiaTien);
        Assert.Equal(TrangThaiPhieuDat.DangCho, phieuDat.TrangThai);
        Assert.Equal(126_000m, phieuDat.GiaTien);
        Assert.Equal(phieuDat, await datVe.LayPhieuAsync(phieuDat.MaPhieuDat));
        await XacNhanAuditAsync($"PHIEUDATCHO {phieuDat.MaPhieuDat}", HanhDong.DatVe, capDat.MaNguoiDung);
        await XacNhanAuditAsync($"PHIEUDATCHO {phieuHuy.MaPhieuDat}", HanhDong.HuyPhieu, capDat.MaNguoiDung);
    }

    [DbFact]
    public async Task GiaGiuCho_KhiDonGiaDoi_Bm2VanXuatDungGiaCu()
    {
        var cap = await fixture.TaoCapAsync(3);
        await using var provider = TaoProvider(cap.MaNguoiDung);
        await using var scope = provider.CreateAsyncScope();
        var phieu = await scope.ServiceProvider.GetRequiredService<IDatVeService>().TaoPhieuAsync(TaoYeuCau(cap));

        await using var phien = fixture.TaoPhien();
        await using var cmd = await phien.CreateCommandAsync("UPDATE CHUYENBAY SET DonGia = @DonGia WHERE MaChuyenBay = @Chuyen;");
        cmd.Parameters.Add("@DonGia", SqlDbType.Decimal).Value = 200_000m;
        cmd.Parameters.Add("@Chuyen", SqlDbType.VarChar, 10).Value = cap.MaChuyenBay;
        Assert.Equal(1, await cmd.ExecuteNonQueryAsync());

        var banVe = scope.ServiceProvider.GetRequiredService<IBanVeService>();
        Assert.Equal(126_000m, (await banVe.XuatTuPhieuAsync(phieu.MaPhieuDat)).GiaTien);
        Assert.Equal(210_000m, (await banVe.BanTrucTiepAsync(TaoYeuCau(cap))).GiaTien);
    }

    [DbFact]
    public async Task HaiDatGheCuoi_ChiMotPhieuVaMotAudit()
    {
        var cap = await fixture.TaoCapAsync(1);
        var auditTruoc = await DemAuditAsync();
        await using var provider = TaoProvider(cap.MaNguoiDung);
        Task DatAsync(IServiceProvider scope) => scope.GetRequiredService<IDatVeService>().TaoPhieuAsync(TaoYeuCau(cap));
        await TranhGheHoacPhieuAsync(provider, DatAsync, DatAsync);

        Assert.Equal((0, 1), await DemChungTuAsync(cap));
        Assert.Equal(0L, await DemGheAsync(cap));
        Assert.Equal(auditTruoc + 1, await DemAuditAsync());
    }

    [DbFact]
    public async Task BanVaDatGheCuoi_ChiMotChungTuVaMotAudit()
    {
        var cap = await fixture.TaoCapAsync(1);
        var auditTruoc = await DemAuditAsync();
        await using var provider = TaoProvider(cap.MaNguoiDung);
        await TranhGheHoacPhieuAsync(provider,
            scope => scope.GetRequiredService<IBanVeService>().BanTrucTiepAsync(TaoYeuCau(cap)),
            scope => scope.GetRequiredService<IDatVeService>().TaoPhieuAsync(TaoYeuCau(cap)));

        var (ve, phieu) = await DemChungTuAsync(cap);
        Assert.Equal(1, ve + phieu);
        Assert.Equal(0L, await DemGheAsync(cap));
        Assert.Equal(auditTruoc + 1, await DemAuditAsync());
    }

    [DbFact]
    public async Task HaiHuyCungPhieu_ChiGiaiPhongMotGheVaGhiMotAudit()
    {
        var cap = await fixture.TaoCapAsync(1);
        var phieu = Assert.Single(await TaoChungTuAsync(cap, 0, 1));
        var auditTruoc = await DemAuditAsync();
        await using var provider = TaoProvider(cap.MaNguoiDung);
        Task HuyAsync(IServiceProvider scope) => scope.GetRequiredService<IDatVeService>().HuyPhieuAsync(phieu.MaPhieuDat);
        await TranhGheHoacPhieuAsync(provider, HuyAsync, HuyAsync);

        Assert.Equal(TrangThaiPhieuDat.DaHuy, (await DocPhieuAsync(phieu.MaPhieuDat))?.TrangThai);
        Assert.Equal((0, 1), await DemChungTuAsync(cap));
        Assert.Equal(1L, await DemGheAsync(cap));
        Assert.Equal(auditTruoc + 1, await DemAuditAsync());
        await XacNhanAuditAsync($"PHIEUDATCHO {phieu.MaPhieuDat}", HanhDong.HuyPhieu, cap.MaNguoiDung);
    }

    [DbFact]
    public Task XuatTruocHuy_PhieuSangHaiVaGiuNguyenSucChua() => XuatVaHuyCungPhieuAsync(xuatTruoc: true);

    [DbFact]
    public Task HuyTruocXuat_PhieuSangBaVaKhongCoVe() => XuatVaHuyCungPhieuAsync(xuatTruoc: false);

    [DbFact]
    public async Task TaoPhieu_LoiInsertKhoaNgoai_Rollback()
    {
        var cap = await fixture.TaoCapAsync(1);
        var auditTruoc = await DemAuditAsync();
        await using var provider = TaoProvider(int.MaxValue);
        await using var scope = provider.CreateAsyncScope();

        var loi = await Assert.ThrowsAsync<SqlException>(() =>
            scope.ServiceProvider.GetRequiredService<IDatVeService>().TaoPhieuAsync(TaoYeuCau(cap)));

        Assert.Equal(547, loi.Number);
        Assert.False(scope.ServiceProvider.GetRequiredService<IDbSession>().InTransaction);
        Assert.Equal((0, 0), await DemChungTuAsync(cap));
        Assert.Equal(1L, await DemGheAsync(cap));
        Assert.Equal(auditTruoc, await DemAuditAsync());
    }

    [DbFact]
    public async Task HuyPhieu_LoiSauUpdate_RollbackTrangThaiVaSucChua()
    {
        var cap = await fixture.TaoCapAsync(1);
        var phieu = Assert.Single(await TaoChungTuAsync(cap, 0, 1));
        var auditTruoc = await DemAuditAsync();
        await using var provider = TaoProvider(cap.MaNguoiDung, loiCapNhat: true);
        await using var scope = provider.CreateAsyncScope();

        await Assert.ThrowsAsync<IOException>(() =>
            scope.ServiceProvider.GetRequiredService<IDatVeService>().HuyPhieuAsync(phieu.MaPhieuDat));

        Assert.False(scope.ServiceProvider.GetRequiredService<IDbSession>().InTransaction);
        Assert.Equal(phieu, await DocPhieuAsync(phieu.MaPhieuDat));
        Assert.Equal(0L, await DemGheAsync(cap));
        Assert.Equal(auditTruoc, await DemAuditAsync());
    }

    [DbFact]
    public Task TaoPhieu_LoiSauAudit_RollbackCaPhieuVaAudit() => KiemTraRollbackAuditAsync(huyPhieu: false);

    [DbFact]
    public Task HuyPhieu_LoiSauAudit_RollbackCaTrangThaiVaAudit() => KiemTraRollbackAuditAsync(huyPhieu: true);

    private async Task XuatVaHuyCungPhieuAsync(bool xuatTruoc)
    {
        var cap = await fixture.TaoCapAsync(1);
        var phieu = Assert.Single(await TaoChungTuAsync(cap, 0, 1));
        var auditTruoc = await DemAuditAsync();
        var daKhoa = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var choCommit = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var daVaoKhoa = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var choToiDa = TimeSpan.FromSeconds(10);
        await using var providerDau = TaoProvider(cap.MaNguoiDung, sauKhoa: () =>
        {
            daKhoa.TrySetResult();
            return choCommit.Task;
        });
        await using var providerSau = TaoProvider(cap.MaNguoiDung, truocKhoa: () => daVaoKhoa.TrySetResult());
        await using var scopeDau = providerDau.CreateAsyncScope();
        await using var scopeSau = providerSau.CreateAsyncScope();

        async Task<VeDto?> ThaoTacAsync(IServiceProvider scope, bool xuat)
        {
            if (xuat)
            {
                return await scope.GetRequiredService<IBanVeService>().XuatTuPhieuAsync(phieu.MaPhieuDat);
            }

            await scope.GetRequiredService<IDatVeService>().HuyPhieuAsync(phieu.MaPhieuDat);
            return null;
        }

        var yeuCauDau = ThaoTacAsync(scopeDau.ServiceProvider, xuatTruoc);
        Task<VeDto?>? yeuCauSau = null;
        try
        {
            await daKhoa.Task.WaitAsync(choToiDa);
            yeuCauSau = ThaoTacAsync(scopeSau.ServiceProvider, !xuatTruoc);
            await daVaoKhoa.Task.WaitAsync(choToiDa);
            Assert.False(yeuCauSau.IsCompleted);
        }
        finally
        {
            choCommit.TrySetResult();
            await yeuCauDau;
        }

        var loi = await Assert.ThrowsAsync<XungDotException>(() => yeuCauSau!);
        Assert.Equal(409, loi.MaHttp);
        Assert.Equal(auditTruoc + 1, await DemAuditAsync());
        var trangThaiCuoi = xuatTruoc ? TrangThaiPhieuDat.DaXuatVe : TrangThaiPhieuDat.DaHuy;
        Assert.Equal(trangThaiCuoi, (await DocPhieuAsync(phieu.MaPhieuDat))?.TrangThai);
        Assert.Equal((xuatTruoc ? 1 : 0, 1), await DemChungTuAsync(cap));
        Assert.Equal(xuatTruoc ? 0L : 1L, await DemGheAsync(cap));
        var ve = await yeuCauDau;
        if (xuatTruoc)
        {
            Assert.Equal(phieu.MaPhieuDat, ve?.MaPhieuDat);
            await XacNhanAuditAsync($"VE {ve!.MaVe}", HanhDong.XuatVeTuPhieu, cap.MaNguoiDung);
        }
        else
        {
            Assert.Null(ve);
            await XacNhanAuditAsync($"PHIEUDATCHO {phieu.MaPhieuDat}", HanhDong.HuyPhieu, cap.MaNguoiDung);
        }
    }

    private async Task KiemTraRollbackAuditAsync(bool huyPhieu)
    {
        var cap = await fixture.TaoCapAsync(1);
        var phieu = huyPhieu ? Assert.Single(await TaoChungTuAsync(cap, 0, 1)) : null;
        var auditTruoc = await DemAuditAsync();
        await using var provider = TaoProvider(cap.MaNguoiDung, loiAudit: true);
        await using var scope = provider.CreateAsyncScope();
        var datVe = scope.ServiceProvider.GetRequiredService<IDatVeService>();
        await Assert.ThrowsAsync<IOException>(() => phieu is null
            ? datVe.TaoPhieuAsync(TaoYeuCau(cap))
            : datVe.HuyPhieuAsync(phieu.MaPhieuDat));

        Assert.False(scope.ServiceProvider.GetRequiredService<IDbSession>().InTransaction);
        Assert.Equal((0, huyPhieu ? 1 : 0), await DemChungTuAsync(cap));
        Assert.Equal(huyPhieu ? 0L : 1L, await DemGheAsync(cap));
        Assert.Equal(auditTruoc, await DemAuditAsync());
        if (phieu is not null)
        {
            Assert.Equal(phieu, await DocPhieuAsync(phieu.MaPhieuDat));
        }
    }

    private static async Task TranhGheHoacPhieuAsync(
        ServiceProvider provider, Func<IServiceProvider, Task> thaoTacDau, Func<IServiceProvider, Task> thaoTacSau)
    {
        var batDau = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<XungDotException?> ChayAsync(Func<IServiceProvider, Task> thaoTac)
        {
            await using var scope = provider.CreateAsyncScope();
            await batDau.Task;
            try
            {
                await thaoTac(scope.ServiceProvider);
                return null;
            }
            catch (XungDotException loi)
            {
                return loi;
            }
        }

        var dau = ChayAsync(thaoTacDau);
        var sau = ChayAsync(thaoTacSau);
        batDau.SetResult();
        var ketQua = await Task.WhenAll(dau, sau);
        Assert.Single(ketQua, ketQuaYeuCau => ketQuaYeuCau is null);
        Assert.Equal(409, Assert.Single(ketQua.OfType<XungDotException>()).MaHttp);
    }

    private async Task<IReadOnlyList<PhieuDatChoDto>> TaoChungTuAsync(DuLieuChungTu cap, int soVe, int soPhieu)
    {
        await using var phien = fixture.TaoPhien();
        var veRepository = new VeRepository(phien);
        var phieuRepository = new PhieuDatChoRepository(phien);
        return await phien.ExecuteInTransactionAsync(async ct =>
        {
            await new SucChuaRepository(phien).KhoaVaDocAsync(cap.MaChuyenBay, cap.MaHangVe, ct);
            for (var i = 0; i < soVe; i++)
            {
                await veRepository.ThemAsync(cap, null, GioGiaoDich.AddDays(-1), ct);
            }

            var phieu = new List<PhieuDatChoDto>(soPhieu);
            for (var i = 0; i < soPhieu; i++)
            {
                phieu.Add(await phieuRepository.ThemAsync(cap, GioGiaoDich.AddDays(-1), ct));
            }

            return phieu;
        });
    }

    private async Task<long> DemGheAsync(DuLieuChungTu cap)
    {
        await using var phien = fixture.TaoPhien();
        var ketQua = await phien.ExecuteInTransactionAsync(ct =>
            new SucChuaRepository(phien).KhoaVaDocAsync(cap.MaChuyenBay, cap.MaHangVe, ct));
        return Assert.IsType<SucChuaGiaoDich>(ketQua).SoGheTrong;
    }

    private async Task<PhieuDatChoDto?> DocPhieuAsync(string maPhieu)
    {
        await using var phien = fixture.TaoPhien();
        return await new PhieuDatChoRepository(phien).LayAsync(maPhieu);
    }

    private async Task<(int Ve, int Phieu)> DemChungTuAsync(DuLieuChungTu cap)
    {
        await using var phien = fixture.TaoPhien();
        await using var cmd = await phien.CreateCommandAsync(
            """
            SELECT (SELECT COUNT(*) FROM VE WHERE MaChuyenBay = @Chuyen AND MaHangVe = @Hang),
                (SELECT COUNT(*) FROM PHIEUDATCHO WHERE MaChuyenBay = @Chuyen AND MaHangVe = @Hang);
            """);
        cmd.Parameters.Add("@Chuyen", SqlDbType.VarChar, 10).Value = cap.MaChuyenBay;
        cmd.Parameters.Add("@Hang", SqlDbType.VarChar, 10).Value = cap.MaHangVe;
        await using var reader = await cmd.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        return (reader.GetInt32(0), reader.GetInt32(1));
    }

    private async Task<int> DemAuditAsync()
    {
        await using var phien = fixture.TaoPhien();
        await using var cmd = await phien.CreateCommandAsync("SELECT COUNT(*) FROM NHATKY;");
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    private async Task XacNhanAuditAsync(string doiTuong, string hanhDong, int maNguoiDung)
    {
        await using var phien = fixture.TaoPhien();
        await using var cmd = await phien.CreateCommandAsync("SELECT HanhDong, MaNguoiDung FROM NHATKY WHERE DoiTuong = @DoiTuong;");
        cmd.Parameters.Add("@DoiTuong", SqlDbType.NVarChar, 100).Value = doiTuong;
        await using var reader = await cmd.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.Equal(hanhDong, reader.GetString(0));
        Assert.Equal(maNguoiDung, reader.GetInt32(1));
        Assert.False(await reader.ReadAsync());
    }

    private static YeuCauGiaoDichDto TaoYeuCau(DuLieuChungTu cap) => new(cap.MaChuyenBay, cap.MaHangVe,
        cap.HanhKhach.HoTenHanhKhach, cap.HanhKhach.CMND, cap.HanhKhach.DienThoai);

    private ServiceProvider TaoProvider(int maNguoiDung, bool loiCapNhat = false, bool loiAudit = false,
        Func<Task>? sauKhoa = null, Action? truocKhoa = null)
    {
        var services = new ServiceCollection();
        services.AddBll();
        services.AddScoped<IDongHo>(_ => new DongHoGia { BayGio = GioGiaoDich });
        services.AddScoped<IAuthContext>(_ => new AuthGia { MaNguoiDung = maNguoiDung, VaiTro = VaiTro.NhanVienBanVe });
        services.AddScoped<IDbSession>(_ => fixture.TaoPhien());
        services.AddScoped<IVeRepository, VeRepository>();
        services.AddScoped<IThamSoRepository, ThamSoRepository>();
        services.AddScoped<INhatKyRepository, NhatKyRepository>();
        services.AddScoped<SucChuaRepository>();
        services.AddScoped<ISucChuaRepository>(p => sauKhoa is null && truocKhoa is null
            ? p.GetRequiredService<SucChuaRepository>()
            : new KhoSucChuaCoTinHieu(p.GetRequiredService<SucChuaRepository>(), sauKhoa, truocKhoa));
        services.AddScoped<PhieuDatChoRepository>();
        services.AddScoped<IPhieuDatChoRepository>(p => loiCapNhat
            ? new KhoPhieuLoiCapNhat(p.GetRequiredService<PhieuDatChoRepository>())
            : p.GetRequiredService<PhieuDatChoRepository>());
        if (loiAudit)
        {
            services.AddScoped<NhatKyService>();
            services.AddScoped<INhatKyService>(p => new NhatKyThatBai(p.GetRequiredService<NhatKyService>()));
        }

        return services.BuildServiceProvider(validateScopes: true);
    }

    private sealed class KhoSucChuaCoTinHieu(ISucChuaRepository kho, Func<Task>? sauKhoa, Action? truocKhoa) : ISucChuaRepository
    {
        public Task<ChuyenVaHangConGhe?> DocHangConGheAsync(string maChuyenBay, CancellationToken ct) =>
            kho.DocHangConGheAsync(maChuyenBay, ct);

        public Task<SucChuaGiaoDich?> DocAsync(string maChuyenBay, string maHangVe, CancellationToken ct) =>
            kho.DocAsync(maChuyenBay, maHangVe, ct);

        public async Task<SucChuaGiaoDich?> KhoaVaDocAsync(string maChuyenBay, string maHangVe, CancellationToken ct)
        {
            truocKhoa?.Invoke();
            var cap = await kho.KhoaVaDocAsync(maChuyenBay, maHangVe, ct);
            if (sauKhoa is not null)
            {
                await sauKhoa();
            }

            return cap;
        }

        public Task<IReadOnlyList<HangVeConGheDto>> DocHangConGheAsync(
            string maChuyenBay, string maHangVeBoQua, CancellationToken ct) =>
            kho.DocHangConGheAsync(maChuyenBay, maHangVeBoQua, ct);
    }

    private sealed class KhoPhieuLoiCapNhat(IPhieuDatChoRepository kho) : IPhieuDatChoRepository
    {
        public Task<IReadOnlyList<PhieuDatChoDto>> TimTheoHanhKhachAsync(string? cmnd, string? dienThoai, CancellationToken ct) =>
            kho.TimTheoHanhKhachAsync(cmnd, dienThoai, ct);

        public Task<PhieuDatChoDto?> LayAsync(string maPhieuDat, CancellationToken ct) => kho.LayAsync(maPhieuDat, ct);
        public Task<PhieuDatChoDto?> LayDeSuaAsync(string maPhieuDat, CancellationToken ct) => kho.LayDeSuaAsync(maPhieuDat, ct);
        public Task<PhieuDatChoDto> ThemAsync(DuLieuChungTu duLieu, DateTime thoiDiemUtc7, CancellationToken ct) =>
            kho.ThemAsync(duLieu, thoiDiemUtc7, ct);

        public async Task<bool> ChuyenTuDangChoAsync(string maPhieuDat, TrangThaiPhieuDat trangThaiMoi, CancellationToken ct)
        {
            Assert.True(await kho.ChuyenTuDangChoAsync(maPhieuDat, trangThaiMoi, ct));
            throw new IOException("Mô phỏng lỗi sau khi UPDATE phiếu trong transaction.");
        }
    }

    private sealed class NhatKyThatBai(INhatKyService nhatKy) : INhatKyService
    {
        public async Task GhiAsync(string hanhDong, string doiTuong, string? giaTriCu = null, string? giaTriMoi = null,
            int? maNguoiDung = null, CancellationToken cancellationToken = default)
        {
            await nhatKy.GhiAsync(hanhDong, doiTuong, giaTriCu, giaTriMoi, maNguoiDung, cancellationToken);
            throw new IOException("Mô phỏng lỗi sau khi ghi NHATKY trong transaction.");
        }
    }
}
