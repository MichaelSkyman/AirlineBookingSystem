using AirlineBooking.BLL.GiaoDich;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Enums;
using AirlineBooking.Common.HeThong;
using AirlineBooking.Common.Loi;
using AirlineBooking.DAL.GiaoDich;

namespace AirlineBooking.Tests.BLL;

public sealed class BanVeServiceTests
{
    private const string MaPhieu = "PD2059122900001";
    private const string MaVe = "VE2059123000001";
    private static readonly DateTime NgayBay = new(2060, 1, 1, 8, 0, 0);
    private static readonly YeuCauGiaoDichDto YeuCau = new("TV401", "HV1", " Nguyễn Ánh ", "012345678", "0123456789");
    private static readonly SucChuaGiaoDich Cap = new(
        new ChuyenBayDto("TV401", "SGN", "HAN", NgayBay, 90, 120_000m, false),
        new HangVeDto("HV1", "Hạng 1", 105m, true), 10, 1);

    private readonly PhienGia _phien = new();
    private readonly NhatKyGia _nhatKy = new();
    private readonly AuthGia _auth = new() { MaNguoiDung = 7, VaiTro = VaiTro.NhanVienBanVe };
    private readonly DongHoGia _dongHo = new() { BayGio = new DateTime(2059, 12, 30, 8, 0, 0) };
    private readonly KhoThamSoGia _thamSo = new();
    private readonly KhoGia _kho;
    private readonly BanVeService _service;

    public BanVeServiceTests()
    {
        _thamSo.GiaTri[TenThamSo.SoNgayHuyPhieuTruocKhoiHanh] = 0;
        _kho = new KhoGia(_phien);
        _service = new BanVeService(_phien, _kho, _kho, _kho, _thamSo, _auth, _dongHo, _nhatKy);
    }

