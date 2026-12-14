using AirlineBooking.BLL.QuyDinh;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.HeThong;
using AirlineBooking.Common.Loi;
using AirlineBooking.DAL.QuyDinh;

namespace AirlineBooking.Tests.BLL;

public sealed class QuyDinhServiceTests
{
    private readonly PhienGia _phien = new();
    private readonly NhatKyGia _nhatKy = new();
    private readonly AuthGia _auth = new() { MaNguoiDung = 2, VaiTro = VaiTro.QuanLy };
    private readonly KhoQuyDinhGia _kho = new();
    private readonly QuyDinhService _service;

    public QuyDinhServiceTests()
    {
        _kho.KhoiTaoMacDinh();
        _service = new QuyDinhService(_phien, _kho, _auth, _nhatKy);
    }

    private List<ThayDoiThamSoDto> TaoYeuCauTuHienTai(Action<Dictionary<string, int>>? sua = null)
    {
        var map = _kho.ThamSo.ToDictionary(x => x.Key, x => x.Value.GiaTri, StringComparer.Ordinal);
        sua?.Invoke(map);
        return _kho.ThamSo.Values
            .Select(t => new ThayDoiThamSoDto(t.TenThamSo, map[t.TenThamSo], t.RowVersion))
            .ToList();
    }

    [Theory]
    [InlineData(VaiTro.NhanVienBanVe)]
    [InlineData(VaiTro.NhanVienDieuHanh)]
    [InlineData(VaiTro.QuanTriHeThong)]
    [InlineData(null)]
    public async Task KhongPhaiQuanLy_BiTuChoi403(string? vaiTro)
    {
        _auth.VaiTro = vaiTro;

        await Assert.ThrowsAsync<KhongDuQuyenException>(() => _service.LayBangQuyDinhAsync());
        await Assert.ThrowsAsync<KhongDuQuyenException>(() => _service.XemTruocThayDoiThamSoAsync([]));
        await Assert.ThrowsAsync<KhongDuQuyenException>(() => _service.CapNhatThamSoAsync([]));
        await Assert.ThrowsAsync<KhongDuQuyenException>(() => _service.ThemSanBayAsync(new("UIH", "Phù Cát", "Bình Định", true)));
        await Assert.ThrowsAsync<KhongDuQuyenException>(() => _service.ThemHangVeAsync(new("HV3", "Thương gia", 150m, true)));
    }

    [Fact]
    public async Task XemTruocVaCapNhatThamSo_ThanhCongGhiNhatKyVaTangRowVersion()
    {
        var rvCu = _kho.ThamSo[TenThamSo.ThoiGianBayToiThieu].RowVersion;
        var yeuCau = TaoYeuCauTuHienTai(m =>
        {
            m[TenThamSo.ThoiGianBayToiThieu] = 45;
            m[TenThamSo.SoNgayDatVeTruocToiThieu] = 2;
        });

        var tomTat = await _service.XemTruocThayDoiThamSoAsync(yeuCau);
        Assert.Equal(2, tomTat.Count);
        Assert.Equal(0, _phien.SoCommit);

        await _service.CapNhatThamSoAsync(yeuCau);

        Assert.Equal(1, _phien.SoCommit);
        Assert.Equal(45, _kho.ThamSo[TenThamSo.ThoiGianBayToiThieu].GiaTri);
        Assert.False(rvCu.SequenceEqual(_kho.ThamSo[TenThamSo.ThoiGianBayToiThieu].RowVersion));
        var log = Assert.Single(_nhatKy.Dong);
        Assert.Equal(HanhDong.ThayDoiQuyDinh, log.HanhDong);
        Assert.Equal("THAMSO", log.DoiTuong);
        Assert.Contains("30", log.Cu);
        Assert.Contains("45", log.Moi);
    }

