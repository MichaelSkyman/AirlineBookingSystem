using AirlineBooking.BLL;
using AirlineBooking.BLL.GiaoDich;
using AirlineBooking.BLL.HeThong;
using AirlineBooking.BLL.KhaiThacBay;
using AirlineBooking.BLL.QuyDinh;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Enums;
using AirlineBooking.Common.Loi;
using AirlineBooking.Common.ThoiGian;
using AirlineBooking.DAL;
using AirlineBooking.DAL.Data;
using AirlineBooking.DAL.GiaoDich;
using AirlineBooking.DAL.KhaiThacBay;
using AirlineBooking.Tests.DAL;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;

namespace AirlineBooking.Tests.BLL;

// Mỗi ca dùng DB riêng để thay đổi QĐ6 mà không ảnh hưởng ca khác.
public sealed class GiaoDichTv4TichHopSqlTests : IAsyncLifetime
{
    private readonly GiaoDichSqlFixture _db = new();
    private static readonly DateTime HomNay = new(2030, 2, 1, 9, 0, 0);
    private static readonly YeuCauGiaoDichDto Form = new("RA401", "HV1", "Khách thử", "012345678", "0900000001");
    private static readonly YeuCauLuuChuyenBayDto Lich = new("RA401", "TVD", "TVA",
        HomNay.AddDays(3), 90, 1000000m, [new("HV1", 4), new("HV2", 3)], []);
    private ServiceProvider? _provider;
    private IServiceScope? _scope;
    private T Lay<T>() where T : notnull => _scope!.ServiceProvider.GetRequiredService<T>();