    [Fact]
    public async Task LayHangConGhe_ChiDocKhiDuQuyenVaDungMa()
    {
        _auth.VaiTro = VaiTro.NhanVienDieuHanh;
        await Assert.ThrowsAsync<KhongDuQuyenException>(() => _service.LayHangConGheAsync("TV401"));
        _auth.VaiTro = VaiTro.NhanVienBanVe;
        await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => _service.LayHangConGheAsync("TV!"));
        Assert.Empty(_kho.Luot);
        await Assert.ThrowsAsync<KhongTimThayException>(() => _service.LayHangConGheAsync("TV401"));
        _kho.CacHang = new(Cap.ChuyenBay, [Cap.HangVe]);
        Assert.Equal(Cap.HangVe, Assert.Single(await _service.LayHangConGheAsync("TV401")));
        _dongHo.BayGio = NgayBay;
        await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => _service.LayHangConGheAsync("TV401"));
        Assert.Equal(0, _phien.SoCommit);
        Assert.Empty(_nhatKy.Dong);
    }

    [Fact]
    public async Task XemChuyenHang_HetGheVanHienThi_KhongMoTransactionGhi()
    {
        _kho.SucChua = Cap with { SoGheTrong = 0 };

        var xemTruoc = await _service.XemChuyenHangAsync(YeuCau.MaChuyenBay, YeuCau.MaHangVe);

        Assert.Equal(126_000m, xemTruoc.GiaDuKien);
        Assert.Equal(0L, xemTruoc.SoGheTrong);
        Assert.Equal(NgayBay, xemTruoc.NgayGioKhoiHanh);
        Assert.Equal(new[] { "Đọc cặp" }, _kho.Luot);
        Assert.Equal(0, _phien.SoCommit);
        Assert.Equal(0, _phien.SoRollback);
        Assert.Empty(_nhatKy.Dong);
    }

    [Fact]
    public async Task XemChuyenHang_KhongCoCapTra404_KhongMoTransaction()
    {
        _kho.SucChua = null;
        await Assert.ThrowsAsync<KhongTimThayException>(() => _service.XemChuyenHangAsync(YeuCau.MaChuyenBay, YeuCau.MaHangVe));
        Assert.Equal(new[] { "Đọc cặp" }, _kho.Luot);
        Assert.Equal(0, _phien.SoRollback);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task BanTrucTiep_GiaNgoaiMienDecimal18_TuChoiTruocKhiGhi(bool quaLon)
    {
        _kho.SucChua = Cap with
        {
            ChuyenBay = Cap.ChuyenBay with { DonGia = quaLon ? 999_999_999_999_999_999m : 1m },
            HangVe = Cap.HangVe with { TiLeDonGia = quaLon ? 105m : .01m },
        };

        await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => _service.BanTrucTiepAsync(YeuCau));
        XacNhanTuChoiTruocKhiGhi();
    }

    [Fact]
    public async Task XuatTuPhieu_KhongConPhieuSauDinhVi_Rollback()
    {
        _kho.PhieuConKhiKhoa = false;
        await Assert.ThrowsAsync<KhongTimThayException>(() => _service.XuatTuPhieuAsync(MaPhieu));
        XacNhanTuChoiTruocKhiGhi();
    }

    [Fact]
    public async Task BanTrucTiep_GiaTuChuyenVaHang_LuuActorVaAudit()
    {
        var ve = await _service.BanTrucTiepAsync(YeuCau);

        Assert.Null(ve.MaPhieuDat);
        Assert.Equal(126_000m, ve.GiaTien);
        Assert.Equal(7, ve.MaNguoiDung);
        Assert.Equal("Nguyễn Ánh", ve.HoTenHanhKhach);
        Assert.Equal(YeuCau.CMND, ve.CMND);
        Assert.Equal(YeuCau.DienThoai, ve.DienThoai);
        Assert.Equal(_dongHo.BayGio, ve.NgayBan);
        Assert.Equal(new[] { "Khóa cặp", "Thêm vé" }, _kho.Luot);
        var audit = Assert.Single(_nhatKy.Dong);
        Assert.Equal(HanhDong.BanVe, audit.HanhDong);
        Assert.Equal($"VE {ve.MaVe}", audit.DoiTuong);
        Assert.Equal(1, _phien.SoCommit);
    }

    [Fact]
    public async Task BanTrucTiep_QuyTacLamTronTamThoi()
    {
        _kho.SucChua = Cap with
        {
            ChuyenBay = Cap.ChuyenBay with { DonGia = 1_000m },
            HangVe = Cap.HangVe with { TiLeDonGia = 105.05m },
        };

        Assert.Equal(1_051m, (await _service.BanTrucTiepAsync(YeuCau)).GiaTien);
    }

    [Fact]
    public async Task BanTrucTiep_HanhKhachSai_KhongTruyCapKho()
    {
        var loi = await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() =>
            _service.BanTrucTiepAsync(YeuCau with { CMND = "01234567X" }));

        Assert.Equal(nameof(YeuCau.CMND), loi.TenTruong);
        Assert.Empty(_kho.Luot);
        Assert.Equal(0, _phien.SoRollback);
    }

    [Fact]
    public async Task BanTrucTiep_HangKhongMoTrenChuyen_TuChoi()
    {
        _kho.SucChua = null;
        await Assert.ThrowsAsync<KhongTimThayException>(() => _service.BanTrucTiepAsync(YeuCau));
        XacNhanTuChoiTruocKhiGhi();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task BanTrucTiep_ChuyenHoacHangNgungHoatDong_TuChoi(bool chuyenDaXoa)
    {
        _kho.SucChua = Cap with
        {
            ChuyenBay = Cap.ChuyenBay with { DaXoa = chuyenDaXoa },
            HangVe = Cap.HangVe with { TrangThai = chuyenDaXoa },
        };
        var loi = await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => _service.BanTrucTiepAsync(YeuCau));
        Assert.Equal(chuyenDaXoa ? nameof(YeuCau.MaChuyenBay) : nameof(YeuCau.MaHangVe), loi.TenTruong);
        XacNhanTuChoiTruocKhiGhi();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task BanTrucTiep_DaDenGioKhoiHanh_TuChoi(int giay)
    {
        _dongHo.BayGio = NgayBay.AddSeconds(giay);
        await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => _service.BanTrucTiepAsync(YeuCau));
        XacNhanTuChoiTruocKhiGhi();
    }

    [Theory]
    [InlineData(VaiTro.NhanVienDieuHanh, 7)]
    [InlineData(VaiTro.QuanTriHeThong, 7)]
    [InlineData(VaiTro.NhanVienBanVe, null)]
    public async Task KhongCoQuyen_CaBaThaoTacTuChoiTruocKhiTruyCapKho(string vaiTro, int? maNguoiDung)
    {
        _auth.VaiTro = vaiTro;
        _auth.MaNguoiDung = maNguoiDung;

        await Assert.ThrowsAsync<KhongDuQuyenException>(() => _service.BanTrucTiepAsync(YeuCau));
        await Assert.ThrowsAsync<KhongDuQuyenException>(() => _service.XuatTuPhieuAsync(MaPhieu));
        await Assert.ThrowsAsync<KhongDuQuyenException>(() => _service.LayVeAsync(MaVe));
        Assert.Empty(_kho.Luot);
        Assert.Equal(0, _phien.SoRollback);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task BanTrucTiep_HetGhe_TraXungDot(int soGheTrong)
    {
        _kho.SucChua = Cap with { SoGheTrong = soGheTrong };
        var loi = await Assert.ThrowsAsync<XungDotException>(() => _service.BanTrucTiepAsync(YeuCau));
        Assert.Equal(409, loi.MaHttp);
        Assert.Equal("BR-2.4", loi.MaQuyDinh);
        Assert.Contains("đã hết ghế", loi.Message);
        Assert.Contains("không còn hạng vé khác trống", loi.Message);
        XacNhanTuChoiTruocKhiGhi();
    }

    [Fact]
    public async Task BanTrucTiep_HetGhe_CoHangKhacConGhe_KemGoiY()
    {
        _kho.SucChua = Cap with { SoGheTrong = 0 };
        _kho.HangConGhe = [new("HV2", "Hạng 2", 100m, 5)];

        var loi = await Assert.ThrowsAsync<XungDotException>(() => _service.BanTrucTiepAsync(YeuCau));

        Assert.Equal(409, loi.MaHttp);
        Assert.Equal("BR-2.4", loi.MaQuyDinh);
        Assert.Contains("Hạng 2 (HV2: 5 ghế)", loi.Message);
        XacNhanTuChoiTruocKhiGhi();
    }

    [Fact]
    public async Task GoiYHangConGhe_KiemTraQuyenVaTraDanhSach()
    {
        _kho.HangConGhe = [new("HV2", "Hạng 2", 100m, 3)];
        var kq = await _service.GoiYHangConGheAsync(YeuCau.MaChuyenBay, YeuCau.MaHangVe);
        Assert.Single(kq);
        Assert.Equal("HV2", kq[0].MaHangVe);

        _auth.VaiTro = VaiTro.NhanVienDieuHanh;
        await Assert.ThrowsAsync<KhongDuQuyenException>(() =>
            _service.GoiYHangConGheAsync(YeuCau.MaChuyenBay, YeuCau.MaHangVe));
    }

    [Fact]
    public async Task XuatTuPhieu_DungDuLieuDuoiKhoa_VaXuatDuocKhiHetGheTrong()
    {
        _kho.SucChua = Cap with { SoGheTrong = 0 };
        _kho.DinhVi = _kho.Phieu with { GiaTien = 200_000m, HoTenHanhKhach = "Giá trị đọc trước khi khóa" };

        var ve = await _service.XuatTuPhieuAsync(MaPhieu);

        Assert.Equal(MaPhieu, ve.MaPhieuDat);
        Assert.Equal(_kho.Phieu.GiaTien, ve.GiaTien);
        Assert.Equal(_kho.Phieu.HoTenHanhKhach, ve.HoTenHanhKhach);
        Assert.Equal(_kho.Phieu.CMND, ve.CMND);
        Assert.Equal(_kho.Phieu.DienThoai, ve.DienThoai);
        Assert.Equal(7, ve.MaNguoiDung);
        Assert.Equal(TrangThaiPhieuDat.DaXuatVe, _kho.TrangThaiDich);
        Assert.Equal(new[] { "Định vị phiếu", "Khóa cặp", "Khóa phiếu", "Thêm vé", "Chuyển trạng thái" }, _kho.Luot);
        Assert.Equal(HanhDong.XuatVeTuPhieu, Assert.Single(_nhatKy.Dong).HanhDong);
        Assert.Equal(1, _phien.SoCommit);
    }

    [Theory]
    [InlineData(TrangThaiPhieuDat.DaXuatVe)]
    [InlineData(TrangThaiPhieuDat.DaHuy)]
    public async Task XuatTuPhieu_TrangThaiDaDoiSauDinhVi_TuChoi(TrangThaiPhieuDat trangThai)
    {
        _kho.DinhVi = _kho.Phieu;
        _kho.Phieu = _kho.Phieu with { TrangThai = trangThai };

        await Assert.ThrowsAsync<XungDotException>(() => _service.XuatTuPhieuAsync(MaPhieu));
        XacNhanTuChoiTruocKhiGhi();
    }

    [Fact]
    public async Task XuatTuPhieu_CapDaDoiSauDinhVi_TuChoi()
    {
        _kho.DinhVi = _kho.Phieu;
        _kho.Phieu = _kho.Phieu with { MaHangVe = "HV2" };

        await Assert.ThrowsAsync<XungDotException>(() => _service.XuatTuPhieuAsync(MaPhieu));
        XacNhanTuChoiTruocKhiGhi();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task XuatTuPhieu_TuChoiTuDauNgayHuyTheoQuyTacTamThoi(int soNgayHuy)
    {
        _thamSo.GiaTri[TenThamSo.SoNgayHuyPhieuTruocKhoiHanh] = soNgayHuy;
        _dongHo.BayGio = NgayBay.Date.AddDays(-soNgayHuy);

        await Assert.ThrowsAsync<XungDotException>(() => _service.XuatTuPhieuAsync(MaPhieu));
        XacNhanTuChoiTruocKhiGhi();

        _dongHo.BayGio = _dongHo.BayGio.AddSeconds(-1);
        Assert.Equal(MaPhieu, (await _service.XuatTuPhieuAsync(MaPhieu)).MaPhieuDat);
    }

    [Fact]
    public async Task XuatTuPhieu_QuaMocHetHanKhiDangLuu_Rollback()
    {
        _dongHo.BayGio = NgayBay.Date.AddSeconds(-1);
        _kho.SauKhiThemVe = () => _dongHo.BayGio = NgayBay.Date;

        await Assert.ThrowsAsync<XungDotException>(() => _service.XuatTuPhieuAsync(MaPhieu));
        Assert.Equal(0, _phien.SoCommit);
        Assert.Equal(1, _phien.SoRollback);
    }

    [Fact]
    public async Task XuatTuPhieu_CapNhatCoDieuKienThatBai_Rollback()
    {
        _kho.ChoChuyenTrangThai = false;
        await Assert.ThrowsAsync<XungDotException>(() => _service.XuatTuPhieuAsync(MaPhieu));
        Assert.Contains("Thêm vé", _kho.Luot);
        Assert.Empty(_nhatKy.Dong);
        Assert.Equal(0, _phien.SoCommit);
        Assert.Equal(1, _phien.SoRollback);
    }

    [Fact]
    public async Task LayVe_QuanLyDuocDoc_KhongMoGiaoDichHayGhi()
    {
        _auth.VaiTro = VaiTro.QuanLy;
        _kho.VeDaLuu = new VeDto(MaVe, "TV401", "HV1", null, "Nguyễn Ánh", "012345678", "0123456789",
            150_000m, _dongHo.BayGio, 5);

        Assert.Equal(_kho.VeDaLuu, await _service.LayVeAsync(MaVe));
        Assert.Equal(new[] { "Đọc vé" }, _kho.Luot);
        Assert.Empty(_nhatKy.Dong);
        Assert.Equal(0, _phien.SoCommit);
        Assert.Equal(0, _phien.SoRollback);
    }

    private void XacNhanTuChoiTruocKhiGhi()
    {
        Assert.DoesNotContain("Thêm vé", _kho.Luot);
        Assert.Empty(_nhatKy.Dong);
        Assert.Equal(0, _phien.SoCommit);
        Assert.Equal(1, _phien.SoRollback);
    }

    private sealed class KhoGia(PhienGia phien) : ISucChuaRepository, IVeRepository, IPhieuDatChoRepository
    {
        public Task<IReadOnlyList<PhieuDatChoDto>> TimTheoHanhKhachAsync(string? cmnd, string? dienThoai, CancellationToken ct) =>
            throw new NotSupportedException();

        public SucChuaGiaoDich? SucChua { get; set; } = Cap;
        public IReadOnlyList<HangVeConGheDto> HangConGhe { get; set; } = [];
        public PhieuDatChoDto Phieu { get; set; } = new(MaPhieu, "TV401", "HV1", "Khách đặt trước", "012345678901", "0987654321",
            123_456m, NgayBay.AddDays(-3), TrangThaiPhieuDat.DangCho, 5);
        public PhieuDatChoDto? DinhVi { get; set; }
        public VeDto? VeDaLuu { get; set; }
        public Action? SauKhiThemVe { get; set; }
        public TrangThaiPhieuDat? TrangThaiDich { get; private set; }
        public bool ChoChuyenTrangThai { get; set; } = true;
        public bool PhieuConKhiKhoa { get; set; } = true;
        public List<string> Luot { get; } = [];

        public ChuyenVaHangConGhe? CacHang { get; set; }

        public Task<ChuyenVaHangConGhe?> DocHangConGheAsync(string maChuyenBay, CancellationToken ct) =>
            ThaoTac("Đọc hạng", CacHang, coKhoa: false);

        public Task<SucChuaGiaoDich?> DocAsync(string maChuyenBay, string maHangVe, CancellationToken ct) =>
            ThaoTac("Đọc cặp", SucChua, coKhoa: false);

        public Task<SucChuaGiaoDich?> KhoaVaDocAsync(string maChuyenBay, string maHangVe, CancellationToken ct) =>
            ThaoTac("Khóa cặp", SucChua, coKhoa: true);

        public Task<IReadOnlyList<HangVeConGheDto>> DocHangConGheAsync(
            string maChuyenBay, string maHangVeBoQua, CancellationToken ct)
        {
            return ThaoTac("Đọc hạng còn ghế", HangConGhe, coKhoa: false);
        }

        public Task<string?> MaVeTheoPhieuAsync(string maPhieuDat, CancellationToken ct = default) => throw new NotSupportedException();
        Task<VeDto?> IVeRepository.LayAsync(string maVe, CancellationToken ct) => ThaoTac("Đọc vé", VeDaLuu, coKhoa: false);

        Task<PhieuDatChoDto?> IPhieuDatChoRepository.LayAsync(string maPhieuDat, CancellationToken ct) =>
            ThaoTac<PhieuDatChoDto?>("Định vị phiếu", DinhVi ?? Phieu, coKhoa: false);

        public Task<PhieuDatChoDto?> LayDeSuaAsync(string maPhieuDat, CancellationToken ct) =>
            ThaoTac<PhieuDatChoDto?>("Khóa phiếu", PhieuConKhiKhoa ? Phieu : null, coKhoa: true);

        public Task<VeDto> ThemAsync(DuLieuChungTu duLieu, string? maPhieuDat, DateTime thoiDiemUtc7, CancellationToken ct)
        {
            SauKhiThemVe?.Invoke();
            var ve = new VeDto(MaVe, duLieu.MaChuyenBay, duLieu.MaHangVe, maPhieuDat, duLieu.HanhKhach.HoTenHanhKhach,
                duLieu.HanhKhach.CMND, duLieu.HanhKhach.DienThoai, duLieu.GiaTien, thoiDiemUtc7, duLieu.MaNguoiDung);
            return ThaoTac("Thêm vé", ve, coKhoa: true);
        }

        Task<PhieuDatChoDto> IPhieuDatChoRepository.ThemAsync(DuLieuChungTu duLieu, DateTime thoiDiemUtc7, CancellationToken ct) =>
            throw new NotSupportedException();

        public Task<bool> ChuyenTuDangChoAsync(string maPhieuDat, TrangThaiPhieuDat trangThaiMoi, CancellationToken ct)
        {
            TrangThaiDich = trangThaiMoi;
            return ThaoTac("Chuyển trạng thái", ChoChuyenTrangThai, coKhoa: true);
        }

        private Task<T> ThaoTac<T>(string ten, T ketQua, bool coKhoa)
        {
            Assert.Equal(coKhoa, phien.InTransaction);
            Luot.Add(ten);
            return Task.FromResult(ketQua);
        }
    }
}