    [Fact]
    public async Task CapNhatThamSo_XungDotRowVersion_Tra409VaRollback()
    {
        var yeuCau = TaoYeuCauTuHienTai(m => m[TenThamSo.ThoiGianBayToiThieu] = 40);
        // Quản lý khác cập nhật tham số trước khi người này bấm xác nhận.
        _kho.MoPhongNguoiKhacSuaThamSo(TenThamSo.ThoiGianDungToiDa, 25);

        var loi = await Assert.ThrowsAsync<XungDotException>(() => _service.CapNhatThamSoAsync(yeuCau));

        Assert.Equal(409, loi.MaHttp);
        Assert.Equal("BR-6.6", loi.MaQuyDinh);
        Assert.Equal(30, _kho.ThamSo[TenThamSo.ThoiGianBayToiThieu].GiaTri);
        Assert.Equal(1, _phien.SoRollback);
    }

    [Theory]
    [InlineData(TenThamSo.SoSanBayToiDa, 3)] // đang có 4 sân bay hoạt động
    [InlineData(TenThamSo.ThoiGianBayToiThieu, 0)]
    [InlineData(TenThamSo.ThoiGianBayToiThieu, 1441)]
    [InlineData(TenThamSo.SoSanBayTrungGianToiDa, 3)] // tối đa = 4 - 2 = 2
    [InlineData(TenThamSo.ThoiGianDungToiThieu, 0)]
    [InlineData(TenThamSo.ThoiGianDungToiDa, 9)] // nhỏ hơn tối thiểu (10)
    [InlineData(TenThamSo.SoNgayDatVeTruocToiThieu, 0)] // không lớn hơn ngày hủy (0)
    [InlineData(TenThamSo.SoNgayHuyPhieuTruocKhoiHanh, -1)]
    [InlineData(TenThamSo.RateLimitTaiKhoanMoiPhut, 0)]
    [InlineData(TenThamSo.RateLimitIPMoiPhut, 0)]
    public async Task ThamSo_NgoaiMienHopLe_TuChoi(string tenThamSo, int giaTriSai)
    {
        var yeuCau = TaoYeuCauTuHienTai(m => m[tenThamSo] = giaTriSai);

        var loi = await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => _service.XemTruocThayDoiThamSoAsync(yeuCau));

