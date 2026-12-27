using System.Data;
using AirlineBooking.BLL.GiaoDich;
using AirlineBooking.BLL.TraCuu;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Loi;
using AirlineBooking.DAL.Data;
using AirlineBooking.DAL.GiaoDich;
using AirlineBooking.DAL.TraCuu;
using AirlineBooking.Tests.BLL;
using Microsoft.Data.SqlClient;
using Xunit.Abstractions;

namespace AirlineBooking.Tests.DAL;

public sealed class ChonChuyenSqlTests(GiaoDichSqlFixture db, ITestOutputHelper log) : IClassFixture<GiaoDichSqlFixture>
{
    private static readonly DongHoGia Gio = new() { BayGio = new DateTime(2059, 12, 31, 12, 0, 0) };
    private static ChonChuyenService Tao(IDbSession phien, IPhanBoRepository? kho = null)
    {
        var auth = new AuthGia { MaNguoiDung = 1, VaiTro = VaiTro.QuanLy };
        var tim = new TimChuyenService(new TraCuuService(new TraCuuRepository(phien), Gio),
            new TraChuyenRepository(phien), auth);
        return new(tim, kho ?? new PhanBoRepository(phien), auth, Gio);
    }

    [DbFact]
    public async Task DemLenhDoc_KhongTangTheoSoChuyen()
    {
        await using var phien = new DemLenh(db.TaoPhien());
        var service = Tao(phien);
        for (var i = 0; i < 20; i++) await db.TaoCapAsync(3);
        var loc = new LocChuyen("TVD", "TVA", null, null, 1);
        var kq = await service.TimAsync(loc, true, default);
        Assert.Equal(20, kq.Trang!.DanhSach.Count);
        Assert.Equal(4, phien.SoLenh);
        log.WriteLine($"20 flights: {phien.SoLenh} commands");
        var ma = kq.Trang.DanhSach.First().Chuyen.MaChuyenBay;
        var don = await service.TimAsync(loc with { MaChuyenTim = ma }, true, default);
        Assert.Single(don.Trang!.DanhSach);
        log.WriteLine($"1 flight: {phien.SoLenh - 4} commands");
        Assert.Equal(8, phien.SoLenh);
        await service.XemAsync(ma, null, false, default);
        Assert.Equal(9, phien.SoLenh);
        await service.XemAsync(ma, null, true, default);
        Assert.Equal(11, phien.SoLenh);
        Assert.Empty((await service.TimAsync(loc with { MaChuyenTim = "MISSING" }, true, default)).Trang!.DanhSach);
        Assert.Equal(13, phien.SoLenh);
        log.WriteLine("Sale detail 1 command. Reservation detail 2. Empty exact search 2.");
        await using var chen = db.TaoPhien();
        await using var tao = await chen.CreateCommandAsync("""
            INSERT CHUYENBAY (MaChuyenBay,MaSanBayDi,MaSanBayDen,NgayGioKhoiHanh,ThoiGianBay,DonGia)
            VALUES ('UX999','TVA','TVD','20600101',90,100000);
            INSERT CT_HANGVE_CHUYENBAY VALUES ('UX999','HV1',5),('UX999','HV2',3);
            """);
        await tao.ExecuteNonQueryAsync();
        var mot = await service.TimAsync(loc with { Di = "TVA", Den = "TVD" }, true, default);
        Assert.Equal(8L, Assert.Single(mot.Trang!.DanhSach).Trong);
        Assert.Equal(17, phien.SoLenh);
        log.WriteLine("BM4 one flight, two classes: 4 commands");
    }

    [DbFact]
    public async Task DocCapQuyDinh_ChoGhiHoanTat_KhongTraNguongDangSua()
    {
        await using var ghi = db.TaoPhien();
        await using var doc = db.TaoPhien();
        var kho = new PhanBoRepository(doc);
        var cu = await kho.DocHanAsync(default);
        await ghi.BeginTransactionAsync();
        Task<HanPhieu> dangDoc;
        try
        {
            await using var sua = await ghi.CreateCommandAsync("""
                UPDATE THAMSO SET GiaTri=GiaTri+1
                WHERE TenThamSo IN ('SoNgayDatVeTruocToiThieu','SoNgayHuyPhieuTruocKhoiHanh');
                """);
            Assert.Equal(2, await sua.ExecuteNonQueryAsync());
            dangDoc = kho.DocHanAsync(default);
            await Task.Delay(100);
            Assert.False(dangDoc.IsCompleted);
        }
        finally
        {
            await ghi.RollbackAsync();
        }
        Assert.Equal(cu, await dangDoc);
        Assert.False(doc.InTransaction);
    }

