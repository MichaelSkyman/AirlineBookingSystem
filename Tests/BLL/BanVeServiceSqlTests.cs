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

public sealed class BanVeServiceSqlTests(GiaoDichSqlFixture fixture) : IClassFixture<GiaoDichSqlFixture>
{
    private static readonly DateTime GioGiaoDich = new(2059, 12, 30, 12, 0, 0);

    [DbFact]
    public async Task SucChua_BanTrucTiepGiamMotGhe_XuatTuPhieuGiuNguyen()
    {
        var capBan = await fixture.TaoCapAsync(10);
        var capXuat = await fixture.TaoCapAsync(10);
        await TaoChungTuAsync(capBan, soVe: 4, soPhieu: 2);
        var phieu = (await TaoChungTuAsync(capXuat, soVe: 4, soPhieu: 2))[0];
        Assert.Equal(4L, await DemGheAsync(capBan));
        Assert.Equal(4L, await DemGheAsync(capXuat));

        await using var phien = fixture.TaoPhien();
        var service = TaoService(phien, capBan.MaNguoiDung);
        var veBan = await service.BanTrucTiepAsync(TaoYeuCau(capBan));
        var veXuat = await service.XuatTuPhieuAsync(phieu.MaPhieuDat);

        Assert.Equal(3L, await DemGheAsync(capBan));
        Assert.Equal(4L, await DemGheAsync(capXuat));
        Assert.Null(veBan.MaPhieuDat);
        Assert.Equal(126_000m, veBan.GiaTien);
        Assert.Equal(phieu.MaPhieuDat, veXuat.MaPhieuDat);
        Assert.Equal(phieu.GiaTien, veXuat.GiaTien);
        Assert.Equal(phieu.HoTenHanhKhach, veXuat.HoTenHanhKhach);
        Assert.Equal(phieu.CMND, veXuat.CMND);
        Assert.Equal(phieu.DienThoai, veXuat.DienThoai);
        Assert.Equal(TrangThaiPhieuDat.DaXuatVe, (await DocPhieuAsync(phieu.MaPhieuDat))?.TrangThai);
        await XacNhanAuditAsync(veBan, HanhDong.BanVe);
        await XacNhanAuditAsync(veXuat, HanhDong.XuatVeTuPhieu);
    }

    [DbFact]
    public async Task BanGheCuoi_HaiKetNoi_DungMotVe()
    {
        var cap = await fixture.TaoCapAsync(1);
        var yeuCau = TaoYeuCau(cap);
        var ve = await ChayHaiYeuCauAsync(cap.MaNguoiDung, service => service.BanTrucTiepAsync(yeuCau));

        Assert.Equal(1, await DemVeAsync(cap));
        Assert.Equal(0L, await DemGheAsync(cap));
        await XacNhanAuditAsync(ve, HanhDong.BanVe);
    }

    [DbFact]
    public async Task XuatCungMotPhieu_HaiKetNoi_DungMotVeDuSoGheTrongBangKhong()
    {
        var cap = await fixture.TaoCapAsync(1);
        var phieu = Assert.Single(await TaoChungTuAsync(cap, soVe: 0, soPhieu: 1));
        Assert.Equal(0L, await DemGheAsync(cap));

        var ve = await ChayHaiYeuCauAsync(cap.MaNguoiDung, service => service.XuatTuPhieuAsync(phieu.MaPhieuDat));

        Assert.Equal(phieu.MaPhieuDat, ve.MaPhieuDat);
        Assert.Equal(phieu.GiaTien, ve.GiaTien);
        Assert.Equal(1, await DemVeAsync(cap));
        Assert.Equal(0L, await DemGheAsync(cap));
        Assert.Equal(TrangThaiPhieuDat.DaXuatVe, (await DocPhieuAsync(phieu.MaPhieuDat))?.TrangThai);
        await XacNhanAuditAsync(ve, HanhDong.XuatVeTuPhieu);
    }

    [DbFact]
    public async Task XuatTuPhieu_LoiInsertUniqueIndex_GiuNguyenPhieuVaAudit()
    {
        var cap = await fixture.TaoCapAsync(2);
        var phieu = Assert.Single(await TaoChungTuAsync(cap, soVe: 0, soPhieu: 1));
        await using var phien = fixture.TaoPhien();
        await phien.ExecuteInTransactionAsync(async ct =>
        {
            // Tạo fixture lệch trạng thái để lỗi thật xảy ra ở INSERT VE, không phải ở bước kiểm tra phiếu.
            await new SucChuaRepository(phien).KhoaVaDocAsync(cap.MaChuyenBay, cap.MaHangVe, ct);
            await new PhieuDatChoRepository(phien).LayDeSuaAsync(phieu.MaPhieuDat, ct);
            await new VeRepository(phien).ThemAsync(cap, phieu.MaPhieuDat, GioGiaoDich, ct);
        });
        var auditTruoc = await DemAuditAsync();

        var loi = await Assert.ThrowsAsync<SqlException>(() => TaoService(phien, cap.MaNguoiDung).XuatTuPhieuAsync(phieu.MaPhieuDat));

        Assert.Contains(loi.Number, new[] { 2601, 2627 });
        Assert.False(phien.InTransaction);
        Assert.Equal(phieu, await DocPhieuAsync(phieu.MaPhieuDat));
        Assert.Equal(1, await DemVeAsync(cap));
        Assert.Equal(auditTruoc, await DemAuditAsync());
    }