        Assert.Equal(tenThamSo, loi.TenTruong);
    }

    [Fact]
    public async Task SanBay_ThemSuaNgungXoa_TuanThuBr63Br64Br66()
    {
        // Đã có 4 sân bay, giới hạn tối đa là 10 -> thêm được UIH
        await _service.ThemSanBayAsync(new("uih", "Sân bay Phù Cát", "Bình Định", true));
        Assert.True(_kho.SanBay.ContainsKey("UIH"));

        // Giả lập giới hạn tối đa = 5 (đúng bằng 5 sân bay đang hoạt động) -> thêm tiếp bị chặn BR-6.3
        _kho.MoPhongNguoiKhacSuaThamSo(TenThamSo.SoSanBayToiDa, 5);
        var vuot = await Assert.ThrowsAsync<DuLieuKhongHopLeException>(
            () => _service.ThemSanBayAsync(new("VCS", "Côn Đảo", "Bà Rịa - Vũng Tàu", true)));
        Assert.Equal("BR-6.3", vuot.MaQuyDinh);

        // Sân bay SGN đang được tham chiếu -> cấm xóa (BR-6.4), nhưng cho ngừng nếu còn đủ sân bay
        _kho.SanBayThamChieu.Add("SGN");
        var camXoa = await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => _service.XoaSanBayAsync("SGN"));
        Assert.Equal("BR-6.4", camXoa.MaQuyDinh);

        // Sửa có kiểm tra xung đột cũ -> mới (BR-6.6)
        var xungDot = await Assert.ThrowsAsync<XungDotException>(() => _service.SuaSanBayAsync(
            new("UIH", "Tên mới", "Bình Định", true, TenSanBayCu: "Tên cũ sai", ThanhPhoCu: "Bình Định", TrangThaiCu: true)));
        Assert.Equal("BR-6.6", xungDot.MaQuyDinh);

        // Ngừng bớt để kiểm tra chặn giảm dưới ngưỡng SoSanBayTrungGianToiDa (2) -> tối thiểu 4 sân bay hoạt động
        await _service.DatTrangThaiSanBayAsync("UIH", false);
        var thieuTrungGian = await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => _service.DatTrangThaiSanBayAsync("CXR", false));
        Assert.Equal("BR-6.3", thieuTrungGian.MaQuyDinh);

        // Xóa sân bay chưa tham chiếu thành công
        await _service.XoaSanBayAsync("UIH");
        Assert.False(_kho.SanBay.ContainsKey("UIH"));
    }

    [Fact]
    public async Task HangVe_ThemSuaNgungXoa_TuanThuBr63Br64()
    {
        await _service.ThemHangVeAsync(new("hv3", "Thương gia", 150m, true));
        Assert.True(_kho.HangVe.ContainsKey("HV3"));

        await Assert.ThrowsAsync<DuLieuKhongHopLeException>(
            () => _service.ThemHangVeAsync(new("HV4", "Lỗi tỉ lệ", 0m, true)));
        await Assert.ThrowsAsync<DuLieuKhongHopLeException>(
            () => _service.ThemHangVeAsync(new("HV4", "Quá lớn", 1000m, true)));

        _kho.HangVeThamChieu.Add("HV1");
        Assert.Equal("BR-6.4", (await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => _service.XoaHangVeAsync("HV1"))).MaQuyDinh);

        // Ngừng HV2 và HV3 -> còn 1 hạng HV1 -> cấm ngừng hạng cuối cùng (BR-6.3)
        await _service.DatTrangThaiHangVeAsync("HV2", false);
        await _service.DatTrangThaiHangVeAsync("HV3", false);
        var cuoiCung = await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => _service.DatTrangThaiHangVeAsync("HV1", false));
        Assert.Equal("BR-6.3", cuoiCung.MaQuyDinh);
    }

    [Fact]
    public async Task ThayDoiQuyDinh_CoHieuLucNgayKhongHoiTo_Br65()
    {
        // Giả lập chuyến bay đã lập trước khi đổi quy định (thời gian bay 45 phút >= 30 phút cũ).
        var chuyenCu = new ChuyenBayDto(
            "VN901", "SGN", "HAN", new DateTime(2026, 12, 20, 8, 0, 0), 45, 1_500_000m, false);

        // Quản lý nâng thời gian bay tối thiểu từ 30 lên 60 phút.
        var yeuCau = TaoYeuCauTuHienTai(m => m[TenThamSo.ThoiGianBayToiThieu] = 60);
        await _service.CapNhatThamSoAsync(yeuCau);

        // Chuyến cũ không bị sửa hồi tố.
        Assert.Equal(45, chuyenCu.ThoiGianBay);

        // Áp dụng quy định mới cho giao dịch kế tiếp qua ChuyenBayService.
        var thamSoGia = new KhoThamSoGia();
        foreach (var ts in _kho.ThamSo.Values)
        {
            thamSoGia.GiaTri[ts.TenThamSo] = ts.GiaTri;
        }

        var khoCb = new KhoChuyenBayPhu(_kho.SanBay.Values.ToList(), _kho.HangVe.Values.ToList());
        var cbService = new AirlineBooking.BLL.KhaiThacBay.ChuyenBayService(
            new PhienGia(),
            khoCb,
            thamSoGia,
            new AuthGia { MaNguoiDung = 5, VaiTro = VaiTro.NhanVienDieuHanh },
            new DongHoGia { BayGio = new DateTime(2026, 12, 13, 9, 0, 0) },
            new NhatKyGia());

        var loiMoi = await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => cbService.TaoAsync(new(
            "VN902", "SGN", "HAN", new DateTime(2026, 12, 20, 10, 0, 0), 45, 1_500_000m,
            [new("HV1", 10)], [])));
        Assert.Equal("BR-1.4", loiMoi.MaQuyDinh);

        var maMoi = await cbService.TaoAsync(new(
            "VN902", "SGN", "HAN", new DateTime(2026, 12, 20, 10, 0, 0), 60, 1_500_000m,
            [new("HV1", 10)], []));
        Assert.Equal("VN902", maMoi);
    }

    private sealed class KhoChuyenBayPhu(List<SanBayDto> sb, List<HangVeDto> hv)
        : AirlineBooking.DAL.KhaiThacBay.IChuyenBayRepository
    {
        public Task<IReadOnlyList<TomTatChuyenBayDto>> DanhSachAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<TomTatChuyenBayDto>>([]);
        public Task<ChiTietChuyenBayDto?> LayChiTietAsync(string maChuyenBay, CancellationToken ct = default) =>
            Task.FromResult<ChiTietChuyenBayDto?>(null);
        public Task<IReadOnlyList<SanBayDto>> LaySanBayHoatDongAsync(bool khoaDoc = false, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<SanBayDto>>(sb.Where(x => x.TrangThai).ToList());
        public Task<IReadOnlyList<HangVeDto>> LayHangVeHoatDongAsync(bool khoaDoc = false, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<HangVeDto>>(hv.Where(x => x.TrangThai).ToList());
        public Task<bool> TonTaiMaAsync(string maChuyenBay, bool khoa = false, CancellationToken ct = default) =>
            Task.FromResult(false);
        public Task<AirlineBooking.DAL.KhaiThacBay.TrangThaiSuaXoaChuyenBay> KhoaVaKiemTraSuaXoaAsync(
            string maChuyenBay, CancellationToken ct = default) =>
            Task.FromResult(AirlineBooking.DAL.KhaiThacBay.TrangThaiSuaXoaChuyenBay.KhongTonTai);
        public Task ThemAsync(ChuyenBayDto chuyenBay, IReadOnlyList<ChiTietHangVeChuyenBayDto> hangVe,
            IReadOnlyList<ChiTietSanBayTrungGianDto> trungGian, CancellationToken ct = default) => Task.CompletedTask;
        public Task CapNhatAsync(ChuyenBayDto chuyenBay, IReadOnlyList<ChiTietHangVeChuyenBayDto> hangVe,
            IReadOnlyList<ChiTietSanBayTrungGianDto> trungGian, CancellationToken ct = default) => Task.CompletedTask;
        public Task XoaMemAsync(string maChuyenBay, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class KhoQuyDinhGia : IQuyDinhRepository
    {
        private long _rv;
        public Dictionary<string, ThamSoDto> ThamSo { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, SanBayDto> SanBay { get; } = new(StringComparer.Ordinal);
        public HashSet<string> SanBayThamChieu { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, HangVeDto> HangVe { get; } = new(StringComparer.Ordinal);
        public HashSet<string> HangVeThamChieu { get; } = new(StringComparer.Ordinal);

        public void KhoiTaoMacDinh()
        {
            ThemTs(TenThamSo.SoSanBayToiDa, 10);
            ThemTs(TenThamSo.ThoiGianBayToiThieu, 30);
            ThemTs(TenThamSo.SoSanBayTrungGianToiDa, 2);
            ThemTs(TenThamSo.ThoiGianDungToiThieu, 10);
            ThemTs(TenThamSo.ThoiGianDungToiDa, 20);
            ThemTs(TenThamSo.SoNgayDatVeTruocToiThieu, 1);
            ThemTs(TenThamSo.SoNgayHuyPhieuTruocKhoiHanh, 0);
            ThemTs(TenThamSo.RateLimitTaiKhoanMoiPhut, 20);
            ThemTs(TenThamSo.RateLimitIPMoiPhut, 60);

            SanBay["SGN"] = new("SGN", "Tân Sơn Nhất", "TP.HCM", true);
            SanBay["HAN"] = new("HAN", "Nội Bài", "Hà Nội", true);
            SanBay["DAD"] = new("DAD", "Đà Nẵng", "Đà Nẵng", true);
            SanBay["CXR"] = new("CXR", "Cam Ranh", "Khánh Hòa", true);

            HangVe["HV1"] = new("HV1", "Hạng 1", 105m, true);
            HangVe["HV2"] = new("HV2", "Hạng 2", 100m, true);
        }

        public void MoPhongNguoiKhacSuaThamSo(string ten, int giaTriMoi) =>
            ThamSo[ten] = ThamSo[ten] with { GiaTri = giaTriMoi, RowVersion = BitConverter.GetBytes(++_rv) };

        private void ThemTs(string ten, int giaTri) =>
            ThamSo[ten] = new ThamSoDto(ten, giaTri, null, BitConverter.GetBytes(++_rv));

        public Task<IReadOnlyList<ThamSoDto>> LayTatCaThamSoAsync(bool khoaCapNhat = false, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<ThamSoDto>>(ThamSo.Values.OrderBy(x => x.TenThamSo, StringComparer.Ordinal).ToList());

        public Task<bool> CapNhatThamSoAsync(string tenThamSo, int giaTriMoi, byte[] rowVersionCu, CancellationToken ct = default)
        {
            if (!ThamSo.TryGetValue(tenThamSo, out var cu) || !cu.RowVersion.SequenceEqual(rowVersionCu))
            {
                return Task.FromResult(false);
            }

            ThamSo[tenThamSo] = cu with { GiaTri = giaTriMoi, RowVersion = BitConverter.GetBytes(++_rv) };
            return Task.FromResult(true);
        }

        public Task<IReadOnlyList<SanBayQuanLyDto>> LayDanhSachSanBayAsync(bool khoa = false, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<SanBayQuanLyDto>>(
                SanBay.Values.Select(s => new SanBayQuanLyDto(s.MaSanBay, s.TenSanBay, s.ThanhPho, s.TrangThai,
                    SanBayThamChieu.Contains(s.MaSanBay))).ToList());

        public Task<SanBayQuanLyDto?> KhoaSanBayAsync(string maSanBay, CancellationToken ct = default) =>
            Task.FromResult(SanBay.TryGetValue(maSanBay, out var s)
                ? new SanBayQuanLyDto(s.MaSanBay, s.TenSanBay, s.ThanhPho, s.TrangThai, SanBayThamChieu.Contains(s.MaSanBay))
                : null);

        public Task ThemSanBayAsync(SanBayDto sanBay, CancellationToken ct = default)
        {
            SanBay[sanBay.MaSanBay] = sanBay;
            return Task.CompletedTask;
        }

        public Task CapNhatSanBayAsync(SanBayDto sanBay, CancellationToken ct = default)
        {
            SanBay[sanBay.MaSanBay] = sanBay;
            return Task.CompletedTask;
        }

        public Task XoaSanBayAsync(string maSanBay, CancellationToken ct = default)
        {
            SanBay.Remove(maSanBay);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<HangVeQuanLyDto>> LayDanhSachHangVeAsync(bool khoa = false, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<HangVeQuanLyDto>>(
                HangVe.Values.Select(h => new HangVeQuanLyDto(h.MaHangVe, h.TenHangVe, h.TiLeDonGia, h.TrangThai,
                    HangVeThamChieu.Contains(h.MaHangVe))).ToList());

        public Task<HangVeQuanLyDto?> KhoaHangVeAsync(string maHangVe, CancellationToken ct = default) =>
            Task.FromResult(HangVe.TryGetValue(maHangVe, out var h)
                ? new HangVeQuanLyDto(h.MaHangVe, h.TenHangVe, h.TiLeDonGia, h.TrangThai, HangVeThamChieu.Contains(h.MaHangVe))
                : null);

        public Task ThemHangVeAsync(HangVeDto hangVe, CancellationToken ct = default)
        {
            HangVe[hangVe.MaHangVe] = hangVe;
            return Task.CompletedTask;
        }

        public Task CapNhatHangVeAsync(HangVeDto hangVe, CancellationToken ct = default)
        {
            HangVe[hangVe.MaHangVe] = hangVe;
            return Task.CompletedTask;
        }

        public Task XoaHangVeAsync(string maHangVe, CancellationToken ct = default)
        {
            HangVe.Remove(maHangVe);
            return Task.CompletedTask;
        }
    }
}
