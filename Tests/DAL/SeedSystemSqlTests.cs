using Microsoft.Data.SqlClient;

namespace AirlineBooking.Tests.DAL;

// DB riêng cho từng ca vì 02 và 03 tự quản lý transaction.
public sealed class SeedSystemSqlTests : IAsyncLifetime
{
    private readonly GiaoDichSqlFixture _db = new();
    private const string Seed = "03_seed_system.sql";
    private const string KiemTra = "kiem_tra/kiem_tra_seed_system.sql";

    public async Task InitializeAsync()
    {
        await _db.InitializeAsync();
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(DbFactAttribute.TenBien)))
            return;

        try
        {
            await ChayScriptAsync("02_seed_flight.sql");
            await ChayScriptAsync(Seed);
            await ChayScriptAsync(KiemTra);
        }
        catch
        {
            await _db.DisposeAsync();
            throw;
        }
    }

    public Task DisposeAsync() => _db.DisposeAsync();

    [DbFact]
    public async Task ThieuVeLienKet_GiuGiaVaGioPhieu_KhongNhanDoiKhiChayLai()
    {
        await ThucThiAsync("""
            DELETE VE WHERE MaVe='VE2026120599104';
            UPDATE PHIEUDATCHO SET NgayDat='2026-12-05T13:45:00', GiaTien=123456
            WHERE MaPhieuDat='PD2026120599104';
            """);
        await ChayScriptAsync(Seed);
        await ChayScriptAsync(Seed);
        await ChayScriptAsync(KiemTra);
        Assert.Equal(1, await DemAsync("""
            SELECT COUNT(*) FROM VE WHERE MaVe='VE2026120599104'
              AND MaPhieuDat='PD2026120599104' AND GiaTien=123456 AND NgayBan='2026-12-05T13:45:00';
            """));
    }

    [DbFact]
    public async Task ThieuVe_PhieuSaiNgayKhongDuocBoSung_RollbackCaTaiKhoan()
    {
        await ThucThiAsync("""
            DELETE VE WHERE MaVe='VE2026120599104';
            UPDATE PHIEUDATCHO SET NgayDat='20261204' WHERE MaPhieuDat='PD2026120599104';
            DELETE NGUOIDUNG WHERE TenDangNhap='tv4.demo.quanly';
            """);
        var loi = await Assert.ThrowsAsync<SqlException>(() => ChayScriptAsync(Seed));
        Assert.Equal(50034, loi.Number);
        Assert.Equal(0, await DemAsync("SELECT COUNT(*) FROM NGUOIDUNG WHERE TenDangNhap='tv4.demo.quanly';"));
        Assert.Equal(3, await DemAsync("SELECT COUNT(*) FROM VE;"));
        Assert.Equal(1, await DemAsync("""
            SELECT COUNT(*) FROM PHIEUDATCHO WHERE MaPhieuDat='PD2026120599104' AND NgayDat='20261204';
            """));
    }

    [DbFact]
    public async Task DuLieuCuDayDu_KhongSuaLichSu_KiemTraDemoBaoSaiNgay()
    {
        await ThucThiAsync("UPDATE VE SET NgayBan='20261206'; UPDATE PHIEUDATCHO SET NgayDat='20261206';");
        await ChayScriptAsync(Seed);
        Assert.Equal(4, await DemAsync("SELECT COUNT(*) FROM VE WHERE NgayBan='20261206';"));
        Assert.Equal(4, await DemAsync("SELECT COUNT(*) FROM PHIEUDATCHO WHERE NgayDat='20261206';"));
        var loi = await Assert.ThrowsAsync<SqlException>(() => ChayScriptAsync(KiemTra));
        Assert.Equal(50203, loi.Number);
    }

    [DbFact]
    public async Task DungSoLuongNhungSaiMaPhieuTV5_KiemTraDemoPhaiBaoLoi()
    {
        await ThucThiAsync("UPDATE PHIEUDATCHO SET MaPhieuDat='PD2026120599199' WHERE MaPhieuDat='PD2026120599105';");
        var loi = await Assert.ThrowsAsync<SqlException>(() => ChayScriptAsync(KiemTra));
        Assert.Equal(50205, loi.Number);
        var xungDot = await Assert.ThrowsAsync<SqlException>(() => ChayScriptAsync(Seed));
        Assert.Equal(50034, xungDot.Number);
        Assert.Equal(4, await DemAsync("SELECT COUNT(*) FROM PHIEUDATCHO;"));
    }

    [DbFact]
    public async Task TenMacDinh_DoiMotLan_GiuGiaVaTuChinh()
    {
        var goc = new DirectoryInfo(AppContext.BaseDirectory);
        while (goc != null && !File.Exists(Path.Combine(goc.FullName, "AirlineBookingSystem.sln"))) goc=goc.Parent;
        var script = await File.ReadAllTextAsync(Path.Combine(goc!.FullName,"database","doi_ten_hang_mac_dinh.sql"));
        var ap = script.Replace("@Dich sysname = NULL, @QuanLy int = NULL, @ApDung bit = 0",
            "@Dich sysname = DB_NAME(), @QuanLy int = (SELECT TOP 1 MaNguoiDung FROM NGUOIDUNG WHERE VaiTro='QuanLy'), @ApDung bit = 1");
        const string dem = "SELECT COUNT(*) FROM HANGVE WHERE (MaHangVe='HV1' AND TenHangVe=N'Thương gia' AND TiLeDonGia=105) OR (MaHangVe='HV2' AND TenHangVe=N'Phổ thông' AND TiLeDonGia=100)";
        Assert.Equal(2,await DemAsync(dem));
        await ThucThiAsync("UPDATE HANGVE SET TenHangVe=CASE MaHangVe WHEN 'HV1' THEN N'Hạng 1' ELSE N'Hạng 2' END WHERE MaHangVe IN ('HV1','HV2')");
        await ThucThiAsync(script);
        Assert.Equal(0,await DemAsync(dem));
        await ThucThiAsync("INSERT HANGVE VALUES ('HV3',N'Thương gia',125,0)");
        Assert.Equal(51023,(await Assert.ThrowsAsync<SqlException>(()=>ThucThiAsync(ap))).Number);
        await ThucThiAsync("DELETE HANGVE WHERE MaHangVe='HV3'");
        await ThucThiAsync(ap);
        await ThucThiAsync(ap);
        Assert.Equal(2,await DemAsync(dem));
        Assert.Equal(2,await DemAsync("SELECT COUNT(*) FROM NHATKY WHERE HanhDong=N'Đổi tên hạng mặc định'"));
        await ChayScriptAsync(KiemTra);
        await ThucThiAsync("UPDATE HANGVE SET TenHangVe=N'Riêng' WHERE MaHangVe='HV1'");
        Assert.Equal(51022,(await Assert.ThrowsAsync<SqlException>(()=>ThucThiAsync(ap))).Number);
        Assert.Equal(1,await DemAsync("SELECT COUNT(*) FROM HANGVE WHERE TenHangVe=N'Riêng'"));
    }

    private async Task ChayScriptAsync(string ten)
    {
        var goc = new DirectoryInfo(AppContext.BaseDirectory);
        while (goc != null && !File.Exists(Path.Combine(goc.FullName, "AirlineBookingSystem.sln")))
            goc = goc.Parent;
        var tep = Path.Combine(goc?.FullName ?? throw new DirectoryNotFoundException(), "database", ten);
        await ThucThiAsync(await File.ReadAllTextAsync(tep));
    }

    private async Task ThucThiAsync(string sql)
    {
        await using var phien = _db.TaoPhien();
        await using var cmd = await phien.CreateCommandAsync(sql);
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task<int> DemAsync(string sql)
    {
        await using var phien = _db.TaoPhien();
        await using var cmd = await phien.CreateCommandAsync(sql);
        return (int)(await cmd.ExecuteScalarAsync())!;
    }
}