    [DbFact]
    public async Task XuatTuPhieu_LoiSauGhiAudit_RollbackCaVePhieuVaNhatKy()
    {
        var cap = await fixture.TaoCapAsync(1);
        var phieu = Assert.Single(await TaoChungTuAsync(cap, soVe: 0, soPhieu: 1));
        var auditTruoc = await DemAuditAsync();
        await using var phien = fixture.TaoPhien();

        await Assert.ThrowsAsync<IOException>(() =>
            TaoService(phien, cap.MaNguoiDung, gayLoiAudit: true).XuatTuPhieuAsync(phieu.MaPhieuDat));

        Assert.False(phien.InTransaction);
        Assert.Equal(phieu, await DocPhieuAsync(phieu.MaPhieuDat));
        Assert.Equal(0, await DemVeAsync(cap));
        Assert.Equal(0L, await DemGheAsync(cap));
        Assert.Equal(auditTruoc, await DemAuditAsync());
    }

    [DbFact]
    public async Task BanTrucTiep_LoiSauGhiAudit_RollbackCaVeVaNhatKy()
    {
        var cap = await fixture.TaoCapAsync(1);
        var auditTruoc = await DemAuditAsync();
        await using var phien = fixture.TaoPhien();

        await Assert.ThrowsAsync<IOException>(() =>
            TaoService(phien, cap.MaNguoiDung, gayLoiAudit: true).BanTrucTiepAsync(TaoYeuCau(cap)));

        Assert.False(phien.InTransaction);
        Assert.Equal(0, await DemVeAsync(cap));
        Assert.Equal(1L, await DemGheAsync(cap));
        Assert.Equal(auditTruoc, await DemAuditAsync());
    }

    [DbFact]
    public async Task LayVe_DocLaiChungTuDaCommit_KhongGhiThemVeHayNhatKy()
    {
        var cap = await fixture.TaoCapAsync(3);
        await using var phienBan = fixture.TaoPhien();
        var ve = await TaoService(phienBan, cap.MaNguoiDung).BanTrucTiepAsync(TaoYeuCau(cap));
        var auditTruoc = await DemAuditAsync();
        await using var phienDoc = fixture.TaoPhien();
        var service = TaoService(phienDoc, cap.MaNguoiDung);

        Assert.Equal(ve, await service.LayVeAsync(ve.MaVe));
        Assert.Equal(ve, await service.LayVeAsync(ve.MaVe));
        Assert.False(phienDoc.InTransaction);
        Assert.Equal(1, await DemVeAsync(cap));
        Assert.Equal(auditTruoc, await DemAuditAsync());
    }

    private async Task<VeDto> ChayHaiYeuCauAsync(int maNguoiDung, Func<IBanVeService, Task<VeDto>> thaoTac)
    {
        var batDau = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        async Task<(VeDto? Ve, XungDotException? Loi)> ChayAsync()
        {
            await using var phien = fixture.TaoPhien();
            var service = TaoService(phien, maNguoiDung);
            await batDau.Task;
            try
            {
                return (await thaoTac(service), null);
            }
            catch (XungDotException loi)
            {
                return (null, loi);
            }
        }

        var thuNhat = ChayAsync();
        var thuHai = ChayAsync();
        batDau.SetResult();
        var ketQua = await Task.WhenAll(thuNhat, thuHai);
        var thanhCong = Assert.Single(ketQua.Where(k => k.Ve is not null));
        var thatBai = Assert.Single(ketQua.Where(k => k.Loi is not null));
        Assert.Equal(409, thatBai.Loi!.MaHttp);
        return thanhCong.Ve!;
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

    private async Task<int> DemVeAsync(DuLieuChungTu cap)
    {
        await using var phien = fixture.TaoPhien();
        await using var cmd = await phien.CreateCommandAsync(
            "SELECT COUNT(*) FROM VE WHERE MaChuyenBay = @Chuyen AND MaHangVe = @Hang;");
        cmd.Parameters.Add("@Chuyen", SqlDbType.VarChar, 10).Value = cap.MaChuyenBay;
        cmd.Parameters.Add("@Hang", SqlDbType.VarChar, 10).Value = cap.MaHangVe;
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    private async Task<int> DemAuditAsync()
    {
        await using var phien = fixture.TaoPhien();
        await using var cmd = await phien.CreateCommandAsync("SELECT COUNT(*) FROM NHATKY;");
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    private async Task XacNhanAuditAsync(VeDto ve, string hanhDong)
    {
        await using var phien = fixture.TaoPhien();
        await using var cmd = await phien.CreateCommandAsync("SELECT HanhDong, MaNguoiDung FROM NHATKY WHERE DoiTuong = @Ve;");
        cmd.Parameters.Add("@Ve", SqlDbType.NVarChar, 100).Value = $"VE {ve.MaVe}";
        await using var reader = await cmd.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.Equal(hanhDong, reader.GetString(0));
        Assert.Equal(ve.MaNguoiDung, reader.GetInt32(1));
        Assert.False(await reader.ReadAsync());
    }

    private static YeuCauGiaoDichDto TaoYeuCau(DuLieuChungTu cap) => new(cap.MaChuyenBay, cap.MaHangVe,
        cap.HanhKhach.HoTenHanhKhach, cap.HanhKhach.CMND, cap.HanhKhach.DienThoai);

    private static IBanVeService TaoService(IDbSession phien, int maNguoiDung, bool gayLoiAudit = false)
    {
        var auth = new AuthGia { MaNguoiDung = maNguoiDung, VaiTro = VaiTro.NhanVienBanVe };
        var dongHo = new DongHoGia { BayGio = GioGiaoDich };
        var nhatKy = new NhatKyService(new NhatKyRepository(phien), auth, dongHo);

        return new BanVeService(phien, new SucChuaRepository(phien), new VeRepository(phien), new PhieuDatChoRepository(phien),
            new ThamSoRepository(phien), auth, dongHo, gayLoiAudit ? new NhatKyThatBai(nhatKy) : nhatKy);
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
