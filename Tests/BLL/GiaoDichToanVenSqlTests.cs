using System.Data;
using AirlineBooking.BLL.GiaoDich;
using AirlineBooking.BLL.HeThong;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Enums;
using AirlineBooking.Common.HeThong;
using AirlineBooking.Common.Loi;
using AirlineBooking.DAL.Data;
using AirlineBooking.DAL.GiaoDich;
using AirlineBooking.DAL.HeThong;
using AirlineBooking.Tests.DAL;
using Microsoft.Data.SqlClient;

namespace AirlineBooking.Tests.BLL;

public sealed class GiaoDichToanVenSqlTests(GiaoDichSqlFixture fixture) : IClassFixture<GiaoDichSqlFixture>
{
    private static readonly DateTime GioGiaoDich = new(2059, 12, 30, 12, 0, 0);

    [DbFact]
    public async Task BanVe_LockTimeoutLaLoiSql_KhongLuuVeHayAudit()
    {
        var cap = await fixture.TaoCapAsync(1);
        var auditTruoc = await DemAuditAsync();
        await using var khoa = fixture.TaoPhien();
        await using var phien = fixture.TaoPhien();
        await khoa.BeginTransactionAsync();
        try
        {
            Assert.NotNull(await new SucChuaRepository(khoa).KhoaVaDocAsync(cap.MaChuyenBay, cap.MaHangVe));
            await using var gioiHan = await phien.CreateCommandAsync("SET LOCK_TIMEOUT 350;");
            await gioiHan.ExecuteNonQueryAsync();

            var yeuCau = new YeuCauGiaoDichDto(cap.MaChuyenBay, cap.MaHangVe,
                cap.HanhKhach.HoTenHanhKhach, cap.HanhKhach.CMND, cap.HanhKhach.DienThoai);
            var loi = await Assert.ThrowsAsync<SqlException>(() => TaoBanVe(phien, cap).BanTrucTiepAsync(yeuCau));
            Assert.Equal(1222, loi.Number);
            Assert.False(phien.InTransaction);
        }
        finally
        {
            await khoa.RollbackAsync();
        }

        await XacNhanDuLieuAsync(cap, soGheTrong: 1, soVe: 0);
        Assert.Equal(auditTruoc, await DemAuditAsync());
    }

    [DbFact]
    public async Task XuatVe_TokenHuySauKhiGhiAudit_TruocCommit_RollbackTatCa()
    {
        var cap = await fixture.TaoCapAsync(1);
        var daDat = await TaoPhieuAsync(cap);
        var auditTruoc = await DemAuditAsync();
        await using var phien = fixture.TaoPhien();
        using var huy = new CancellationTokenSource();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            TaoBanVe(phien, cap, sauGhiAudit: () =>
            {
                huy.Cancel();
                return Task.CompletedTask;
            }).XuatTuPhieuAsync(daDat.MaPhieuDat, huy.Token));

