using System.Data;
using AirlineBooking.BLL.GiaoDich;
using AirlineBooking.BLL.HeThong;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Enums;
using AirlineBooking.Common.Loi;
using AirlineBooking.DAL.Data;
using AirlineBooking.DAL.GiaoDich;
using AirlineBooking.DAL.HeThong;
using AirlineBooking.Tests.BLL;
using Microsoft.Data.SqlClient;

namespace AirlineBooking.Tests.DAL;

public sealed class HuyPhieuQuaHanSqlTests(GiaoDichSqlFixture fixture) : IClassFixture<GiaoDichSqlFixture>
{
    [DbFact]
    public async Task QuetThat_ChoGiaoDichDangKhoaChuyen_HuyThuCongThang()
    {
        var cap = await fixture.TaoCapAsync(1);
        var phieu = await TaoPhieuDenHanAsync(cap);
        await using var ghi = fixture.TaoPhien();
        await using var quet = fixture.TaoPhien();
        using var gioiHan = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var ct = gioiHan.Token;
        await ghi.BeginTransactionAsync(cancellationToken: ct);

        await using var maGhi = await ghi.CreateCommandAsync("SELECT @@SPID;", ct);
        var spidGhi = Convert.ToInt16(await maGhi.ExecuteScalarAsync(ct));
        await using var maQuet = await quet.CreateCommandAsync("SELECT @@SPID;", ct);
        var spidQuet = Convert.ToInt16(await maQuet.ExecuteScalarAsync(ct));

        await new SucChuaRepository(ghi).KhoaVaDocAsync(cap.MaChuyenBay, cap.MaHangVe, ct);
        var kho = new PhieuDatChoRepository(ghi);
        await kho.LayDeSuaAsync(phieu.MaPhieuDat, ct);
        var tacVu = new HuyPhieuQuaHanRepository(quet).QuetAsync(cap.MaNguoiDung, ct);

        try
        {
            await using var kiemTra = fixture.TaoPhien();
            await using var choKhoa = await kiemTra.CreateCommandAsync(
                "SELECT COUNT(*) FROM sys.dm_exec_requests WHERE session_id = @Quet AND blocking_session_id = @Ghi;", ct);
            choKhoa.Parameters.Add("@Quet", SqlDbType.SmallInt).Value = spidQuet;
            choKhoa.Parameters.Add("@Ghi", SqlDbType.SmallInt).Value = spidGhi;
            while (!tacVu.IsCompleted && (int)(await choKhoa.ExecuteScalarAsync(ct))! == 0)
            {
                await Task.Delay(50, ct);
            }

            Assert.False(tacVu.IsCompleted);
            Assert.True(await kho.ChuyenTuDangChoAsync(phieu.MaPhieuDat, TrangThaiPhieuDat.DaHuy, ct));
            await ghi.CommitAsync(ct);
            Assert.Equal(0, await tacVu);
        }
        finally
        {
            await ghi.RollbackAsync();
            if (!tacVu.IsCompleted)
            {
                await gioiHan.CancelAsync();
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => tacVu);
            }
        }

