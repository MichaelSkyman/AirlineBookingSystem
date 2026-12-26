using System.Data;
using AirlineBooking.BLL.GiaoDich;
using AirlineBooking.BLL.HeThong;
using AirlineBooking.BLL.KhaiThacBay;
using AirlineBooking.BLL.QuyDinh;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Enums;
using AirlineBooking.Common.HeThong;
using AirlineBooking.Common.Loi;
using AirlineBooking.Common.ThoiGian;
using AirlineBooking.DAL.Data;
using AirlineBooking.DAL.GiaoDich;
using AirlineBooking.DAL.HeThong;
using AirlineBooking.DAL.KhaiThacBay;
using AirlineBooking.DAL.QuyDinh;
using AirlineBooking.Tests.BLL;
using Microsoft.Data.SqlClient;

namespace AirlineBooking.Tests.DAL;

public sealed class KhaiThacBayQuyDinhSqlTests : IAsyncLifetime
{
    private readonly GiaoDichSqlFixture _db = new();

    public Task InitializeAsync() => _db.InitializeAsync();

    public Task DisposeAsync() => _db.DisposeAsync();

    [DbFact]
    public Task KhoaChuyenBay_TichHopSuaLichVaBanVe() => KiemTraThuTuKhoaChuyenBayAsync(banVe: true);

    [DbFact]
    public Task KhoaChuyenBay_TichHopSuaLichVaDatVe() => KiemTraThuTuKhoaChuyenBayAsync(banVe: false);

    private async Task KiemTraThuTuKhoaChuyenBayAsync(bool banVe)
    {
        var cap = await db.TaoCapAsync(2);
        await using var sua = db.TaoPhien();
        await using var giaoDich = db.TaoPhien();
        var khoChuyen = new ChuyenBayRepository(sua);
        var khoSucChua = new SucChuaRepository(giaoDich);
        await sua.BeginTransactionAsync();
        await giaoDich.BeginTransactionAsync();
        await using var choGiaoDich = await giaoDich.CreateCommandAsync("SET LOCK_TIMEOUT 600;");
        await choGiaoDich.ExecuteNonQueryAsync();

        Assert.Equal(TrangThaiSuaXoaChuyenBay.ChoPhep, await khoChuyen.KhoaVaKiemTraSuaXoaAsync(cap.MaChuyenBay));
        var loiGiaoDich = await Assert.ThrowsAsync<SqlException>(() => khoSucChua.KhoaVaDocAsync(cap.MaChuyenBay, cap.MaHangVe));
        Assert.Equal(1222, loiGiaoDich.Number);
        await giaoDich.RollbackAsync();

        await using var capNhat = await sua.CreateCommandAsync("UPDATE CHUYENBAY SET DonGia = 135000 WHERE MaChuyenBay = @Ma;");
        capNhat.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = cap.MaChuyenBay;
        await capNhat.ExecuteNonQueryAsync();
        await sua.CommitAsync();

        await giaoDich.BeginTransactionAsync();
        var sucChua = Assert.IsType<SucChuaGiaoDich>(await khoSucChua.KhoaVaDocAsync(cap.MaChuyenBay, cap.MaHangVe));
        Assert.Equal(135_000m, sucChua.ChuyenBay.DonGia);
        await sua.BeginTransactionAsync();
        await using var choSua = await sua.CreateCommandAsync("SET LOCK_TIMEOUT 600;");
        await choSua.ExecuteNonQueryAsync();
        var loiSua = await Assert.ThrowsAsync<SqlException>(() => khoChuyen.KhoaVaKiemTraSuaXoaAsync(cap.MaChuyenBay));
        Assert.Equal(1222, loiSua.Number);
        await sua.RollbackAsync();

        var luc = new DateTime(2031, 6, 15, 8, 0, 0);
        if (banVe)
        {
            await new VeRepository(giaoDich).ThemAsync(cap, null, luc);
        }
        else
        {
            await new PhieuDatChoRepository(giaoDich).ThemAsync(cap, luc);
        }
        await giaoDich.CommitAsync();

        await sua.BeginTransactionAsync();
        var sauGiaoDich = await khoChuyen.KhoaVaKiemTraSuaXoaAsync(cap.MaChuyenBay);
        Assert.Equal(TrangThaiSuaXoaChuyenBay.DaPhatSinhGiaoDich, sauGiaoDich);
        await sua.RollbackAsync();
    }

    [DbFact]
    public async Task ChuyenBayRepository_TaoSuaXoaVaBaoToanFkKhiCoPhieuDaHuy()
    {
        var hauTo = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var maSanBayTg = "S" + hauTo;
        var maChuyenBay = "CB" + hauTo;
        var soPhieu = BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(), 0) % 10_000_000_000_000UL;
        var maPhieuDat = $"PD{soPhieu:D13}";

