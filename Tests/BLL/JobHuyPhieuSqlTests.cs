using System.Data;
using System.Text.RegularExpressions;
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

namespace AirlineBooking.Tests.BLL;

// Mỗi ca dùng DB GUID riêng. Chỉ đổi đồng hồ BLL để lập chứng từ trước hạn.
// Procedure dùng giờ SQL thật, không đổi lịch chuyến sau khi đã lập chứng từ.
public sealed class JobHuyPhieuSqlTests : IAsyncLifetime
{
    private readonly GiaoDichSqlFixture _db = new();
    private readonly DongHoGia _gio = new();
    private DateTime _homNay;

    public async Task InitializeAsync()
    {
        await _db.InitializeAsync();
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(DbFactAttribute.TenBien)))
            return;

        try
        {
            var goc = new DirectoryInfo(AppContext.BaseDirectory);
            while (goc != null && !File.Exists(Path.Combine(goc.FullName, "AirlineBookingSystem.sln")))
                goc = goc.Parent;
            var script = await File.ReadAllTextAsync(Path.Combine(
                goc?.FullName ?? throw new DirectoryNotFoundException(), "database", "04_job_huy_phieu.sql"));
            await using var phien = _db.TaoPhien();
            foreach (var batch in Regex.Split(script, @"^\s*GO[ \t]*\r?$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(batch)) continue;
                await using var cmd = await phien.CreateCommandAsync(batch);
                await cmd.ExecuteNonQueryAsync();
            }

            await using var ngay = await phien.CreateCommandAsync("SELECT CONVERT(date, DATEADD(hour, 7, SYSUTCDATETIME()));");
            _homNay = (DateTime)(await ngay.ExecuteScalarAsync())!;
            _gio.BayGio = _homNay.AddDays(-4);
        }
        catch
        {
            await _db.DisposeAsync();
            throw;
        }
    }

    public Task DisposeAsync() => _db.DisposeAsync();

    [DbFact]
    public async Task JobThat_TruocVaSauGiaoDich_KhongHuyVeDaXuatHayHuyHaiLan()
    {
        var cap = await TaoCapAsync(3, -1);
        using var provider = DichVu(cap);
        await using var scope = provider.CreateAsyncScope();
        var ban = scope.ServiceProvider.GetRequiredService<IBanVeService>();
        var dat = scope.ServiceProvider.GetRequiredService<IDatVeService>();
        var form = Form(cap);

        await ban.BanTrucTiepAsync(form);
        var xuat = await dat.TaoPhieuAsync(form);
        var ve = await ban.XuatTuPhieuAsync(xuat.MaPhieuDat);
        var huy = await dat.TaoPhieuAsync(form);
        await dat.HuyPhieuAsync(huy.MaPhieuDat);
        var tre = await dat.TaoPhieuAsync(form);
        _gio.BayGio = _homNay;
        Assert.Equal(1, await QuetAsync());
        Assert.Equal(0, await QuetAsync());
        await Assert.ThrowsAsync<XungDotException>(() => ban.XuatTuPhieuAsync(tre.MaPhieuDat));
        await Assert.ThrowsAsync<XungDotException>(() => dat.HuyPhieuAsync(tre.MaPhieuDat));
        Assert.Equal(xuat.MaPhieuDat, ve.MaPhieuDat);
        Assert.Equal(TrangThaiPhieuDat.DaXuatVe, (await dat.LayPhieuAsync(xuat.MaPhieuDat)).TrangThai);
        Assert.Equal(TrangThaiPhieuDat.DaHuy, (await dat.LayPhieuAsync(huy.MaPhieuDat)).TrangThai);
        await KiemTraHuyAsync(cap, tre.MaPhieuDat, 1, 1);

        var moi = await TaoCapAsync(2, 5);
        var phieu = await dat.TaoPhieuAsync(Form(moi));
        await ban.BanTrucTiepAsync(Form(moi));
        Assert.Equal(0, await QuetAsync());
        await ban.XuatTuPhieuAsync(phieu.MaPhieuDat);
        await Assert.ThrowsAsync<XungDotException>(() => dat.TaoPhieuAsync(Form(moi)));
        Assert.Equal(0, await QuetAsync());
        await using var doc = _db.TaoPhien();
        await using var dem = await doc.CreateCommandAsync("SELECT COUNT(*) FROM NHATKY;");
        Assert.Equal(10, (int)(await dem.ExecuteScalarAsync())!);
    }

    [DbFact]
    public async Task JobThat_TranhHuyThuCong_ChiMotAuditHuy()
    {
        var cap = await TaoCapAsync(1, -1);
        using var provider = DichVu(cap);
        await using var scope = provider.CreateAsyncScope();
        var dat = scope.ServiceProvider.GetRequiredService<IDatVeService>();
        var phieu = await dat.TaoPhieuAsync(Form(cap));
        _gio.BayGio = _homNay;
        var job = QuetAsync();
        var loi = await Record.ExceptionAsync(() => dat.HuyPhieuAsync(phieu.MaPhieuDat));
        var n = await job;
        Assert.InRange(n, 0, 1);
        if (n == 1) Assert.IsType<XungDotException>(loi);
        else Assert.Null(loi);
        Assert.Equal(0, await QuetAsync());
        await KiemTraHuyAsync(cap, phieu.MaPhieuDat, 1, n);
    }

    [DbFact]
    public async Task JobThat_KhongGhiDuocAudit_RollbackRoiChayBu()
    {
        var cap = await TaoCapAsync(1, -1);
        using var provider = DichVu(cap);
        await using var scope = provider.CreateAsyncScope();
        var dat = scope.ServiceProvider.GetRequiredService<IDatVeService>();
        var p = await dat.TaoPhieuAsync(Form(cap));
        await using var chan = _db.TaoPhien();
        await chan.BeginTransactionAsync();
        try
        {
            await using var khoa = await chan.CreateCommandAsync("SELECT COUNT(*) FROM NHATKY WITH (TABLOCKX, HOLDLOCK);");
            await khoa.ExecuteScalarAsync();
            var loi = await Assert.ThrowsAsync<SqlException>(() => QuetAsync(500));
            Assert.Equal(1222, loi.Number);
        }
        finally
        {
            await chan.RollbackAsync();
        }

        Assert.Equal(TrangThaiPhieuDat.DangCho, (await dat.LayPhieuAsync(p.MaPhieuDat)).TrangThai);
        Assert.Equal(1, await QuetAsync());
        await KiemTraHuyAsync(cap, p.MaPhieuDat, 1, 1);
    }

    private async Task<DuLieuChungTu> TaoCapAsync(int ghe, int ngay)
    {
        var cap = await _db.TaoCapAsync(ghe);
        await using var phien = _db.TaoPhien();
        await using var cmd = await phien.CreateCommandAsync(
            "UPDATE CHUYENBAY SET NgayGioKhoiHanh=@Gio WHERE MaChuyenBay=@Ma;");
        cmd.Parameters.Add("@Gio", SqlDbType.DateTime2).Value = _homNay.AddDays(ngay).AddHours(10);
        cmd.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = cap.MaChuyenBay;
        Assert.Equal(1, await cmd.ExecuteNonQueryAsync());
        return cap;
    }

    private ServiceProvider DichVu(DuLieuChungTu cap, bool pause = false)
    {
        var services = new ServiceCollection();
        services.AddDal(_db.ChuoiKetNoi).AddBll();
        services.AddSingleton<IDongHo>(_gio);
        services.AddScoped<IAuthContext>(_ => new AuthGia { MaNguoiDung = cap.MaNguoiDung, VaiTro = VaiTro.NhanVienBanVe });
        if (pause)
        {
            services.AddScoped<BarrierRepo>(sp =>
            {
                var db = sp.GetRequiredService<IDbSession>();
                return new BarrierRepo(new PhieuDatChoRepository(db), db);
            });
            services.AddScoped<IPhieuDatChoRepository>(sp => sp.GetRequiredService<BarrierRepo>());
        }
        return services.BuildServiceProvider(validateScopes: true);
    }

    private static YeuCauGiaoDichDto Form(DuLieuChungTu cap) => new(cap.MaChuyenBay, cap.MaHangVe,
        cap.HanhKhach.HoTenHanhKhach, cap.HanhKhach.CMND, cap.HanhKhach.DienThoai);

    private async Task<int> QuetAsync(int timeout = 10000)
    {
        await using var phien = _db.TaoPhien();
        await using var cmd = await phien.CreateCommandAsync(
            $"SET LOCK_TIMEOUT {timeout}; EXEC dbo.usp_HuyPhieuQuaHan;");
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    private async Task KiemTraHuyAsync(DuLieuChungTu cap, string ma, int gheTrong, int soHuyTuDong)
    {
        await using var phien = _db.TaoPhien();
        var p = await new PhieuDatChoRepository(phien).LayAsync(ma);
        Assert.Equal(TrangThaiPhieuDat.DaHuy, p?.TrangThai);
        var sucChua = await new SucChuaRepository(phien).DocAsync(cap.MaChuyenBay, cap.MaHangVe);
        Assert.Equal(gheTrong, sucChua!.SoGheTrong);
        await using var cmd = await phien.CreateCommandAsync(
            """
            SELECT COUNT(*), COUNT(CASE WHEN HanhDong=@Job AND MaNguoiDung IS NULL THEN 1 END),
                   (SELECT COUNT(*) FROM VE WHERE MaPhieuDat=@Ma),
                   COUNT(CASE WHEN HanhDong=@Tay AND MaNguoiDung=@Actor THEN 1 END),
                   (SELECT COUNT(*) FROM NHATKY WHERE DoiTuong=CONCAT('PHIEUDATCHO ', @Ma)
                     AND HanhDong=@Dat AND MaNguoiDung=@Actor)
            FROM NHATKY WHERE DoiTuong=CONCAT('PHIEUDATCHO ', @Ma) AND HanhDong IN (@Job,@Tay);
            """);
        cmd.Parameters.Add("@Ma", SqlDbType.VarChar, 15).Value = ma;
        cmd.Parameters.AddWithValue("@Actor",cap.MaNguoiDung);
        cmd.Parameters.AddWithValue("@Dat",HanhDong.DatVe);
        cmd.Parameters.Add("@Job", SqlDbType.NVarChar, 100).Value = HanhDong.HuyPhieuQuaHan;
        cmd.Parameters.Add("@Tay", SqlDbType.NVarChar, 100).Value = HanhDong.HuyPhieu;
        await using var doc = await cmd.ExecuteReaderAsync();
        Assert.True(await doc.ReadAsync());
        Assert.Equal(1, doc.GetInt32(0));
        Assert.Equal(soHuyTuDong, doc.GetInt32(1));
        Assert.Equal(1-soHuyTuDong,doc.GetInt32(3));
        Assert.Equal(1,doc.GetInt32(4));
        Assert.Equal(0, doc.GetInt32(2));
    }
    sealed class BarrierRepo(IPhieuDatChoRepository inner,IDbSession session):IPhieuDatChoRepository
    {
        public readonly TaskCompletionSource<int> Ready=new(TaskCreationOptions.RunContinuationsAsynchronously);
        public readonly TaskCompletionSource Release=new(TaskCreationOptions.RunContinuationsAsynchronously);
        public async Task<PhieuDatChoDto?> LayDeSuaAsync(string key,CancellationToken ct=default)
        {
            var result=await inner.LayDeSuaAsync(key,ct);
            await using var cmd=await session.CreateCommandAsync("SELECT CONVERT(int,@@SPID)",ct);
            Ready.TrySetResult((int)(await cmd.ExecuteScalarAsync(ct))!);
            await Release.Task.WaitAsync(TimeSpan.FromSeconds(12),ct);
            return result;
        }
        public Task<PhieuDatChoDto?> LayAsync(string key,CancellationToken ct=default)=>inner.LayAsync(key,ct);
        public Task<IReadOnlyList<PhieuDatChoDto>> TimTheoHanhKhachAsync(string? cmnd,string? dienThoai,CancellationToken ct=default)=>inner.TimTheoHanhKhachAsync(cmnd,dienThoai,ct);
        public Task<PhieuDatChoDto> ThemAsync(DuLieuChungTu data,DateTime time,CancellationToken ct=default)=>inner.ThemAsync(data,time,ct);
        public Task<bool> ChuyenTuDangChoAsync(string key,TrangThaiPhieuDat state,CancellationToken ct=default)=>inner.ChuyenTuDangChoAsync(key,state,ct);
    }

    private static async Task<int> Spid(DbSession db)
    {
        await using var cmd = await db.CreateCommandAsync("SELECT CONVERT(int,@@SPID)");
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    private async Task ChoKhoa(int blocker, int? waiter = null)
    {
        await using var db = _db.TaoPhien();
        await using var cmd = await db.CreateCommandAsync("""
            SELECT COUNT(*) FROM sys.dm_exec_requests WHERE database_id=DB_ID()
            AND blocking_session_id=@b AND (@w=0 OR session_id=@w) AND wait_type LIKE 'LCK%'
            """);
        cmd.Parameters.AddWithValue("@b",blocker);
        cmd.Parameters.AddWithValue("@w",waiter ?? 0);
        for (var i=0;i<100;i++)
        {
            if ((int)(await cmd.ExecuteScalarAsync())!>0) return;
            await Task.Delay(25);
        }
        Assert.Fail("Không quan sát được thứ tự chờ khóa.");
    }

    [DbFact]
    public async Task F01_HaiThuTu_ProcedureThat()
    {
        for (var i=0; i<20; i++)
        {
            _gio.BayGio = _homNay.AddDays(-4);
            var cap = await TaoCapAsync(1,-1);
            var tayTruoc = i%2==0;
            using var provider = DichVu(cap,tayTruoc);
            await using var scope = provider.CreateAsyncScope();
            var dat = scope.ServiceProvider.GetRequiredService<IDatVeService>();
            var p = await dat.TaoPhieuAsync(Form(cap));
            _gio.BayGio = _homNay;
            await using var job = _db.TaoPhien();
            var id = await Spid(job);
            await using var cmd = await job.CreateCommandAsync("SET LOCK_TIMEOUT 15000; EXEC dbo.usp_HuyPhieuQuaHan");
            if (tayTruoc)
            {
                var gate = scope.ServiceProvider.GetRequiredService<BarrierRepo>();
                var hand = dat.HuyPhieuAsync(p.MaPhieuDat);
                var h = await gate.Ready.Task.WaitAsync(TimeSpan.FromSeconds(5));
                var scan = cmd.ExecuteScalarAsync();
                try { await ChoKhoa(h,id); }
                finally { gate.Release.TrySetResult(); }
                await hand;
                Assert.Equal(0,(int)(await scan)!);
            }
            else
            {
                await using var db = _db.TaoPhien();
                var block = await Spid(db);
                await db.BeginTransactionAsync();
                await using var stop = await db.CreateCommandAsync("SELECT COUNT(*) FROM NHATKY WITH(TABLOCKX,HOLDLOCK)");
                await stop.ExecuteScalarAsync();
                var scan = cmd.ExecuteScalarAsync();
                await ChoKhoa(block,id);
                var hand = dat.HuyPhieuAsync(p.MaPhieuDat);
                try { await ChoKhoa(id); }
                finally { await db.RollbackAsync(); }
                Assert.Equal(1,(int)(await scan)!);
                await Assert.ThrowsAsync<XungDotException>(() => hand);
            }
            Assert.Equal(0,await QuetAsync());
            await KiemTraHuyAsync(cap,p.MaPhieuDat,1,tayTruoc?0:1);
        }
    }

    [DbFact]
    public async Task F01_CungChoChuyen_HaiJobHoacJobVaHuy()
    {
        for (var i = 0; i < 20; i++)
        {
            _gio.BayGio = _homNay.AddDays(-4);
            var cap = await TaoCapAsync(1, -1);
            using var provider = DichVu(cap);
            await using var scope = provider.CreateAsyncScope();
            var dat = scope.ServiceProvider.GetRequiredService<IDatVeService>();
            var p = await dat.TaoPhieuAsync(Form(cap));
            _gio.BayGio = _homNay;

            await using var gate = _db.TaoPhien();
            var blocker = await Spid(gate);
            await gate.BeginTransactionAsync();
            await using var hold = await gate.CreateCommandAsync(
                "SELECT COUNT(*) FROM CHUYENBAY WITH (TABLOCKX,HOLDLOCK)");
            await hold.ExecuteScalarAsync();
            var job = QuetAsync();
            var khac = i % 2 == 0 ? QuetAsync() : null;
            var tay = khac == null ? dat.HuyPhieuAsync(p.MaPhieuDat) : null;
            try
            {
                await using var obs = _db.TaoPhien();
                await using var sql = await obs.CreateCommandAsync("""
                    -- Có thể phải đợi qua một phiên khác trong hàng chờ khóa.
                    WITH dangCho AS (
                        SELECT session_id,blocking_session_id FROM sys.dm_exec_requests
                        WHERE database_id=DB_ID() AND wait_type LIKE 'LCK%'
                    ), chuoi AS (
                        SELECT session_id FROM dangCho WHERE blocking_session_id=@blocker
                        UNION ALL
                        SELECT a.session_id FROM dangCho a JOIN chuoi c ON a.blocking_session_id=c.session_id
                    )
                    SELECT COUNT(DISTINCT session_id) FROM chuoi OPTION(MAXRECURSION 3);
                    """);
                sql.Parameters.AddWithValue("@blocker",blocker);
                var doi = 0;
                for (var j=0; j<100 && doi<2; j++)
                {
                    doi=(int)(await sql.ExecuteScalarAsync())!;
                    if (doi<2) await Task.Delay(20);
                }
                Assert.Equal(2,doi);
            }
            finally { await gate.RollbackAsync(); }

            var n = await job;
            Assert.InRange(n,0,1);
            if (khac != null) Assert.Equal(1,n + await khac);
            else if (n == 1) await Assert.ThrowsAsync<XungDotException>(() => tay!);
            else await tay!;
            Assert.Equal(0,await QuetAsync());
            await KiemTraHuyAsync(cap,p.MaPhieuDat,1,khac != null ? 1 : n);
        }
    }

    [DbFact]
    public async Task F01_NhieuCap_RollbackCaLo_VaHaiJob()
    {
        var cap = await TaoCapAsync(2,-1);
        var khac = await TaoCapAsync(1,-1);
        using var provider = DichVu(cap);
        await using var scope = provider.CreateAsyncScope();
        var dat = scope.ServiceProvider.GetRequiredService<IDatVeService>();
        foreach (var c in new[]{cap,cap,khac}) await dat.TaoPhieuAsync(Form(c));
        await using var db = _db.TaoPhien();
        await using var cmd = await db.CreateCommandAsync(
            "CREATE TRIGGER ChanAudit ON NHATKY AFTER INSERT AS BEGIN THROW 51010, N'rollback', 1; END");
        await cmd.ExecuteNonQueryAsync();
        Assert.Equal(51010,(await Assert.ThrowsAsync<SqlException>(()=>QuetAsync())).Number);
        cmd.CommandText = "DROP TRIGGER ChanAudit; SELECT COUNT(*) FROM PHIEUDATCHO WHERE TrangThai=1";
        Assert.Equal(3,(int)(await cmd.ExecuteScalarAsync())!);
        Assert.Equal(new[]{0,3},(await Task.WhenAll(QuetAsync(),QuetAsync())).Order().ToArray());
        cmd.CommandText="SELECT COUNT(*) FROM NHATKY WHERE MaNguoiDung IS NULL";
        Assert.Equal(3,(int)(await cmd.ExecuteScalarAsync())!);
        Assert.Equal(0,await QuetAsync());
    }

    [DbFact]
    public async Task F01_XuatVeVaJobThat_HaiThuTu()
    {
        // Mô phỏng ranh giới ngày: giờ BLL trước hạn, SQL đã đến hạn.
        // Procedure, khóa và tài nguyên giao dịch đều thật trong DB của ca này.
        foreach (var xuatTruoc in new[] { true, false })
        {
            _gio.BayGio = _homNay.AddDays(-4);
            var cap = await TaoCapAsync(1, -1);
            using var provider = DichVu(cap, xuatTruoc);
            await using var scope = provider.CreateAsyncScope();
            var dat = scope.ServiceProvider.GetRequiredService<IDatVeService>();
            var ban = scope.ServiceProvider.GetRequiredService<IBanVeService>();
            var p = await dat.TaoPhieuAsync(Form(cap));
            await using var job = _db.TaoPhien();
            var id = await Spid(job);
            await using var cmd = await job.CreateCommandAsync("SET LOCK_TIMEOUT 15000; EXEC dbo.usp_HuyPhieuQuaHan");
            if (xuatTruoc)
            {
                var gate = scope.ServiceProvider.GetRequiredService<BarrierRepo>();
                var xuat = ban.XuatTaiQuayAsync(p.MaPhieuDat, "POS");
                var spid = await gate.Ready.Task.WaitAsync(TimeSpan.FromSeconds(5));
                var quet = cmd.ExecuteScalarAsync();
                try { await ChoKhoa(spid, id); }
                finally { gate.Release.TrySetResult(); }
                var ve = await xuat;
                Assert.Equal(0, (int)(await quet)!);
                Assert.Equal(p.MaPhieuDat, ve.MaPhieuDat);
                Assert.Equal(p.GiaTien, ve.GiaTien);
                Assert.Equal(TrangThaiPhieuDat.DaXuatVe, (await dat.LayPhieuAsync(p.MaPhieuDat)).TrangThai);
                await using var doc = _db.TaoPhien();
                var sucChua = await new SucChuaRepository(doc).DocAsync(cap.MaChuyenBay, cap.MaHangVe);
                Assert.Equal(0, sucChua!.SoGheTrong);
                await using var dem = await doc.CreateCommandAsync("""
                    SELECT (SELECT COUNT(*) FROM VE WHERE MaPhieuDat=@p),
                           (SELECT COUNT(*) FROM NHATKY WHERE DoiTuong=CONCAT('VE ',@v) AND HanhDong=@x AND MaNguoiDung=@a),
                           (SELECT COUNT(*) FROM NHATKY WHERE DoiTuong=CONCAT('PHIEUDATCHO ',@p)),
                           (SELECT COUNT(*) FROM NHATKY WHERE HanhDong=@h)
                    """);
                dem.Parameters.AddWithValue("@p", p.MaPhieuDat);
                dem.Parameters.AddWithValue("@v", ve.MaVe);
                dem.Parameters.AddWithValue("@x", HanhDong.XuatVeTuPhieu);
                dem.Parameters.AddWithValue("@a", cap.MaNguoiDung);
                dem.Parameters.AddWithValue("@h", HanhDong.HuyPhieuQuaHan);
                await using var r = await dem.ExecuteReaderAsync();
                Assert.True(await r.ReadAsync());
                Assert.Equal((1, 1, 1, 0), (r.GetInt32(0), r.GetInt32(1), r.GetInt32(2), r.GetInt32(3)));
            }
            else
            {
                await using var db = _db.TaoPhien();
                var block = await Spid(db);
                await db.BeginTransactionAsync();
                await using var stop = await db.CreateCommandAsync("SELECT COUNT(*) FROM NHATKY WITH(TABLOCKX,HOLDLOCK)");
                await stop.ExecuteScalarAsync();
                var quet = cmd.ExecuteScalarAsync();
                await ChoKhoa(block, id);
                var xuat = ban.XuatTaiQuayAsync(p.MaPhieuDat, "POS");
                try { await ChoKhoa(id); }
                finally { await db.RollbackAsync(); }
                Assert.Equal(1, (int)(await quet)!);
                await Assert.ThrowsAsync<XungDotException>(() => xuat);
                await KiemTraHuyAsync(cap, p.MaPhieuDat, 1, 1);
            }
            Assert.Equal(0, await QuetAsync());
        }
    }

}
