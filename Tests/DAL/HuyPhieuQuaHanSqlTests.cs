using System.Data;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Enums;
using AirlineBooking.DAL.Data;
using AirlineBooking.DAL.GiaoDich;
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