        await using var phien = _db.TaoPhien();
        await phien.BeginTransactionAsync();

        await using (var cmd = await phien.CreateCommandAsync(
            """
            IF NOT EXISTS (SELECT 1 FROM SANBAY WHERE MaSanBay = 'TVC')
                INSERT INTO SANBAY (MaSanBay, TenSanBay, ThanhPho, TrangThai)
                VALUES ('TVC', N'Sân bay trung gian thử', N'Đà Nẵng', 1);
            """))
        {
            cmd.Parameters.Add("@MaSb", SqlDbType.VarChar, 10).Value = maSanBayTg;
            cmd.Parameters.Add("@TenSb", SqlDbType.NVarChar, 100).Value = $"Sân bay trung gian {hauTo}";
            await cmd.ExecuteNonQueryAsync();
        }

        var repo = new ChuyenBayRepository(phien);
        var ngayBay = new DateTime(2032, 6, 15, 9, 30, 0);
        var cb = new ChuyenBayDto(maChuyenBay, "TVD", "TVA", ngayBay, 120, 1_500_000m, false);
        await repo.ThemAsync(
            cb,
            [new("CB901", "HV1", 10), new("CB901", "HV2", 20)],
            [new("CB901", "TVC", 1, 15, "Dừng kỹ thuật")]);

        var chiTiet = await repo.LayChiTietAsync(maChuyenBay);
        Assert.NotNull(chiTiet);
        Assert.True(chiTiet.CoTheSuaXoa);
        Assert.Single(chiTiet.SanBayTrungGian);
        Assert.Equal(2, chiTiet.HangVe.Count);

        // Có phiếu đã hủy (TrangThai = 3) trên HV1 vẫn được phép sửa/xóa (BR-1.7) và không lỗi FK khi giảm HV1 về 0.
        await using (var cmd = await phien.CreateCommandAsync(
            """
            DECLARE @nd INT = (SELECT TOP 1 MaNguoiDung FROM NGUOIDUNG);
            INSERT INTO PHIEUDATCHO (MaPhieuDat, MaChuyenBay, MaHangVe, HoTenHanhKhach, CMND, DienThoai, GiaTien, TrangThai, MaNguoiDung)
            VALUES (@MaPd, @MaCb, 'HV1', N'Khách Hủy', '012345678', '0900000001', 1575000, 3, @nd);
            """))
        {
            cmd.Parameters.Add("@MaPd", SqlDbType.VarChar, 15).Value = maPhieuDat;
            cmd.Parameters.Add("@MaCb", SqlDbType.VarChar, 10).Value = maChuyenBay;
            await cmd.ExecuteNonQueryAsync();
        }

        Assert.Equal(TrangThaiSuaXoaChuyenBay.ChoPhep, await repo.KhoaVaKiemTraSuaXoaAsync(maChuyenBay));
        await repo.CapNhatAsync(cb with { DonGia = 1_800_000m }, [new(maChuyenBay, "HV2", 25)], []);
        var sauSua = await repo.LayChiTietAsync(maChuyenBay);
        Assert.NotNull(sauSua);
        Assert.Equal(1_800_000m, sauSua.ChuyenBay.DonGia);
        Assert.Empty(sauSua.SanBayTrungGian);
        Assert.Contains(sauSua.HangVe, h => h.MaHangVe == "HV1" && h.SoGhe == 0);

        // Xóa mềm ẩn khỏi danh sách nhưng vẫn giữ mã trong CHUYENBAY.
        await repo.XoaMemAsync(maChuyenBay);
        Assert.Null(await repo.LayChiTietAsync(maChuyenBay));
        Assert.True(await repo.TonTaiMaAsync(maChuyenBay, khoa: true));

