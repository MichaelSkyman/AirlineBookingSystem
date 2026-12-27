using AirlineBooking.BLL.GiaoDich;
using AirlineBooking.BLL.TraCuu;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.DAL.GiaoDich;
using AirlineBooking.DAL.TraCuu;
using AirlineBooking.Tests.BLL;

namespace AirlineBooking.Tests.DAL;

public sealed class TimChuyenSqlTests(GiaoDichSqlFixture db) : IClassFixture<GiaoDichSqlFixture>
{
    [DbFact]
    public async Task BonMuoiMotChuyenTrungGio_MaDocLapVoiTrangVaKhoangMacDinh()
    {
        await using var phien = db.TaoPhien();
        await using var lenh = await phien.CreateCommandAsync("""
            INSERT SANBAY (MaSanBay,TenSanBay,ThanhPho,TrangThai)
                VALUES ('UXA',N'Mới',N'Đi',1),('UXB',N'Đóng',N'Đến',0);
            DECLARE @i int = 1;
            WHILE @i <= 41
            BEGIN
                INSERT CHUYENBAY (MaChuyenBay,MaSanBayDi,MaSanBayDen,NgayGioKhoiHanh,ThoiGianBay,DonGia)
                VALUES (CONCAT('UX',100+@i),'UXA','TVA','20600101',90,100000);
                SET @i += 1;
            END;
            """);
        await lenh.ExecuteNonQueryAsync();
        var gio = new DongHoGia();
        var service = new TimChuyenService(new TraCuuService(new TraCuuRepository(phien), gio),
            new TraChuyenRepository(phien), new AuthGia { MaNguoiDung = 1, VaiTro = VaiTro.QuanLy });
        var sb = await service.SanBayAsync(default);
        Assert.Contains(sb, s => s.MaSanBay == "UXA");
        Assert.DoesNotContain(sb, s => s.MaSanBay == "UXB");
        var loc = new LocChuyen("UXA", "TVA", new DateTime(2060, 1, 1), null, 1);
        var ma = new List<string>();
        for (var i = 1; i <= 3; i++)
        {
            var trang = await service.TimAsync(loc with { Trang = i }, sb, gio.BayGio, default);
            Assert.Equal(41, trang.TongSoDong);
            Assert.Equal(i == 3 ? 1 : 20, trang.DanhSach.Count);
            ma.AddRange(trang.DanhSach.Select(t => t.Chuyen.MaChuyenBay));
        }
        Assert.Equal(Enumerable.Range(101, 41).Select(i => $"UX{i}"), ma);
        var theoMa = loc with { Ngay = null, MaChuyenTim = "ux141" };
        Assert.Equal("Mới", Assert.Single((await service.TimAsync(theoMa, sb, gio.BayGio, default)).DanhSach).TenDi);
        Assert.Empty((await service.TimAsync(theoMa with { Di = "TVD" }, sb, gio.BayGio, default)).DanhSach);
    }
}