        await XacNhanAsync(phieu, TrangThaiPhieuDat.DaHuy, soAudit: 0);
    }

    [DbFact]
    public async Task QuetThat_AuditLoiThiRollback_SauDoQuetLaiDungMotLan()
    {
        var cap = await fixture.TaoCapAsync(1);
        var phieu = await TaoPhieuDenHanAsync(cap);
        await using var quet = fixture.TaoPhien();
        var job = new HuyPhieuQuaHanRepository(quet);
        var loi = await Assert.ThrowsAsync<SqlException>(() => job.QuetAsync(-1, default));
        Assert.Equal(547, loi.Number);
        await XacNhanAsync(phieu, TrangThaiPhieuDat.DangCho, soAudit: 0);
        Assert.Equal(1, await job.QuetAsync(cap.MaNguoiDung, default));
        Assert.Equal(0, await job.QuetAsync(cap.MaNguoiDung, default));
        await XacNhanAsync(phieu, TrangThaiPhieuDat.DaHuy, soAudit: 1);

        var sucChua = await new SucChuaRepository(quet).DocAsync(cap.MaChuyenBay, cap.MaHangVe);
        Assert.Equal(1L, sucChua!.SoGheTrong);
    }

    [DbFact]
    public async Task QuetThat_XuatVeKhoaTruoc_JobChoVaTraKhong_KhongDeadlock()
    {
        var cap = await fixture.TaoCapAsync(1);
        var phieu = await TaoPhieuDenHanAsync(cap);
        await using var ghi = fixture.TaoPhien();
        await using var quet = fixture.TaoPhien();
        using var gioiHan = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var ct = gioiHan.Token;

        var daGhiAudit = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var choCommit = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var maGhi = await ghi.CreateCommandAsync("SELECT @@SPID;", ct);
        var spidGhi = Convert.ToInt16(await maGhi.ExecuteScalarAsync(ct));
        await using var maQuet = await quet.CreateCommandAsync("SELECT @@SPID;", ct);
        var spidQuet = Convert.ToInt16(await maQuet.ExecuteScalarAsync(ct));

        var xuat = TaoBanVe(ghi, cap, async () =>
        {
            daGhiAudit.TrySetResult();
            await choCommit.Task.WaitAsync(ct);
        }).XuatTuPhieuAsync(phieu.MaPhieuDat, ct);

        Task<int>? tacVu = null;
        try
        {
            await daGhiAudit.Task.WaitAsync(ct);
            tacVu = new HuyPhieuQuaHanRepository(quet).QuetAsync(cap.MaNguoiDung, ct);
            await ChoChanKhoaAsync(spidQuet, spidGhi, null, tacVu, ct);
            Assert.False(tacVu.IsCompleted);
        }
        finally
        {
            choCommit.TrySetResult();
        }

        var ve = await xuat;
        Assert.Equal(phieu.MaPhieuDat, ve.MaPhieuDat);
        Assert.Equal(0, await tacVu!);
        await XacNhanAsync(phieu, TrangThaiPhieuDat.DaXuatVe, soAudit: 0);

        await using var kiemTra = fixture.TaoPhien();
        Assert.Equal(0L, (await new SucChuaRepository(kiemTra).DocAsync(cap.MaChuyenBay, cap.MaHangVe, ct))!.SoGheTrong);
    }

    [DbFact]
    public async Task QuetThat_JobKhoaTruoc_XuatVeChoVaBiTuChoi_KhongDeadlock()
    {
        var cap = await fixture.TaoCapAsync(1);
        var phieu = await TaoPhieuDenHanAsync(cap);
        await using var giuKhoa = fixture.TaoPhien();
        await using var quet = fixture.TaoPhien();
        await using var ghi = fixture.TaoPhien();
        using var gioiHan = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var ct = gioiHan.Token;

        await giuKhoa.BeginTransactionAsync(cancellationToken: ct);
        await using var maGiu = await giuKhoa.CreateCommandAsync("SELECT @@SPID;", ct);
        var spidGiu = Convert.ToInt16(await maGiu.ExecuteScalarAsync(ct));
        await using var maQuet = await quet.CreateCommandAsync("SELECT @@SPID;", ct);
        var spidQuet = Convert.ToInt16(await maQuet.ExecuteScalarAsync(ct));
        await using var maGhi = await ghi.CreateCommandAsync("SELECT @@SPID;", ct);
        var spidGhi = Convert.ToInt16(await maGhi.ExecuteScalarAsync(ct));

        await new SucChuaRepository(giuKhoa).KhoaVaDocAsync(cap.MaChuyenBay, cap.MaHangVe, ct);
        var tacVu = new HuyPhieuQuaHanRepository(quet).QuetAsync(cap.MaNguoiDung, ct);
        Task<VeDto>? xuat = null;
        try
        {
            await ChoChanKhoaAsync(spidQuet, spidGiu, null, tacVu, ct);
            xuat = TaoBanVe(ghi, cap).XuatTuPhieuAsync(phieu.MaPhieuDat, ct);
            await ChoChanKhoaAsync(spidGhi, spidGiu, spidQuet, xuat, ct);
            Assert.False(tacVu.IsCompleted);
            Assert.False(xuat.IsCompleted);
        }
        finally
        {
            await giuKhoa.RollbackAsync();
        }

        Assert.Equal(1, await tacVu);
        var loi = await Assert.ThrowsAsync<XungDotException>(() => xuat!);
        Assert.Contains("không còn ở trạng thái chờ", loi.Message);
        await XacNhanAsync(phieu, TrangThaiPhieuDat.DaHuy, soAudit: 1);

        await using var kiemTra = fixture.TaoPhien();
        Assert.Equal(1L, (await new SucChuaRepository(kiemTra).DocAsync(cap.MaChuyenBay, cap.MaHangVe, ct))!.SoGheTrong);
    }

    private async Task ChoChanKhoaAsync(short spidBiChan, short spidChan, short? spidChan2, Task tacVu, CancellationToken ct)
    {
        await using var kiemTra = fixture.TaoPhien();
        await using var choKhoa = await kiemTra.CreateCommandAsync(
            """
            SELECT COUNT(*) FROM sys.dm_exec_requests
            WHERE session_id = @BiChan AND blocking_session_id IN (@Chan, @Chan2);
            """, ct);
        choKhoa.Parameters.Add("@BiChan", SqlDbType.SmallInt).Value = spidBiChan;
        choKhoa.Parameters.Add("@Chan", SqlDbType.SmallInt).Value = spidChan;
        choKhoa.Parameters.Add("@Chan2", SqlDbType.SmallInt).Value = spidChan2 ?? spidChan;
        while (!tacVu.IsCompleted && (int)(await choKhoa.ExecuteScalarAsync(ct))! == 0)
        {
            await Task.Delay(50, ct);
        }
    }

    private static BanVeService TaoBanVe(IDbSession phien, DuLieuChungTu cap, Func<Task>? sauGhiAudit = null)
    {
        var auth = new AuthGia { MaNguoiDung = cap.MaNguoiDung, VaiTro = VaiTro.NhanVienBanVe };
        var dongHo = new DongHoGia { BayGio = new DateTime(2020, 1, 2) };
        var nhatKy = new NhatKyService(new NhatKyRepository(phien), auth, dongHo);
        return new BanVeService(phien, new SucChuaRepository(phien), new VeRepository(phien),
            new PhieuDatChoRepository(phien), new ThamSoRepository(phien), auth, dongHo,
            sauGhiAudit is null ? nhatKy : new NhatKyCoTinHieu(nhatKy, sauGhiAudit));
    }

    private sealed class NhatKyCoTinHieu(INhatKyService nhatKy, Func<Task> sauGhi) : INhatKyService
    {
        public async Task GhiAsync(string hanhDong, string doiTuong, string? giaTriCu = null, string? giaTriMoi = null,
            int? maNguoiDung = null, CancellationToken cancellationToken = default)
        {
            await nhatKy.GhiAsync(hanhDong, doiTuong, giaTriCu, giaTriMoi, maNguoiDung, cancellationToken);
            await sauGhi();
        }
    }

    private async Task<PhieuDatChoDto> TaoPhieuDenHanAsync(DuLieuChungTu cap)
    {
        await using var phien = fixture.TaoPhien();
        return await phien.ExecuteInTransactionAsync(async ct =>
        {
            await using var cmd = await phien.CreateCommandAsync(
                "UPDATE CHUYENBAY SET NgayGioKhoiHanh = DATEADD(day, -2, SYSUTCDATETIME()) WHERE MaChuyenBay = @Ma;", ct);
            cmd.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = cap.MaChuyenBay;
            await cmd.ExecuteNonQueryAsync(ct);
            return await new PhieuDatChoRepository(phien).ThemAsync(cap, new DateTime(2020, 1, 1), ct);
        });
    }

    private async Task XacNhanAsync(PhieuDatChoDto phieu, TrangThaiPhieuDat trangThai, int soAudit)
    {
        await using var phien = fixture.TaoPhien();
        Assert.Equal(trangThai, (await new PhieuDatChoRepository(phien).LayAsync(phieu.MaPhieuDat))?.TrangThai);
        await using var audit = await phien.CreateCommandAsync("SELECT COUNT(*) FROM NHATKY WHERE DoiTuong = @DoiTuong;");
        audit.Parameters.Add("@DoiTuong", SqlDbType.NVarChar, 100).Value = $"PHIEUDATCHO {phieu.MaPhieuDat}";
        Assert.Equal(soAudit, (int)(await audit.ExecuteScalarAsync())!);
    }
}
