using AirlineBooking.BLL.KhaiThacBay;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.HeThong;
using AirlineBooking.Common.Loi;
using AirlineBooking.DAL.KhaiThacBay;

namespace AirlineBooking.Tests.BLL;

public sealed class ChuyenBayServiceTests
{
    private readonly PhienGia _phien = new();
    private readonly NhatKyGia _nhatKy = new();
    private readonly AuthGia _auth = new() { MaNguoiDung = 5, VaiTro = VaiTro.NhanVienDieuHanh };
    private readonly DongHoGia _dongHo = new() { BayGio = new DateTime(2026, 12, 7, 9, 0, 0) };
    private readonly KhoThamSoGia _thamSo = new();
    private readonly KhoChuyenBayGia _kho = new();
    private readonly ChuyenBayService _service;

    public ChuyenBayServiceTests()
    {
        _thamSo.GiaTri[TenThamSo.SoSanBayToiDa] = 10;
        _thamSo.GiaTri[TenThamSo.ThoiGianBayToiThieu] = 30;
        _thamSo.GiaTri[TenThamSo.SoSanBayTrungGianToiDa] = 2;
        _thamSo.GiaTri[TenThamSo.ThoiGianDungToiThieu] = 10;
        _thamSo.GiaTri[TenThamSo.ThoiGianDungToiDa] = 20;

        _kho.SanBay.AddRange([
            new("SGN", "Tân Sơn Nhất", "TP.HCM", true),
            new("HAN", "Nội Bài", "Hà Nội", true),
            new("DAD", "Đà Nẵng", "Đà Nẵng", true),
            new("CXR", "Cam Ranh", "Khánh Hòa", true),
            new("OFF", "Tạm đóng", "Khác", false),
        ]);
        _kho.HangVe.AddRange([
            new("HV1", "Hạng 1", 105m, true),
            new("HV2", "Hạng 2", 100m, true),
            new("HV0", "Ngừng", 90m, false),
        ]);

        _service = new ChuyenBayService(_phien, _kho, _thamSo, _auth, _dongHo, _nhatKy);
    }

    private YeuCauLuuChuyenBayDto YeuCauHopLe(string ma = "vn201") => new(
        ma,
        "sgn",
        "han",
        new DateTime(2026, 12, 10, 8, 30, 0),
        120,
        1_500_000m,
        [new("HV1", 10), new("HV2", 30)],
        [new("DAD", 15, " Dừng đón khách ")]);

    [Theory]
    [InlineData(VaiTro.NhanVienBanVe)]
    [InlineData(VaiTro.QuanTriHeThong)]
    [InlineData(null)]
    public async Task KhongCoQuyen_MoiThaoTacBiTuChoi403(string? vaiTro)
    {
        _auth.VaiTro = vaiTro;

        await Assert.ThrowsAsync<KhongDuQuyenException>(() => _service.DanhSachAsync());
        await Assert.ThrowsAsync<KhongDuQuyenException>(() => _service.KhoiTaoBm1Async());
        await Assert.ThrowsAsync<KhongDuQuyenException>(() => _service.KiemTraMaChuyenBayAsync("VN201"));
        await Assert.ThrowsAsync<KhongDuQuyenException>(() => _service.TaoAsync(YeuCauHopLe()));
        await Assert.ThrowsAsync<KhongDuQuyenException>(() => _service.SuaAsync("VN201", YeuCauHopLe()));
        await Assert.ThrowsAsync<KhongDuQuyenException>(() => _service.XoaAsync("VN201"));
        Assert.Equal(0, _phien.SoCommit);
    }

