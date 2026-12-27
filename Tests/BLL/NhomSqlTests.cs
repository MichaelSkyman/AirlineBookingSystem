using AirlineBooking.BLL;
using AirlineBooking.BLL.GiaoDich;
using AirlineBooking.BLL.HeThong;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Loi;
using AirlineBooking.Common.ThoiGian;
using AirlineBooking.DAL;
using AirlineBooking.DAL.GiaoDich;
using AirlineBooking.Tests.DAL;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;

namespace AirlineBooking.Tests.BLL;

public sealed class NhomSqlTests(GiaoDichSqlFixture db) : IClassFixture<GiaoDichSqlFixture>
{
    private ServiceProvider DichVu(DuLieuChungTu cap)
    {
        var s = new ServiceCollection().AddDal(db.ChuoiKetNoi).AddBll();
        s.AddSingleton<IDongHo>(new DongHoGia { BayGio = new DateTime(2059,12,20) });
        s.AddScoped<IAuthContext>(_ => new AuthGia { MaNguoiDung=cap.MaNguoiDung, VaiTro=VaiTro.NhanVienBanVe });
        return s.BuildServiceProvider(true);
    }

    private static async Task<NhomTaiQuay> Nhom(ServiceProvider provider, DuLieuChungTu cap, int n)
    {
        await using var scope = provider.CreateAsyncScope();
        var baoGia = await scope.ServiceProvider.GetRequiredService<IBanVeService>().XemChuyenHangAsync(cap.MaChuyenBay, cap.MaHangVe);
        return new(baoGia,Enumerable.Range(1,n).Select(i =>
            new YeuCauGiaoDichDto(cap.MaChuyenBay,cap.MaHangVe,"Khách "+i,"00000000"+i,"0900000000")).ToArray(),"QR");
    }

    private static async Task<string[]> Luu(ServiceProvider provider, NhomTaiQuay nhom)
    {
        await using var scope = provider.CreateAsyncScope();
        if (nhom.ThanhToan == null)
            return (await scope.ServiceProvider.GetRequiredService<IDatVeService>().DatNhomAsync(nhom)).Select(p=>p.MaPhieuDat).ToArray();
        return (await scope.ServiceProvider.GetRequiredService<IBanVeService>().BanNhomAsync(nhom)).Select(v=>v.MaVe).ToArray();
    }

    private async Task<int> SoDong(string sql)
    {
        await using var phien = db.TaoPhien();
        await using var cmd = await phien.CreateCommandAsync(sql);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    private const string Dem = "SELECT (SELECT COUNT(*) FROM VE)+(SELECT COUNT(*) FROM PHIEUDATCHO)+(SELECT COUNT(*) FROM NHATKY)";

    [DbFact]
    public async Task DoiGia_ThieuGhe_SaiNguoiCuoi_KhongGhi()
    {
        var cap = await db.TaoCapAsync(4);
        using var services = DichVu(cap);
        var nhom = await Nhom(services,cap,5);
        var dau = await SoDong(Dem);
        foreach (var pay in new string?[]{"CASH",null})
        {
            var y = nhom with { ThanhToan=pay };
            await Assert.ThrowsAsync<XungDotException>(()=>Luu(services,y));
            await Assert.ThrowsAsync<DuLieuKhongHopLeException>(()=>Luu(services,y with { Khach=[..y.Khach, y.Khach[0]] }));
            await Assert.ThrowsAsync<DuLieuKhongHopLeException>(()=>Luu(services,y with { Khach=[y.Khach[0],y.Khach[1] with { CMND="X" }] }));
            var doi = await Assert.ThrowsAsync<XungDotException>(()=>Luu(services,y with { Khach=[y.Khach[0]], BaoGia=y.BaoGia with { GiaDuKien=1 } }));
            Assert.Equal("DOI_GIA",doi.MaQuyDinh);
        }
        Assert.Equal(dau,await SoDong(Dem));
    }

    [DbFact]
    public async Task LoiAuditNguoiThuBa_RollbackTatCa()
    {
        var cap=await db.TaoCapAsync(5);
        using var services=DichVu(cap);
        var nhom=await Nhom(services,cap,5);
        var dau=await SoDong(Dem);
        var so=await SoDong("SELECT COUNT(*) FROM NHATKY");
        await SoDong($"CREATE TRIGGER Fail3 ON NHATKY AFTER INSERT AS BEGIN IF (SELECT COUNT(*) FROM NHATKY)={so+3} THROW 51011,N'fail 3',1; END");
        try
        {
            foreach(var pay in new string?[]{"POS",null})
            {
                Assert.Equal(51011,(await Assert.ThrowsAsync<SqlException>(()=>Luu(services,nhom with { ThanhToan=pay }))).Number);
                Assert.Equal(dau,await SoDong(Dem));
            }
        }
        finally { await SoDong("DROP TRIGGER Fail3"); }
        var ids=await Luu(services,nhom);
        Assert.Equal(5,ids.Distinct().Count());
        Assert.Equal(dau+10,await SoDong(Dem));
    }

    [DbFact]
    public async Task HanGiuDaDoi_ChoXacNhanLai_KhongGhi()
    {
        var cap = await db.TaoCapAsync(5);
        using var services = DichVu(cap);
        var nhom = await Nhom(services,cap,4);
        var dau = await SoDong(Dem);
        var loi = await Assert.ThrowsAsync<XungDotException>(() =>
            Luu(services,nhom with { ThanhToan = null, HanXuat = new DateTime(2099,1,1) }));
        Assert.Contains("Hạn giữ chỗ",loi.Message);
        Assert.Equal(dau,await SoDong(Dem));
        Assert.Equal(4,(await Luu(services,nhom with { ThanhToan = null })).Distinct().Count());
        Assert.Equal(dau+8,await SoDong(Dem));
    }

    [DbFact]
    public async Task BanVaDat_TranhNamGhe()
    {
        var cap=await db.TaoCapAsync(5);
        using var services=DichVu(cap);
        var nhom=await Nhom(services,cap,5);
        var dau=await SoDong(Dem);
        var start=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<int> Thu(NhomTaiQuay y)
        {
            await start.Task;
            try { return (await Luu(services,y)).Distinct().Count(); }
            catch (XungDotException) { return 0; }
        }
        var tasks=new[]{Thu(nhom),Thu(nhom with { ThanhToan=null })};
        start.SetResult();
        Assert.Equal(new[]{0,5},(await Task.WhenAll(tasks)).Order().ToArray());
        Assert.Equal(dau+10,await SoDong(Dem));
        await using var db2=db.TaoPhien();
        Assert.Equal(0,(await new SucChuaRepository(db2).DocAsync(cap.MaChuyenBay,cap.MaHangVe))!.SoGheTrong);
    }
}
