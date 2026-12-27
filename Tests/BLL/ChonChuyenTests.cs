using AirlineBooking.BLL.GiaoDich;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Loi;
using AirlineBooking.DAL.GiaoDich;

namespace AirlineBooking.Tests.BLL;

public sealed class ChonChuyenTests : IPhanBoRepository, ITimChuyenService
{
    private readonly DongHoGia _gio = new() { BayGio = new DateTime(2030, 1, 1, 23, 59, 59) };
    private readonly AuthGia _auth = new() { MaNguoiDung = 1, VaiTro = VaiTro.NhanVienBanVe };
    private ChuyenBayDto _cb = new("UX1", "DAD", "HAN", new DateTime(2030, 1, 3), 90, 10, false);
    private HanPhieu _han = new(2, 1);
    private int _docHan;
    private ChonChuyenService Service => new(this, this, _auth, _gio);

    [Fact]
    public async Task DungBienNgayVaGio_GiaLamTron()
    {
        var kq = await Service.XemAsync("UX1", "HV1", true, default);
        Assert.Null(kq.LyDo);
        Assert.Equal(11m, kq.DaChon!.Gia);
        Assert.Equal(new DateTime(2030, 1, 2), kq.HanXuat);
        _gio.BayGio = _gio.BayGio.AddSeconds(1);
        Assert.NotNull((await Service.XemAsync("UX1", null, true, default)).LyDo);
        _gio.BayGio = _cb.NgayGioKhoiHanh.AddTicks(-1);
        Assert.Null((await Service.XemAsync("UX1", null, false, default)).LyDo);
        _gio.BayGio = _cb.NgayGioKhoiHanh;
        await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => Service.XemAsync("UX1", null, false, default));
        Assert.Equal(2, _docHan);
    }

    [Fact]
    public async Task CauHinhSaiKhongChanBan_GiaNgoaiMienKhongDuocChon()
    {
        foreach (var han in new[] { new HanPhieu(null, 1), new(1, null), new(1, 2), new(0, 0) })
        {
            _han = han;
            Assert.NotNull((await Service.XemAsync("UX1", "HV1", true, default)).DaChon!.LyDo);
            Assert.Null((await Service.XemAsync("UX1", "HV1", false, default)).DaChon!.LyDo);
        }
        foreach (var tien in new[] { .1m, 999999999999999999m })
        {
            _cb = _cb with { DonGia = tien };
            Assert.NotNull((await Service.XemAsync("UX1", "HV1", false, default)).DaChon!.LyDo);
        }
        _auth.VaiTro = VaiTro.QuanTriHeThong;
        await Assert.ThrowsAsync<KhongDuQuyenException>(() => Service.XemAsync("UX1", null, false, default));
    }

    [Fact]
    public async Task BM4_DocHanMotLanMoiTrang_DungBienVaQuyen()
    {
        KetQuaTraCuuChuyenBay Dong(string ma, int ngay) =>
            new(ma,"DAD","Đi","HAN","Đến",_gio.BayGio.Date.AddDays(ngay),90,10,5,0,0,5);
        Assert.Empty(await Service.CanhBaoHanDatAsync([],default));
        Assert.Equal(0,_docHan);
        var trang = new[] { Dong("UX1",1), Dong("UX2",2), Dong("UX3",3) };
        var loi = await Service.CanhBaoHanDatAsync(trang,default);
        Assert.Equal("UX1",Assert.Single(loi).Key);
        Assert.Equal(1,_docHan);
        _han = new(null,0);
        Assert.Equal(3,(await Service.CanhBaoHanDatAsync(trang,default)).Count);
        Assert.Equal(2,_docHan);
        _auth.VaiTro = VaiTro.QuanTriHeThong;
        await Assert.ThrowsAsync<KhongDuQuyenException>(() => Service.CanhBaoHanDatAsync(trang,default));
        Assert.Equal(2,_docHan);
    }

    [Fact]
    public async Task BaoGia_XacNhanDungCap_Lich_Han_Gia_Ghe()
    {
        var chon = await Service.XemAsync("UX1","HV1",true,default);
        var hang = chon.DaChon!;
        var gia = chon.BaoGia!;
        var nhom = new NhomTaiQuay(gia,[new("UX1","HV1","Mẫu","000000001","0900000000")],null,chon.HanXuat);
        Assert.Null(nhom.SoVoi(chon).LyDo);
        Assert.Equal(3,nhom.SoVoi(chon with { DaChon = hang with { Trong = 3 } }).Gia!.SoGheTrong);
        foreach (var sai in new[] {
            chon with { DaChon = null },
            chon with { DaChon = null, LyDo = "Không hợp lệ" },
            chon with { DaChon = hang with { LyDo = "Đã đóng" } },
            chon with { DaChon = hang with { Gia = null } },
            chon with { DaChon = hang with { Trong = 0 } },
            chon with { HanXuat = chon.HanXuat!.Value.AddDays(-1) },
            chon with { Chuyen = _cb with { MaChuyenBay = "UX2" } },
            chon with { DaChon = hang with { Hang = hang.Hang with { MaHangVe = "HV2" } } },
            chon with { Chuyen = _cb with { MaSanBayDi = "SGN" } },
            chon with { Chuyen = _cb with { MaSanBayDen = "SGN" } },
            chon with { Chuyen = _cb with { NgayGioKhoiHanh = _cb.NgayGioKhoiHanh.AddMinutes(1) } }
        })
        {
            var kq = nhom.SoVoi(sai);
            Assert.Null(kq.Gia);
            Assert.NotNull(kq.LyDo);
        }
        foreach (var moi in new[] { hang with { Gia = 12 }, hang with { Gia = 9 },
                 hang with { Hang = hang.Hang with { TenHangVe = "Tên mới" } } })
        {
            var kq = nhom.SoVoi(chon with { DaChon = moi });
            Assert.NotNull(kq.LyDo);
            Assert.Equal(moi.Gia,kq.Gia!.GiaDuKien);
            Assert.Equal(moi.Hang.TenHangVe,kq.Gia.TenHangVe);
        }
    }

    public Task<IReadOnlyDictionary<string, PhanBo>> DocAsync(IReadOnlyList<string> ma, CancellationToken ct) =>
        Task.FromResult<IReadOnlyDictionary<string, PhanBo>>(new Dictionary<string, PhanBo>
        {
            ["UX1"] = new(_cb, [new(_cb, new("HV1", "Hạng thử", 105m, true), 1, 1)])
        });
    public Task<(ChuyenBayDto Chuyen, string? TenHang)?> DocLichVeAsync(string ma, string hang, CancellationToken ct) =>
        throw new NotSupportedException();

    public Task<int?> DocSoNgayHuyDeInAsync(CancellationToken ct) => throw new NotSupportedException();

    public Task<HanPhieu> DocHanAsync(CancellationToken ct)
    {
        _docHan++;
        return Task.FromResult(_han);
    }
    public Task<IReadOnlyList<SanBayDto>> SanBayAsync(CancellationToken ct) => throw new NotSupportedException();
    public Task<KetQuaPhanTrang<ChuyenTimDuoc>> TimAsync(LocChuyen loc, IReadOnlyList<SanBayDto> sanBay,
        DateTime luc, CancellationToken ct) => throw new NotSupportedException();
}