    [Theory]
    [InlineData(VaiTro.NhanVienDieuHanh)]
    [InlineData(VaiTro.QuanLy)]
    public async Task DieuHanhVaQuanLy_TaoThanhCongGhiNhatKyTrongGiaoDich(string vaiTro)
    {
        _auth.VaiTro = vaiTro;

        var ma = await _service.TaoAsync(YeuCauHopLe());

        Assert.Equal("VN201", ma);
        Assert.Equal(1, _phien.SoCommit);
        var chiTiet = await _service.LayChiTietAsync("VN201");
        Assert.Equal("SGN", chiTiet.ChuyenBay.MaSanBayDi);
        Assert.Equal("HAN", chiTiet.ChuyenBay.MaSanBayDen);
        Assert.Single(chiTiet.SanBayTrungGian);
        Assert.Equal("Dừng đón khách", chiTiet.SanBayTrungGian[0].GhiChu);
        Assert.Equal(2, chiTiet.HangVe.Count);
        var log = Assert.Single(_nhatKy.Dong);
        Assert.Equal(HanhDong.ThemChuyenBay, log.HanhDong);
        Assert.Equal("CHUYENBAY VN201", log.DoiTuong);
    }

    [Fact]
    public async Task KhoiTaoBm1_ChiTraDanhMucHoatDongVaKiemTraDuDanhMuc()
    {
        var khoiTao = await _service.KhoiTaoBm1Async();

        Assert.True(khoiTao.DuDanhMucNen);
        Assert.Equal(4, khoiTao.SanBayHoatDong.Count);
        Assert.Equal(2, khoiTao.HangVeHoatDong.Count);
        Assert.Equal(30, khoiTao.QuyDinh.ThoiGianBayToiThieu);

        _kho.SanBay.RemoveAll(s => s.TrangThai && s.MaSanBay != "SGN");
        var thieu = await _service.KhoiTaoBm1Async();
        Assert.False(thieu.DuDanhMucNen);
    }

    [Fact]
    public async Task KiemTraMa_PhatHienSaiDinhDangVaTrungMa()
    {
        await _service.TaoAsync(YeuCauHopLe("VN201"));

        var sai = await _service.KiemTraMaChuyenBayAsync("v1");
        var trung = await _service.KiemTraMaChuyenBayAsync("vn201");
        var ok = await _service.KiemTraMaChuyenBayAsync("vn202");

        Assert.False(sai.HopLe);
        Assert.False(trung.HopLe);
        Assert.True(ok.HopLe);
    }

    [Theory]
    [InlineData("VN")]
    [InlineData("VN-201")]
    [InlineData("VN123456789")]
    public async Task Tao_MaKhongHopLe_TuChoiBr11(string ma)
    {
        var loi = await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => _service.TaoAsync(YeuCauHopLe(ma)));