    public async Task InitializeAsync()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(DbFactAttribute.TenBien))) return;
        await _db.InitializeAsync();
        try
        {
            await using var phien = _db.TaoPhien();
            await using var cmd = await phien.CreateCommandAsync("SELECT MaNguoiDung FROM NGUOIDUNG WHERE TenDangNhap='tv4fixture';");
            var id = (int)(await cmd.ExecuteScalarAsync())!;
            var services = new ServiceCollection();
            services.AddDal(_db.ChuoiKetNoi).AddBll();
            services.AddSingleton<IDongHo>(new DongHoGia { BayGio = HomNay });
            services.AddScoped<IAuthContext>(_ => new AuthGia { MaNguoiDung = id, VaiTro = VaiTro.QuanLy });
            _provider = services.BuildServiceProvider(validateScopes: true);
            _scope = _provider.CreateScope();
            await Lay<IChuyenBayService>().TaoAsync(Lich);
        }
        catch
        {
            await DisposeAsync();
            throw;
        }
    }

    public async Task DisposeAsync()
    {
        _scope?.Dispose();
        _provider?.Dispose();
        await _db.DisposeAsync();
    }

    [DbFact]
    public async Task Bm1DangKiemTraSuaXoa_Tv4ChoNgayTrenChuyen_TruocKhiGiuKhoaCap()
    {
        await using var bm1 = _db.TaoPhien();
        await using var tv4 = _db.TaoPhien();
        await bm1.BeginTransactionAsync();
        await tv4.BeginTransactionAsync();
        try
        {
            Assert.Equal(TrangThaiSuaXoaChuyenBay.ChoPhep,
                await new ChuyenBayRepository(bm1).KhoaVaKiemTraSuaXoaAsync("RA401"));
            await using var timeout = await tv4.CreateCommandAsync("SET LOCK_TIMEOUT 500;");
            await timeout.ExecuteNonQueryAsync();
            var repo = new SucChuaRepository(tv4);
            var loi = await Assert.ThrowsAsync<SqlException>(() => repo.KhoaVaDocAsync("RA401", "HV1"));
            Assert.Equal(1222, loi.Number);
        }
        finally
        {
            await tv4.RollbackAsync();
            await bm1.RollbackAsync();
        }
        Assert.Equal(1050000m, (await Lay<IBanVeService>().BanTrucTiepAsync(Form)).GiaTien);
    }

    [DbFact]
    public async Task Tv4GiuChuyen_Bm1Cho_TruocKhiKiemTraChungTu()
    {
        await using var tv4 = _db.TaoPhien();
        await using var bm1 = _db.TaoPhien();
        await tv4.BeginTransactionAsync();
        await bm1.BeginTransactionAsync();
        try
        {
            await new SucChuaRepository(tv4).KhoaVaDocAsync("RA401", "HV1");
            await using var timeout = await bm1.CreateCommandAsync("SET LOCK_TIMEOUT 500;");
            await timeout.ExecuteNonQueryAsync();
            var repo = new ChuyenBayRepository(bm1);
            var loi = await Assert.ThrowsAsync<SqlException>(() => repo.KhoaVaKiemTraSuaXoaAsync("RA401"));
            Assert.Equal(1222, loi.Number);
        }
        finally
        {
            await bm1.RollbackAsync();
            await tv4.RollbackAsync();
        }
        await Lay<IChuyenBayService>().XoaAsync("RA401");
        await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => Lay<IDatVeService>().TaoPhieuAsync(Form));
        await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => Lay<IBanVeService>().BanTrucTiepAsync(Form));
        await KiemTraSoLuongAsync(0, 0, 2);
    }

    [DbFact]
    public async Task SuaTruocGiaoDich_DocLaiGiaGheVaLich_CoVeVaPhieuThiChanSuaXoa()
    {
        var bm1 = Lay<IChuyenBayService>();
        var ban = Lay<IBanVeService>();
        var dat = Lay<IDatVeService>();
        var moi = Lich with { DonGia = 2000000m, NgayGioKhoiHanh = HomNay.AddDays(5), HangVe = [new("HV1", 2)] };
        await bm1.SuaAsync("RA401", moi);
        Assert.Equal(2100000m, (await ban.BanTrucTiepAsync(Form)).GiaTien);
        var phieu = await dat.TaoPhieuAsync(Form);
        Assert.Equal(2100000m, phieu.GiaTien);
        Assert.Empty(await ban.LayHangConGheAsync("RA401"));
        await Assert.ThrowsAsync<XungDotException>(() => ban.BanTrucTiepAsync(Form));
        foreach (var sua in new[] { moi with { HangVe = [new("HV1", 1)] }, moi with { HangVe = [new("HV1", 8)] },
            moi with { DonGia = 900000m }, moi with { NgayGioKhoiHanh = HomNay.AddDays(4) } })
            Assert.Equal("BR-1.7", (await Assert.ThrowsAsync<XungDotException>(() => bm1.SuaAsync("RA401", sua))).MaQuyDinh);
        await Assert.ThrowsAsync<XungDotException>(() => bm1.XoaAsync("RA401"));
        var ct = await bm1.LayChiTietAsync("RA401");
        Assert.Equal(2, Assert.Single(ct.HangVe).SoGhe);
        Assert.Equal(moi.NgayGioKhoiHanh, ct.ChuyenBay.NgayGioKhoiHanh);
        Assert.Equal(moi.DonGia, ct.ChuyenBay.DonGia);
        await KiemTraSoLuongAsync(1, 1, 4);
    }

    [DbFact]
    public async Task HangNgung_ChanGhiMoiVaXuatTheoQuyTacHienTai_MoLaiGiuGiaPhieu()
    {
        var qd = Lay<IQuyDinhService>();
        var ban = Lay<IBanVeService>();
        var dat = Lay<IDatVeService>();
        var p = await dat.TaoPhieuAsync(Form);
        await qd.DatTrangThaiHangVeAsync("HV1", false, true);
        Assert.Equal("HV2", Assert.Single(await ban.LayHangConGheAsync("RA401")).MaHangVe);
        await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => ban.BanTrucTiepAsync(Form));
        await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => dat.TaoPhieuAsync(Form));
        await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => ban.XuatTuPhieuAsync(p.MaPhieuDat));
        Assert.Equal(TrangThaiPhieuDat.DangCho, (await dat.LayPhieuAsync(p.MaPhieuDat)).TrangThai);
        await KiemTraSoLuongAsync(0, 1, 3);
        var h = await qd.LayHangVeAsync("HV1");
        await qd.SuaHangVeAsync(new("HV1", h.TenHangVe, 125m, true, h.TenHangVe, h.TiLeDonGia, false));
        Assert.Equal(1050000m, (await ban.XuatTuPhieuAsync(p.MaPhieuDat)).GiaTien);
        Assert.Equal(1250000m, (await ban.BanTrucTiepAsync(Form)).GiaTien);
        await KiemTraSoLuongAsync(2, 0, 6);
    }

    private async Task KiemTraSoLuongAsync(int ve, int cho, int audit)
    {
        await using var phien = _db.TaoPhien();
        await using var cmd = await phien.CreateCommandAsync("""
            SELECT (SELECT COUNT(*) FROM VE), (SELECT COUNT(*) FROM PHIEUDATCHO WHERE TrangThai=1),
                   (SELECT COUNT(*) FROM NHATKY);
            """);
        await using var reader = await cmd.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.Equal((ve, cho, audit), (reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2)));
    }
}