        await phien.RollbackAsync();
    }

    [DbFact]
    public async Task QuyDinhService_XungDotRowVersion_Tra409VaRollback()
    {
        await DamBaoBonSanBayAsync();
        var auth = new AuthGia { MaNguoiDung = await LayIdNguoiDungFixtureAsync(), VaiTro = VaiTro.QuanLy };
        var dongHo = new DongHoGia { BayGio = new DateTime(2026, 12, 13, 10, 0, 0) };

        await using var phien1 = _db.TaoPhien();
        await using var phien2 = _db.TaoPhien();
        var service1 = TaoQuyDinhService(phien1, auth, dongHo);
        var service2 = TaoQuyDinhService(phien2, auth, dongHo);

        var bang1 = await service1.LayBangQuyDinhAsync();
        var bang2 = await service2.LayBangQuyDinhAsync();

        try
        {
            await service1.CapNhatThamSoAsync(bang1.ThamSo
                .Select(t => new ThayDoiThamSoDto(
                    t.TenThamSo,
                    t.TenThamSo == TenThamSo.ThoiGianBayToiThieu ? 45 : t.GiaTri,
                    t.RowVersion))
                .ToList());

            var loi = await Assert.ThrowsAsync<XungDotException>(() => service2.CapNhatThamSoAsync(bang2.ThamSo
                .Select(t => new ThayDoiThamSoDto(
                    t.TenThamSo,
                    t.TenThamSo == TenThamSo.ThoiGianDungToiDa ? 25 : t.GiaTri,
                    t.RowVersion))
                .ToList()));

            Assert.Equal(409, loi.MaHttp);
            Assert.Equal("BR-6.6", loi.MaQuyDinh);

            var hienTai = await service1.LayBangQuyDinhAsync();
            Assert.Equal(45, hienTai.ThamSo.Single(x => x.TenThamSo == TenThamSo.ThoiGianBayToiThieu).GiaTri);
            Assert.Equal(20, hienTai.ThamSo.Single(x => x.TenThamSo == TenThamSo.ThoiGianDungToiDa).GiaTri);
        }
        finally
        {
            var moi = await service1.LayBangQuyDinhAsync();
            await service1.CapNhatThamSoAsync(moi.ThamSo
                .Select(t => new ThayDoiThamSoDto(
                    t.TenThamSo,
                    t.TenThamSo == TenThamSo.ThoiGianBayToiThieu ? 30 : t.GiaTri,
                    t.RowVersion))
                .ToList());
        }
    }

    [DbFact]
    public async Task QuyDinhService_HieuLucKhongHoiTo_VaCamXoaDanhMucDangThamChieu()
    {
        await DamBaoBonSanBayAsync();
        var userId = await LayIdNguoiDungFixtureAsync();
        var dongHo = new DongHoGia { BayGio = new DateTime(2026, 12, 13, 10, 0, 0) };
        var authQuanLy = new AuthGia { MaNguoiDung = userId, VaiTro = VaiTro.QuanLy };

        await using var phien = _db.TaoPhien();
        var qdService = TaoQuyDinhService(phien, authQuanLy, dongHo);
        var cbService = TaoChuyenBayService(phien, authQuanLy, dongHo);
        var bvService = TaoBanVeService(phien, authQuanLy, dongHo);
        var dvService = TaoDatVeService(phien, authQuanLy, dongHo);

        var maCbCu = ("T3C" + Guid.NewGuid().ToString("N")[..7]).ToUpperInvariant();
        var maCbMoi = ("T3M" + Guid.NewGuid().ToString("N")[..7]).ToUpperInvariant();

        try
        {
            await cbService.TaoAsync(new(
                maCbCu, "TVD", "TVA", new DateTime(2026, 12, 20, 8, 0, 0), 45, 1_000_000m,
                [new("HV1", 10)], []));
            var veCu = await bvService.BanTrucTiepAsync(new(maCbCu, "HV1", "Khách Vé", "012345678", "0900000001"));
            var phieuCu = await dvService.TaoPhieuAsync(new(maCbCu, "HV1", "Khách Phiếu", "012345679", "0900000002"));
            Assert.Equal(1_050_000m, veCu.GiaTien);
            Assert.Equal(1_050_000m, phieuCu.GiaTien);

            // Quản lý nâng thời gian bay tối thiểu lên 60 và tỉ lệ HV1 lên 120%.
            var bang = await qdService.LayBangQuyDinhAsync();
            await qdService.CapNhatThamSoAsync(bang.ThamSo
                .Select(t => new ThayDoiThamSoDto(
                    t.TenThamSo,
                    t.TenThamSo == TenThamSo.ThoiGianBayToiThieu ? 60 : t.GiaTri,
                    t.RowVersion))
                .ToList());
            var hv1 = bang.HangVe.Single(h => h.MaHangVe == "HV1");
            await qdService.SuaHangVeAsync(new("HV1", hv1.TenHangVe, 120m, true,
                hv1.TenHangVe, hv1.TiLeDonGia, hv1.TrangThai));

            // BR-6.5: chuyến bay, vé, phiếu đã lập giữ nguyên; xuất vé từ phiếu giữ giá chốt trên phiếu.
            Assert.Equal(45, (await cbService.LayChiTietAsync(maCbCu)).ChuyenBay.ThoiGianBay);
            Assert.Equal(1_050_000m, (await bvService.LayVeAsync(veCu.MaVe)).GiaTien);
            var veTuPhieu = await bvService.XuatTuPhieuAsync(phieuCu.MaPhieuDat);
            Assert.Equal(1_050_000m, veTuPhieu.GiaTien);

            // Giao dịch kế tiếp áp dụng quy định mới ngay lập tức.
            var veMoi = await bvService.BanTrucTiepAsync(new(maCbCu, "HV1", "Khách Mới", "012345670", "0900000003"));
            Assert.Equal(1_200_000m, veMoi.GiaTien);

            Assert.Equal("BR-1.4", (await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => cbService.TaoAsync(new(
                maCbMoi, "TVD", "TVA", new DateTime(2026, 12, 21, 8, 0, 0), 45, 1_000_000m,
                [new("HV1", 5)], [])))).MaQuyDinh);

            // BR-6.4: không xóa được sân bay / hạng vé đang tham chiếu; sân bay chưa dùng thì xóa được.
            Assert.Equal("BR-6.4", (await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => qdService.XoaSanBayAsync("TVD"))).MaQuyDinh);
            Assert.Equal("BR-6.4", (await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => qdService.XoaHangVeAsync("HV1"))).MaQuyDinh);
            await qdService.ThemSanBayAsync(new("ZZ9", "Sân bay thử nghiệm", "Thử", true));
            await qdService.XoaSanBayAsync("ZZ9");
        }
        finally
        {
            var moi = await qdService.LayBangQuyDinhAsync();
            await qdService.CapNhatThamSoAsync(moi.ThamSo
                .Select(t => new ThayDoiThamSoDto(
                    t.TenThamSo,
                    t.TenThamSo == TenThamSo.ThoiGianBayToiThieu ? 30 : t.GiaTri,
                    t.RowVersion))
                .ToList());
            var hv1 = moi.HangVe.Single(h => h.MaHangVe == "HV1");
            if (hv1.TiLeDonGia != 105m)
            {
                await qdService.SuaHangVeAsync(new("HV1", hv1.TenHangVe, 105m, true,
                    hv1.TenHangVe, hv1.TiLeDonGia, hv1.TrangThai));
            }
        }
    }

    private async Task DamBaoBonSanBayAsync()
    {
        await using var phien = _db.TaoPhien();
        await using var cmd = await phien.CreateCommandAsync(
            """
            IF NOT EXISTS (SELECT 1 FROM SANBAY WHERE MaSanBay = 'TVC')
                INSERT INTO SANBAY (MaSanBay, TenSanBay, ThanhPho, TrangThai)
                VALUES ('TVC', N'Sân bay thử C', N'TP C', 1);
            IF NOT EXISTS (SELECT 1 FROM SANBAY WHERE MaSanBay = 'TVE')
                INSERT INTO SANBAY (MaSanBay, TenSanBay, ThanhPho, TrangThai)
                VALUES ('TVE', N'Sân bay thử E', N'TP E', 1);
            """);
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task<int> LayIdNguoiDungFixtureAsync()
    {
        await using var phien = _db.TaoPhien();
        await using var cmd = await phien.CreateCommandAsync("SELECT TOP 1 MaNguoiDung FROM NGUOIDUNG;");
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    private static QuyDinhService TaoQuyDinhService(DbSession phien, IAuthContext auth, IDongHo dongHo) => new(
        phien,
        new QuyDinhRepository(phien),
        auth,
        new NhatKyService(new NhatKyRepository(phien), auth, dongHo));

    private static ChuyenBayService TaoChuyenBayService(DbSession phien, IAuthContext auth, IDongHo dongHo) => new(
        phien,
        new ChuyenBayRepository(phien),
        new ThamSoRepository(phien),
        auth,
        dongHo,
        new NhatKyService(new NhatKyRepository(phien), auth, dongHo));

    private static BanVeService TaoBanVeService(DbSession phien, IAuthContext auth, IDongHo dongHo) => new(
        phien,
        new SucChuaRepository(phien),
        new VeRepository(phien),
        new PhieuDatChoRepository(phien),
        new ThamSoRepository(phien),
        auth,
        dongHo,
        new NhatKyService(new NhatKyRepository(phien), auth, dongHo));

    private static DatVeService TaoDatVeService(DbSession phien, IAuthContext auth, IDongHo dongHo) => new(
        phien,
        new SucChuaRepository(phien),
        new PhieuDatChoRepository(phien),
        new ThamSoRepository(phien),
        auth,
        dongHo,
        new NhatKyService(new NhatKyRepository(phien), auth, dongHo));
}