        Assert.Equal("BR-1.1", loi.MaQuyDinh);
        Assert.Equal("MaChuyenBay", loi.TenTruong);
        Assert.Equal(0, _phien.SoCommit);
    }

    [Fact]
    public async Task Tao_TrungMa_Tra409()
    {
        await _service.TaoAsync(YeuCauHopLe("VN201"));

        var loi = await Assert.ThrowsAsync<XungDotException>(() => _service.TaoAsync(YeuCauHopLe("VN201")));

        Assert.Equal(409, loi.MaHttp);
        Assert.Equal("BR-1.1", loi.MaQuyDinh);
    }

    [Fact]
    public async Task Tao_SanBayNgungHoacQuaSoToiDa_TuChoiBr12()
    {
        var ngung = YeuCauHopLe() with { MaSanBayDen = "OFF" };
        var loi1 = await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => _service.TaoAsync(ngung));
        Assert.Equal("BR-1.2", loi1.MaQuyDinh);

        _thamSo.GiaTri[TenThamSo.SoSanBayToiDa] = 3; // hiện có 4 sân bay đang hoạt động
        var loi2 = await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => _service.TaoAsync(YeuCauHopLe()));
        Assert.Equal("BR-1.2", loi2.MaQuyDinh);
    }

    [Fact]
    public async Task Tao_SanBayTrungNhau_TuChoiBr13()
    {
        var trungDiDen = YeuCauHopLe() with { MaSanBayDen = "SGN" };
        Assert.Equal("BR-1.3", (await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => _service.TaoAsync(trungDiDen))).MaQuyDinh);

        var tgTrungDi = YeuCauHopLe() with { SanBayTrungGian = [new("SGN", 15, null)] };
        Assert.Equal("BR-1.3", (await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => _service.TaoAsync(tgTrungDi))).MaQuyDinh);

        var tgTrungNhau = YeuCauHopLe() with { SanBayTrungGian = [new("DAD", 15, null), new("DAD", 15, null)] };
        Assert.Equal("BR-1.3", (await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => _service.TaoAsync(tgTrungNhau))).MaQuyDinh);
    }

    [Fact]
    public async Task Tao_ThoiGianBayVaTrungGian_DocDongThamSoQd1()
    {
        _thamSo.GiaTri[TenThamSo.ThoiGianBayToiThieu] = 45;
        var ngan = YeuCauHopLe() with { ThoiGianBay = 44 };
        Assert.Equal("BR-1.4", (await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => _service.TaoAsync(ngan))).MaQuyDinh);

        var quaSoTg = YeuCauHopLe() with
        {
            SanBayTrungGian = [new("DAD", 15, null), new("CXR", 15, null), new("HAN", 15, null)],
        };
        Assert.Equal("BR-1.5", (await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => _service.TaoAsync(quaSoTg))).MaQuyDinh);

        var dungNgoaiKhoang = YeuCauHopLe() with { SanBayTrungGian = [new("DAD", 25, null)] };
        Assert.Equal("BR-1.5", (await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => _service.TaoAsync(dungNgoaiKhoang))).MaQuyDinh);
    }

    [Fact]
    public async Task Tao_NgayQuaKhuGiaKhongDuongHoacTongGheBang0_TuChoiBr16()
    {
        var quaKhu = YeuCauHopLe() with { NgayGioKhoiHanh = _dongHo.BayGio };
        Assert.Equal("BR-1.6", (await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => _service.TaoAsync(quaKhu))).MaQuyDinh);

        var giaLe = YeuCauHopLe() with { DonGia = 1000.5m };
        Assert.Equal("BR-1.6", (await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => _service.TaoAsync(giaLe))).MaQuyDinh);

        var khongGhe = YeuCauHopLe() with { HangVe = [new("HV1", 0), new("HV2", 0)] };
        Assert.Equal("BR-1.6", (await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => _service.TaoAsync(khongGhe))).MaQuyDinh);
    }

    [Fact]
    public async Task Tao_NhatKyLoi_RollbackGiaoDich()
    {
        _nhatKy.NemLoi = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.TaoAsync(YeuCauHopLe()));

        Assert.Equal(0, _phien.SoCommit);
        Assert.Equal(1, _phien.SoRollback);
    }

    [Fact]
    public async Task SuaVaXoa_ChuyenChuaGiaoDich_ThanhCong()
    {
        await _service.TaoAsync(YeuCauHopLe("VN201"));

        await _service.SuaAsync("VN201", YeuCauHopLe("VN201") with
        {
            DonGia = 1_800_000m,
            SanBayTrungGian = [],
        });

        var sauSua = await _service.LayChiTietAsync("VN201");
        Assert.Equal(1_800_000m, sauSua.ChuyenBay.DonGia);
        Assert.Empty(sauSua.SanBayTrungGian);
        Assert.Contains(_nhatKy.Dong, d => d.HanhDong == HanhDong.SuaChuyenBay);

        await _service.XoaAsync("VN201");
        await Assert.ThrowsAsync<KhongTimThayException>(() => _service.LayChiTietAsync("VN201"));
        Assert.Contains(_nhatKy.Dong, d => d.HanhDong == HanhDong.XoaChuyenBay);
    }

    [Fact]
    public async Task SuaVaXoa_DaPhatSinhGiaoDich_TuChoiBr17()
    {
        await _service.TaoAsync(YeuCauHopLe("VN201"));
        _kho.ChuyenDaGiaoDich.Add("VN201");

        var loiSua = await Assert.ThrowsAsync<XungDotException>(() => _service.SuaAsync("VN201", YeuCauHopLe("VN201")));
        var loiXoa = await Assert.ThrowsAsync<XungDotException>(() => _service.XoaAsync("VN201"));

        Assert.Equal("BR-1.7", loiSua.MaQuyDinh);
        Assert.Equal("BR-1.7", loiXoa.MaQuyDinh);
    }

    private sealed class KhoChuyenBayGia : IChuyenBayRepository
    {
        public List<SanBayDto> SanBay { get; } = [];
        public List<HangVeDto> HangVe { get; } = [];
        public Dictionary<string, (ChuyenBayDto Cb, List<ChiTietHangVeChuyenBayDto> Hv, List<ChiTietSanBayTrungGianDto> Tg)> Bang { get; } = new(StringComparer.Ordinal);
        public HashSet<string> ChuyenDaGiaoDich { get; } = new(StringComparer.Ordinal);

        public Task<IReadOnlyList<TomTatChuyenBayDto>> DanhSachAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<TomTatChuyenBayDto>>(
                Bang.Values.Where(x => !x.Cb.DaXoa)
                    .Select(x => new TomTatChuyenBayDto(x.Cb, x.Cb.MaSanBayDi, x.Cb.MaSanBayDen,
                        x.Hv.Sum(h => h.SoGhe), 0, 0, !ChuyenDaGiaoDich.Contains(x.Cb.MaChuyenBay)))
                    .ToList());

        public Task<ChiTietChuyenBayDto?> LayChiTietAsync(string maChuyenBay, CancellationToken ct = default)
        {
            if (!Bang.TryGetValue(maChuyenBay, out var item) || item.Cb.DaXoa)
            {
                return Task.FromResult<ChiTietChuyenBayDto?>(null);
            }

            return Task.FromResult<ChiTietChuyenBayDto?>(new ChiTietChuyenBayDto(
                item.Cb, item.Cb.MaSanBayDi, item.Cb.MaSanBayDen, item.Tg, item.Hv,
                !ChuyenDaGiaoDich.Contains(maChuyenBay)));
        }

        public Task<IReadOnlyList<SanBayDto>> LaySanBayHoatDongAsync(bool khoaDoc = false, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<SanBayDto>>(SanBay.Where(s => s.TrangThai).ToList());

        public Task<IReadOnlyList<HangVeDto>> LayHangVeHoatDongAsync(bool khoaDoc = false, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<HangVeDto>>(HangVe.Where(h => h.TrangThai).ToList());

        public Task<bool> TonTaiMaAsync(string maChuyenBay, bool khoa = false, CancellationToken ct = default) =>
            Task.FromResult(Bang.ContainsKey(maChuyenBay));

        public Task<TrangThaiSuaXoaChuyenBay> KhoaVaKiemTraSuaXoaAsync(string maChuyenBay, CancellationToken ct = default)
        {
            if (!Bang.TryGetValue(maChuyenBay, out var item))
            {
                return Task.FromResult(TrangThaiSuaXoaChuyenBay.KhongTonTai);
            }

            if (item.Cb.DaXoa)
            {
                return Task.FromResult(TrangThaiSuaXoaChuyenBay.DaXoa);
            }

            return Task.FromResult(ChuyenDaGiaoDich.Contains(maChuyenBay)
                ? TrangThaiSuaXoaChuyenBay.DaPhatSinhGiaoDich
                : TrangThaiSuaXoaChuyenBay.ChoPhep);
        }

        public Task ThemAsync(
            ChuyenBayDto chuyenBay,
            IReadOnlyList<ChiTietHangVeChuyenBayDto> hangVe,
            IReadOnlyList<ChiTietSanBayTrungGianDto> trungGian,
            CancellationToken ct = default)
        {
            Bang[chuyenBay.MaChuyenBay] = (chuyenBay, hangVe.ToList(), trungGian.ToList());
            return Task.CompletedTask;
        }

        public Task CapNhatAsync(
            ChuyenBayDto chuyenBay,
            IReadOnlyList<ChiTietHangVeChuyenBayDto> hangVe,
            IReadOnlyList<ChiTietSanBayTrungGianDto> trungGian,
            CancellationToken ct = default)
        {
            Bang[chuyenBay.MaChuyenBay] = (chuyenBay, hangVe.ToList(), trungGian.ToList());
            return Task.CompletedTask;
        }

        public Task XoaMemAsync(string maChuyenBay, CancellationToken ct = default)
        {
            var item = Bang[maChuyenBay];
            Bang[maChuyenBay] = (item.Cb with { DaXoa = true }, item.Hv, item.Tg);
            return Task.CompletedTask;
        }
    }
}