    [DbFact]
    public async Task DocLaiSauDoiLich_KhongGhepTheoMa()
    {
        var ma = (await db.TaoCapAsync(5)).MaChuyenBay;
        await using var phien = db.TaoPhien();
        var chen = new DoiLich(db, new PhanBoRepository(phien));
        var service = Tao(phien, chen);
        var loc = new LocChuyen(null, null, null, ma, 1);
        var dong = Assert.Single((await service.TimAsync(loc, false, default)).Trang!.DanhSach);
        Assert.Null(dong.Trong);
        Assert.Contains("tìm lại", dong.LyDo);
        Assert.Equal(91, (await service.XemAsync(ma, null, false, default)).Chuyen.ThoiGianBay);
    }

    [DbFact]
    public async Task HangDong_SoGheGiongDuongKhoa_VaKhongDemHangNgung()
    {
        var cap = await db.TaoCapAsync(0);
        await using var phien = db.TaoPhien();
        var service = Tao(phien);
        var ma = cap.MaChuyenBay;
        await using var tao = await phien.CreateCommandAsync("""
            INSERT HANGVE VALUES ('UX3', N'Hạng bổ sung', 120, 1), ('UX4', N'Chưa cấp', 90, 1);
            INSERT CT_HANGVE_CHUYENBAY VALUES (@Ma, 'UX3', 4);
            """);
        tao.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = ma;
        await tao.ExecuteNonQueryAsync();
        var ds = await service.XemAsync(ma, "UX3", false, default);
        Assert.Equal(2, ds.Hang.Count);
        Assert.Equal(144000m, ds.DaChon!.Gia);
        var khoa = await phien.ExecuteInTransactionAsync(ct => new SucChuaRepository(phien).KhoaVaDocAsync(ma, "UX3", ct));
        Assert.Equal(khoa!.SoGheTrong, ds.DaChon.Trong);
        await using var doi = await phien.CreateCommandAsync("UPDATE HANGVE SET TrangThai=0, TiLeDonGia=115 WHERE MaHangVe='UX3'");
        await doi.ExecuteNonQueryAsync();
        await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => service.XemAsync(ma, "UX3", false, default));
        var loc = new LocChuyen(null, null, null, ma, 1);
        var dong = Assert.Single((await service.TimAsync(loc, false, default)).Trang!.DanhSach);
        Assert.Equal(0L, dong.Trong);
        Assert.NotNull(dong.LyDo);
        Assert.Equal(138000m, (await service.XemAsync(ma, null, false, default)).Hang.Single(h => !h.Hang.TrangThai).Gia);
    }

    private sealed class DoiLich(GiaoDichSqlFixture db, IPhanBoRepository kho) : IPhanBoRepository
    {
        public async Task<IReadOnlyDictionary<string, PhanBo>> DocAsync(IReadOnlyList<string> ma, CancellationToken ct)
        {
            await using var khac = db.TaoPhien();
            await using var sua = await khac.CreateCommandAsync("UPDATE CHUYENBAY SET ThoiGianBay=91 WHERE MaChuyenBay=@Ma", ct);
            sua.Parameters.Add("@Ma", SqlDbType.VarChar, 10).Value = ma.Single();
            await sua.ExecuteNonQueryAsync(ct);
            return await kho.DocAsync(ma, ct);
        }
        public Task<(ChuyenBayDto Chuyen, string? TenHang)?> DocLichVeAsync(string ma, string hang, CancellationToken ct) =>
            kho.DocLichVeAsync(ma, hang, ct);

        public Task<int?> DocSoNgayHuyDeInAsync(CancellationToken ct) => kho.DocSoNgayHuyDeInAsync(ct);

        public Task<HanPhieu> DocHanAsync(CancellationToken ct) => kho.DocHanAsync(ct);
    }

    private sealed class DemLenh(IDbSession inner) : IDbSession
    {
        public int SoLenh { get; private set; }
        public Task<SqlCommand> CreateCommandAsync(string sql, CancellationToken cancellationToken = default)
        {
            SoLenh++;
            return inner.CreateCommandAsync(sql, cancellationToken);
        }
        public bool InTransaction => inner.InTransaction;
        public Task BeginTransactionAsync(IsolationLevel isolationLevel, CancellationToken cancellationToken) =>
            inner.BeginTransactionAsync(isolationLevel, cancellationToken);
        public Task CommitAsync(CancellationToken ct) => inner.CommitAsync(ct);
        public Task RollbackAsync(CancellationToken ct) => inner.RollbackAsync(ct);
        public void Dispose() => inner.Dispose();
        public ValueTask DisposeAsync() => inner.DisposeAsync();
    }
}