        Assert.True(huy.IsCancellationRequested);
        Assert.False(phien.InTransaction);
        await XacNhanDuLieuAsync(cap, soGheTrong: 0, soVe: 0, daDat.MaPhieuDat, TrangThaiPhieuDat.DangCho);
        Assert.Equal(auditTruoc, await DemAuditAsync());
    }

    [DbFact]
    public async Task TaoPhieu_GiuCaHaiThamSoQd3DenKhiCommit()
    {
        var cap = await fixture.TaoCapAsync(1);
        await using var phien = fixture.TaoPhien();
        var auth = new AuthGia { MaNguoiDung = cap.MaNguoiDung, VaiTro = VaiTro.NhanVienBanVe };
        var dongHo = new DongHoGia { BayGio = GioGiaoDich };
        var nhatKy = new NhatKyService(new NhatKyRepository(phien), auth, dongHo);
        var service = new DatVeService(phien, new SucChuaRepository(phien), new PhieuDatChoRepository(phien),
            new ThamSoRepository(phien), auth, dongHo, new NhatKyCoTinHieu(nhatKy, async () =>
            {
                await XacNhanThamSoDangKhoaAsync(TenThamSo.SoNgayDatVeTruocToiThieu);
                await XacNhanThamSoDangKhoaAsync(TenThamSo.SoNgayHuyPhieuTruocKhoiHanh);
            }));

        var yeuCau = new YeuCauGiaoDichDto(cap.MaChuyenBay, cap.MaHangVe,
            cap.HanhKhach.HoTenHanhKhach, cap.HanhKhach.CMND, cap.HanhKhach.DienThoai);
        var phieu = await service.TaoPhieuAsync(yeuCau);

        await XacNhanDuLieuAsync(cap, soGheTrong: 0, soVe: 0, phieu.MaPhieuDat, TrangThaiPhieuDat.DangCho);
        await XacNhanThamSoDaMoKhoaAsync(TenThamSo.SoNgayDatVeTruocToiThieu);
        await XacNhanThamSoDaMoKhoaAsync(TenThamSo.SoNgayHuyPhieuTruocKhoiHanh);
    }

    [DbFact]
    public async Task XuatVe_GiuThamSoHanHuyDenKhiCommit()
    {
        var cap = await fixture.TaoCapAsync(1);
        var phieu = await TaoPhieuAsync(cap);
        await using var phien = fixture.TaoPhien();
        var service = TaoBanVe(phien, cap,
            sauGhiAudit: () => XacNhanThamSoDangKhoaAsync(TenThamSo.SoNgayHuyPhieuTruocKhoiHanh));

        var ve = await service.XuatTuPhieuAsync(phieu.MaPhieuDat);

        Assert.Equal(phieu.MaPhieuDat, ve.MaPhieuDat);
        await XacNhanDuLieuAsync(cap, soGheTrong: 0, soVe: 1, phieu.MaPhieuDat, TrangThaiPhieuDat.DaXuatVe);
        await XacNhanThamSoDaMoKhoaAsync(TenThamSo.SoNgayHuyPhieuTruocKhoiHanh);
    }

    private async Task XacNhanThamSoDangKhoaAsync(string ten)
    {
        var loi = await Assert.ThrowsAsync<SqlException>(() => ThuDoiThamSoAsync(ten));
        Assert.Equal(1222, loi.Number);
    }

    private async Task XacNhanThamSoDaMoKhoaAsync(string ten) => Assert.Equal(1, await ThuDoiThamSoAsync(ten));

    private async Task<int> ThuDoiThamSoAsync(string ten)
    {
        await using var phien = fixture.TaoPhien();
        await phien.BeginTransactionAsync();
        try
        {
            await using var cmd = await phien.CreateCommandAsync(
                "SET LOCK_TIMEOUT 350; UPDATE THAMSO SET GiaTri = GiaTri + 1 WHERE TenThamSo = @Ten;");
            cmd.Parameters.Add("@Ten", SqlDbType.VarChar, 50).Value = ten;
            return await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            await phien.RollbackAsync();
        }
    }

    [DbFact]
    public async Task WorkerMoPhongTv5_GiuKhoaTruoc_XuatBiTuChoiSauKhiHuy()
    {
        var cap = await fixture.TaoCapAsync(1);
        var daDat = await TaoPhieuAsync(cap);
        var auditTruoc = await DemAuditAsync();
        var daKhoa = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var choHuy = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var xuatDenKhoa = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var gioHuy = new DateTime(2060, 1, 1);
        await using var phienWorker = fixture.TaoPhien();
        await using var phienXuat = fixture.TaoPhien();

        var worker = phienWorker.ExecuteInTransactionAsync(async ct =>
        {
            var sucChua = Assert.IsType<SucChuaGiaoDich>(await new SucChuaRepository(phienWorker)
                .KhoaVaDocAsync(cap.MaChuyenBay, cap.MaHangVe, ct));
            daKhoa.SetResult();
            await choHuy.Task;

            // Worker fixture xử lý một phiếu đã đến hạn theo QĐ3. Đây là mô phỏng writer TV5.
            var soNgayHuy = await new ThamSoRepository(phienWorker).LayGiaTriAsync(TenThamSo.SoNgayHuyPhieuTruocKhoiHanh, ct);
            Assert.True(soNgayHuy.HasValue);
            Assert.True(sucChua.ChuyenBay.NgayGioKhoiHanh.Date.AddDays(-soNgayHuy.Value) <= gioHuy.Date);
            var kho = new PhieuDatChoRepository(phienWorker);
            Assert.Equal(TrangThaiPhieuDat.DangCho, (await kho.LayDeSuaAsync(daDat.MaPhieuDat, ct))?.TrangThai);
            Assert.True(await kho.ChuyenTuDangChoAsync(daDat.MaPhieuDat, TrangThaiPhieuDat.DaHuy, ct));
            await new NhatKyRepository(phienWorker).ThemAsync(new BanGhiNhatKy(null, gioHuy, HanhDong.HuyPhieuQuaHan,
                $"PHIEUDATCHO {daDat.MaPhieuDat}", null, null), ct);
        });

        Task<VeDto>? xuat = null;
        try
        {
            await daKhoa.Task.WaitAsync(TimeSpan.FromSeconds(10));
            xuat = TaoBanVe(phienXuat, cap, gio: gioHuy, truocKhoa: () => xuatDenKhoa.TrySetResult())
                .XuatTuPhieuAsync(daDat.MaPhieuDat);
            await xuatDenKhoa.Task.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.False(xuat.IsCompleted);
        }
        finally
        {
            choHuy.TrySetResult();
            await worker;
        }

        var loi = await Assert.ThrowsAsync<XungDotException>(() => xuat!);
        Assert.Contains("không còn ở trạng thái chờ", loi.Message);
        await XacNhanDuLieuAsync(cap, soGheTrong: 1, soVe: 0, daDat.MaPhieuDat, TrangThaiPhieuDat.DaHuy);
        Assert.Equal(auditTruoc + 1, await DemAuditAsync());
    }

    [DbFact]
    public async Task ProcedureHuyThat_GiuKhoaTruoc_XuatKhongTaoVeVaChiTraGheMotLan()
    {
        var cap = await fixture.TaoCapAsync(1);
        var (phieu, gioXuat) = await TaoPhieuDenHanAsync(cap);
        var auditTruoc = await DemAuditAsync();
        var xuatDenKhoa = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var phienJob = fixture.TaoPhien();
        await using var phienXuat = fixture.TaoPhien();

        var job = new HuyPhieuQuaHanRepository(phienJob);
        await XacNhanDuLieuAsync(cap, soGheTrong: 0, soVe: 0, phieu.MaPhieuDat, TrangThaiPhieuDat.DangCho);
        Task<VeDto>? xuat = null;
        using var huyKhiQuaHan = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        await phienJob.ExecuteInTransactionAsync(async ct =>
        {
            // Giữ khóa chuyến để đưa yêu cầu xuất đến điểm tranh khóa trước khi chạy procedure thật.
            Assert.NotNull(await new SucChuaRepository(phienJob).KhoaVaDocAsync(cap.MaChuyenBay, cap.MaHangVe, ct));
            xuat = TaoBanVe(phienXuat, cap, gio: gioXuat,
                    truocKhoa: () => xuatDenKhoa.TrySetResult())
                .XuatTuPhieuAsync(phieu.MaPhieuDat, huyKhiQuaHan.Token);
            await xuatDenKhoa.Task.WaitAsync(TimeSpan.FromSeconds(10), ct);
            Assert.False(xuat.IsCompleted);
            Assert.Equal(1, await job.QuetAsync(cap.MaNguoiDung, ct));
        }, cancellationToken: huyKhiQuaHan.Token);

        var loi = await Assert.ThrowsAsync<XungDotException>(() => xuat!);
        Assert.Contains("không còn ở trạng thái chờ", loi.Message);
        await XacNhanDuLieuAsync(cap, soGheTrong: 1, soVe: 0, phieu.MaPhieuDat, TrangThaiPhieuDat.DaHuy);
        Assert.Equal(0, await job.QuetAsync(cap.MaNguoiDung, huyKhiQuaHan.Token));
        await XacNhanDuLieuAsync(cap, soGheTrong: 1, soVe: 0, phieu.MaPhieuDat, TrangThaiPhieuDat.DaHuy);
        Assert.Equal(auditTruoc + 1, await DemAuditAsync());
    }

    [DbFact]
    public async Task XuatGiuKhoaTruoc_ProcedureHuyThatChoVaGiuNguyenVeDaXuat()
    {
        var cap = await fixture.TaoCapAsync(1);
        var (phieu, gioXuat) = await TaoPhieuDenHanAsync(cap);
        var auditTruoc = await DemAuditAsync();
        var daGhiVe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var choCommit = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var gioiHan = new CancellationTokenSource(TimeSpan.FromSeconds(25));
        var ct = gioiHan.Token;
        await using var phienXuat = fixture.TaoPhien();
        await using var phienJob = fixture.TaoPhien();
        await using var kiemTra = fixture.TaoPhien();
        await using var xuatSpid = await phienXuat.CreateCommandAsync("SELECT @@SPID;", ct);
        await using var jobSpid = await phienJob.CreateCommandAsync("SELECT @@SPID;", ct);
        await using var dangCho = await kiemTra.CreateCommandAsync(
            "SELECT COUNT(*) FROM sys.dm_exec_requests WHERE session_id = @Job AND blocking_session_id = @Xuat;", ct);
        dangCho.Parameters.Add("@Job", SqlDbType.SmallInt).Value = Convert.ToInt16(await jobSpid.ExecuteScalarAsync(ct));
        dangCho.Parameters.Add("@Xuat", SqlDbType.SmallInt).Value = Convert.ToInt16(await xuatSpid.ExecuteScalarAsync(ct));

        var xuat = TaoBanVe(phienXuat, cap, gio: gioXuat, sauGhiAudit: async () =>
        {
            daGhiVe.SetResult();
            await choCommit.Task.WaitAsync(ct);
        }).XuatTuPhieuAsync(phieu.MaPhieuDat, ct);
        var job = new HuyPhieuQuaHanRepository(phienJob);
        Task<int>? quet = null;
        VeDto ve;
        try
        {
            await daGhiVe.Task.WaitAsync(ct);
            quet = job.QuetAsync(cap.MaNguoiDung, ct);
            while (!quet.IsCompleted && (int)(await dangCho.ExecuteScalarAsync(ct))! == 0)
            {
                await Task.Delay(50, ct);
            }

            Assert.False(quet.IsCompleted);
        }
        finally
        {
            choCommit.TrySetResult();
            ve = await xuat;
            if (quet is not null)
            {
                Assert.Equal(0, await quet);
            }
        }

        Assert.Equal(phieu.MaPhieuDat, ve.MaPhieuDat);
        Assert.Equal(phieu.GiaTien, ve.GiaTien);
        Assert.Equal(0, await job.QuetAsync(cap.MaNguoiDung, ct));
        await XacNhanDuLieuAsync(cap, soGheTrong: 0, soVe: 1, phieu.MaPhieuDat, TrangThaiPhieuDat.DaXuatVe);
        Assert.Equal(auditTruoc + 1, await DemAuditAsync());
    }

    private static BanVeService TaoBanVe(IDbSession phien, DuLieuChungTu cap, Func<Task>? sauGhiAudit = null,
        DateTime? gio = null, Action? truocKhoa = null)
    {
        var auth = new AuthGia { MaNguoiDung = cap.MaNguoiDung, VaiTro = VaiTro.NhanVienBanVe };
        var dongHo = new DongHoGia { BayGio = gio ?? GioGiaoDich };
        var nhatKy = new NhatKyService(new NhatKyRepository(phien), auth, dongHo);
        var sucChua = new SucChuaRepository(phien);
        return new BanVeService(phien, truocKhoa is null ? sucChua : new KhoCoTinHieu(sucChua, truocKhoa),
            new VeRepository(phien), new PhieuDatChoRepository(phien), new ThamSoRepository(phien), auth, dongHo,
            sauGhiAudit is null ? nhatKy : new NhatKyCoTinHieu(nhatKy, sauGhiAudit));
    }

    private async Task<PhieuDatChoDto> TaoPhieuAsync(DuLieuChungTu cap)
    {
        await using var phien = fixture.TaoPhien();
        return await phien.ExecuteInTransactionAsync(async ct =>
        {
            await new SucChuaRepository(phien).KhoaVaDocAsync(cap.MaChuyenBay, cap.MaHangVe, ct);
            return await new PhieuDatChoRepository(phien).ThemAsync(cap, GioGiaoDich.AddDays(-1), ct);
        });
    }

    private async Task<(PhieuDatChoDto Phieu, DateTime GioXuat)> TaoPhieuDenHanAsync(DuLieuChungTu cap)
    {
        var ngayBay = DateTime.UtcNow.AddHours(7).Date.AddDays(-1).AddHours(8);
        // Yêu cầu xuất bắt đầu trước hạn; procedure đọc đồng hồ SQL sau ngày đến hạn.
        var gioXuat = ngayBay.AddDays(-2);
        await using var phien = fixture.TaoPhien();
        return await phien.ExecuteInTransactionAsync(async ct =>
        {
            await using var cmd = await phien.CreateCommandAsync(
                "UPDATE CHUYENBAY SET NgayGioKhoiHanh = @NgayBay WHERE MaChuyenBay = @Chuyen;", ct);
            cmd.Parameters.Add("@NgayBay", SqlDbType.DateTime2).Value = ngayBay;
            cmd.Parameters.Add("@Chuyen", SqlDbType.VarChar, 10).Value = cap.MaChuyenBay;
            await cmd.ExecuteNonQueryAsync(ct);
            var phieu = await new PhieuDatChoRepository(phien).ThemAsync(cap, gioXuat.AddDays(-1), ct);
            return (phieu, gioXuat);
        });
    }

    private async Task XacNhanDuLieuAsync(DuLieuChungTu cap, long soGheTrong, int soVe,
        string? maPhieu = null, TrangThaiPhieuDat? trangThai = null)
    {
        await using var kiemTra = fixture.TaoPhien();
        var sucChua = await new SucChuaRepository(kiemTra).DocAsync(cap.MaChuyenBay, cap.MaHangVe);
        Assert.Equal(soGheTrong, Assert.IsType<SucChuaGiaoDich>(sucChua).SoGheTrong);
        await using var cmd = await kiemTra.CreateCommandAsync(
            "SELECT COUNT(*) FROM VE WHERE MaChuyenBay = @Chuyen AND MaHangVe = @Hang;");
        cmd.Parameters.Add("@Chuyen", SqlDbType.VarChar, 10).Value = cap.MaChuyenBay;
        cmd.Parameters.Add("@Hang", SqlDbType.VarChar, 10).Value = cap.MaHangVe;
        Assert.Equal(soVe, (int)(await cmd.ExecuteScalarAsync())!);
        if (maPhieu is not null)
        {
            var phieu = await new PhieuDatChoRepository(kiemTra).LayAsync(maPhieu);
            Assert.Equal(trangThai, Assert.IsType<PhieuDatChoDto>(phieu).TrangThai);
        }
    }

    private async Task<int> DemAuditAsync()
    {
        await using var kiemTra = fixture.TaoPhien();
        await using var cmd = await kiemTra.CreateCommandAsync("SELECT COUNT(*) FROM NHATKY;");
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    private sealed class KhoCoTinHieu(ISucChuaRepository kho, Action truocKhoa) : ISucChuaRepository
    {
        public Task<ChuyenVaHangConGhe?> DocHangConGheAsync(string maChuyenBay, CancellationToken ct) =>
            kho.DocHangConGheAsync(maChuyenBay, ct);

        public Task<SucChuaGiaoDich?> DocAsync(string maChuyenBay, string maHangVe, CancellationToken ct) =>
            kho.DocAsync(maChuyenBay, maHangVe, ct);

        public Task<SucChuaGiaoDich?> KhoaVaDocAsync(string maChuyenBay, string maHangVe, CancellationToken ct)
        {
            truocKhoa();
            return kho.KhoaVaDocAsync(maChuyenBay, maHangVe, ct);
        }

        public Task<IReadOnlyList<HangVeConGheDto>> DocHangConGheAsync(
            string maChuyenBay, string maHangVeBoQua, CancellationToken ct) =>
            kho.DocHangConGheAsync(maChuyenBay, maHangVeBoQua, ct);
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
}
