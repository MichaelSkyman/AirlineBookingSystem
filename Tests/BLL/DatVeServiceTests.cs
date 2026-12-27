using AirlineBooking.BLL.GiaoDich;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Enums;
using AirlineBooking.Common.HeThong;
using AirlineBooking.Common.Loi;
using AirlineBooking.Common.ThoiGian;
using AirlineBooking.DAL.GiaoDich;

namespace AirlineBooking.Tests.BLL;

public sealed class DatVeServiceTests
{
    private const string MaPhieu = "PD2059123000001";
    private static readonly DateTime NgayBay = new(2060, 1, 1, 8, 0, 0);
    private static readonly YeuCauGiaoDichDto YeuCau = new("TV401", "HV1", " Nguyễn Ánh ", "012345678", "0123456789");
    private static readonly SucChuaGiaoDich Cap = new(
        new ChuyenBayDto("TV401", "SGN", "HAN", NgayBay, 90, 120_000m, false),
        new HangVeDto("HV1", "Hạng 1", 105m, true), 10, 1);

    private readonly PhienGia _phien = new();
    private readonly NhatKyGia _nhatKy = new();
    private readonly AuthGia _auth = new() { MaNguoiDung = 7, VaiTro = VaiTro.NhanVienBanVe };
    private readonly DongHoGia _dongHo = new() { BayGio = NgayBay.AddDays(-2) };
    private readonly KhoThamSoGia _thamSo = new();
    private readonly KhoGia _kho;
    private readonly DatVeService _service;

    public DatVeServiceTests()
    {
        _thamSo.GiaTri[TenThamSo.SoNgayDatVeTruocToiThieu] = 1;
        _thamSo.GiaTri[TenThamSo.SoNgayHuyPhieuTruocKhoiHanh] = 0;
        _kho = new KhoGia(_phien);
        _service = TaoService(_dongHo);
    }

    [Fact]
    public async Task TaoPhieu_HopLe_LuuGiaGiuChoActorVaAudit()
    {
        var phieu = await _service.TaoPhieuAsync(YeuCau);

        Assert.Equal(TrangThaiPhieuDat.DangCho, phieu.TrangThai);
        Assert.Equal(126_000m, phieu.GiaTien);
        Assert.Equal(7, phieu.MaNguoiDung);
        Assert.Equal(_dongHo.BayGio, phieu.NgayDat);
        Assert.Equal("Nguyễn Ánh", phieu.HoTenHanhKhach);
        Assert.Equal(YeuCau.CMND, phieu.CMND);
        Assert.Equal(YeuCau.DienThoai, phieu.DienThoai);
        Assert.Equal(new[] { "Khóa cặp", "Thêm phiếu" }, _kho.Luot);
        var audit = Assert.Single(_nhatKy.Dong);
        Assert.Equal(HanhDong.DatVe, audit.HanhDong);
        Assert.Equal($"PHIEUDATCHO {phieu.MaPhieuDat}", audit.DoiTuong);
        Assert.Equal(1, _phien.SoCommit);
    }

    [Fact]
    public async Task TaoPhieu_HanhKhachSai_KhongKhoaHayGhi()
    {
        var loi = await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() =>
            _service.TaoPhieuAsync(YeuCau with { DienThoai = "12345" }));

        Assert.Equal(nameof(YeuCau.DienThoai), loi.TenTruong);
        Assert.Empty(_kho.Luot);
        Assert.Empty(_nhatKy.Dong);
    }

    [Theory]
    [InlineData(VaiTro.NhanVienDieuHanh, 7)]
    [InlineData(VaiTro.QuanTriHeThong, 7)]
    [InlineData(VaiTro.NhanVienBanVe, null)]
    public async Task KhongCoQuyen_CaBaThaoTacTuChoiTruocKhiTruyCapKho(string vaiTro, int? maNguoiDung)
    {
        _auth.VaiTro = vaiTro;
        _auth.MaNguoiDung = maNguoiDung;
        await Assert.ThrowsAsync<KhongDuQuyenException>(() => _service.TaoPhieuAsync(YeuCau));
        await Assert.ThrowsAsync<KhongDuQuyenException>(() => _service.HuyPhieuAsync(MaPhieu));
        await Assert.ThrowsAsync<KhongDuQuyenException>(() => _service.LayPhieuAsync(MaPhieu));
        Assert.Empty(_kho.Luot);
    }

    [Fact]
    public async Task TaoPhieu_KhongCoCapChuyenHang_TuChoi()
    {
        _kho.SucChua = null;
        await Assert.ThrowsAsync<KhongTimThayException>(() => _service.TaoPhieuAsync(YeuCau));
        XacNhanTuChoiTruocKhiGhi();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TaoPhieu_ChuyenHoacHangNgung_TuChoi(bool chuyenDaXoa)
    {
        _kho.SucChua = Cap with
        {
            ChuyenBay = Cap.ChuyenBay with { DaXoa = chuyenDaXoa },
            HangVe = Cap.HangVe with { TrangThai = chuyenDaXoa },
        };
        await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => _service.TaoPhieuAsync(YeuCau));
        XacNhanTuChoiTruocKhiGhi();
    }

    [Fact]
    public async Task TaoPhieu_DaDenGioKhoiHanh_TuChoi()
    {
        _dongHo.BayGio = NgayBay;
        var loi = await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => _service.TaoPhieuAsync(YeuCau));
        Assert.Contains("khởi hành", loi.Message);
        XacNhanTuChoiTruocKhiGhi();
    }

    [Theory]
    [InlineData(1, 0, -1, true)]
    [InlineData(1, 0, 0, false)]
    [InlineData(2, 1, -2, true)]
    [InlineData(2, 1, -1, false)]
    public async Task TaoPhieu_BienNgayLichTheoQuyTacTamThoi(int toiThieu, int ngayHuy, int ngayTuongDoi, bool duocDat)
    {
        _thamSo.GiaTri[TenThamSo.SoNgayDatVeTruocToiThieu] = toiThieu;
        _thamSo.GiaTri[TenThamSo.SoNgayHuyPhieuTruocKhoiHanh] = ngayHuy;
        _dongHo.BayGio = NgayBay.Date.AddDays(ngayTuongDoi);

        if (duocDat)
        {
            Assert.Equal(MaPhieu, (await _service.TaoPhieuAsync(YeuCau)).MaPhieuDat);
        }
        else
        {
            var loi = await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => _service.TaoPhieuAsync(YeuCau));
            Assert.Contains("thời hạn", loi.Message);
            XacNhanTuChoiTruocKhiGhi();
        }
    }

    [Theory]
    [InlineData(null, 0)]
    [InlineData(1, null)]
    [InlineData(1, 1)]
    [InlineData(1, -1)]
    public async Task TaoPhieu_Qd3ThieuHoacLech_TuChoi(int? ngayDat, int? ngayHuy)
    {
        _thamSo.GiaTri.Remove(TenThamSo.SoNgayDatVeTruocToiThieu);
        _thamSo.GiaTri.Remove(TenThamSo.SoNgayHuyPhieuTruocKhoiHanh);
        if (ngayDat.HasValue)
        {
            _thamSo.GiaTri[TenThamSo.SoNgayDatVeTruocToiThieu] = ngayDat.Value;
        }
        if (ngayHuy.HasValue)
        {
            _thamSo.GiaTri[TenThamSo.SoNgayHuyPhieuTruocKhoiHanh] = ngayHuy.Value;
        }

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.TaoPhieuAsync(YeuCau));
        XacNhanTuChoiTruocKhiGhi();
    }

    [Fact]
    public async Task TaoPhieu_QuaNuaDemUtc7TrongLucLuu_Rollback()
    {
        var thoiGian = new ThoiGianGia { Utc = new DateTimeOffset(2059, 12, 31, 16, 59, 59, TimeSpan.Zero) };
        var service = TaoService(new DongHoVietNam(thoiGian));
        _kho.SauThem = () => thoiGian.Troi(TimeSpan.FromSeconds(1));

        await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => service.TaoPhieuAsync(YeuCau));
        Assert.Contains("Thêm phiếu", _kho.Luot);
        Assert.Equal(0, _phien.SoCommit);
        Assert.Equal(1, _phien.SoRollback);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task TaoPhieu_HetGhe_Tra409(int soGheTrong)
    {
        _kho.SucChua = Cap with { SoGheTrong = soGheTrong };
        var loi = await Assert.ThrowsAsync<XungDotException>(() => _service.TaoPhieuAsync(YeuCau));
        Assert.Equal(409, loi.MaHttp);
        XacNhanTuChoiTruocKhiGhi();
    }

    [Fact]
    public async Task HuyPhieu_ChiCanDangCho_DoiSangDaHuyVaGhiAudit()
    {
        _dongHo.BayGio = NgayBay.AddDays(1);
        _kho.SucChua = Cap with { ChuyenBay = Cap.ChuyenBay with { DaXoa = true } };
        await _service.HuyPhieuAsync(MaPhieu);

        Assert.Equal(TrangThaiPhieuDat.DaHuy, _kho.TrangThaiDich);
        Assert.Equal(new[] { "Đọc phiếu", "Khóa cặp", "Khóa phiếu", "Chuyển trạng thái" }, _kho.Luot);
        Assert.Equal(HanhDong.HuyPhieu, Assert.Single(_nhatKy.Dong).HanhDong);
        Assert.Equal(1, _phien.SoCommit);
    }

    [Theory]
    [InlineData(TrangThaiPhieuDat.DaXuatVe)]
    [InlineData(TrangThaiPhieuDat.DaHuy)]
    public async Task HuyPhieu_TrangThaiKetThuc_KhongDoiHayGhiAudit(TrangThaiPhieuDat trangThai)
    {
        _kho.Phieu = _kho.Phieu with { TrangThai = trangThai };
        await Assert.ThrowsAsync<XungDotException>(() => _service.HuyPhieuAsync(MaPhieu));
        XacNhanTuChoiTruocKhiGhi();
    }

    [Fact]
    public async Task HuyPhieu_ConditionalUpdateKhongDoiDong_Rollback()
    {
        _kho.ChoChuyenTrangThai = false;
        await Assert.ThrowsAsync<XungDotException>(() => _service.HuyPhieuAsync(MaPhieu));
        Assert.Contains("Chuyển trạng thái", _kho.Luot);
        Assert.Empty(_nhatKy.Dong);
        Assert.Equal(0, _phien.SoCommit);
        Assert.Equal(1, _phien.SoRollback);
    }

    [Fact]
    public async Task HuyPhieu_LoiAudit_Rollback()
    {
        _nhatKy.NemLoi = true;
        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.HuyPhieuAsync(MaPhieu));
        Assert.Contains("Chuyển trạng thái", _kho.Luot);
        Assert.Equal(0, _phien.SoCommit);
        Assert.Equal(1, _phien.SoRollback);
    }

    [Fact]
    public async Task LayPhieu_QuanLyDoc_KhongMoTransactionHayGhiAudit()
    {
        _auth.VaiTro = VaiTro.QuanLy;
        Assert.Equal(_kho.Phieu, await _service.LayPhieuAsync(MaPhieu));
        Assert.Equal(new[] { "Đọc phiếu" }, _kho.Luot);
        Assert.Empty(_nhatKy.Dong);
        Assert.Equal(0, _phien.SoCommit);
        Assert.Equal(0, _phien.SoRollback);
    }

    private DatVeService TaoService(IDongHo dongHo) => new(_phien, _kho, _kho, _thamSo, _auth, dongHo, _nhatKy);

    private void XacNhanTuChoiTruocKhiGhi()
    {
        Assert.DoesNotContain("Thêm phiếu", _kho.Luot);
        Assert.DoesNotContain("Chuyển trạng thái", _kho.Luot);
        Assert.Empty(_nhatKy.Dong);
        Assert.Equal(0, _phien.SoCommit);
        Assert.Equal(1, _phien.SoRollback);
    }

    private sealed class KhoGia(PhienGia phien) : ISucChuaRepository, IPhieuDatChoRepository
    {
        public Task<IReadOnlyList<PhieuDatChoDto>> TimTheoHanhKhachAsync(string? cmnd, string? dienThoai, CancellationToken ct) =>
            throw new NotSupportedException();

        public SucChuaGiaoDich? SucChua { get; set; } = Cap;
        public PhieuDatChoDto Phieu { get; set; } = new(MaPhieu, "TV401", "HV1", "Khách đặt trước", "012345678901", "0987654321",
            123_456m, NgayBay.AddDays(-2), TrangThaiPhieuDat.DangCho, 5);
        public TrangThaiPhieuDat? TrangThaiDich { get; private set; }
        public bool ChoChuyenTrangThai { get; set; } = true;
        public Action? SauThem { get; set; }
        public List<string> Luot { get; } = [];

        public Task<ChuyenVaHangConGhe?> DocHangConGheAsync(string maChuyenBay, CancellationToken ct) =>
            ThaoTac<ChuyenVaHangConGhe?>("Đọc hạng", SucChua is { } cap
                ? new(cap.ChuyenBay, cap.HangVe.TrangThai && cap.SoGheTrong > 0 ? [cap.HangVe] : [])
                : null, coKhoa: false);

        public Task<SucChuaGiaoDich?> DocAsync(string maChuyenBay, string maHangVe, CancellationToken ct) =>
            ThaoTac("Đọc cặp", SucChua, coKhoa: false);

        public Task<SucChuaGiaoDich?> KhoaVaDocAsync(string maChuyenBay, string maHangVe, CancellationToken ct) =>
            ThaoTac("Khóa cặp", SucChua, coKhoa: true);

        public Task<IReadOnlyList<HangVeConGheDto>> DocHangConGheAsync(
            string maChuyenBay, string maHangVeBoQua, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<HangVeConGheDto>>([]);

        public Task<PhieuDatChoDto?> LayAsync(string maPhieuDat, CancellationToken ct) =>
            ThaoTac<PhieuDatChoDto?>("Đọc phiếu", Phieu, coKhoa: false);

        public Task<PhieuDatChoDto?> LayDeSuaAsync(string maPhieuDat, CancellationToken ct) =>
            ThaoTac<PhieuDatChoDto?>("Khóa phiếu", Phieu, coKhoa: true);

        public Task<PhieuDatChoDto> ThemAsync(DuLieuChungTu duLieu, DateTime thoiDiemUtc7, CancellationToken ct)
        {
            SauThem?.Invoke();
            var phieuMoi = new PhieuDatChoDto(MaPhieu, duLieu.MaChuyenBay, duLieu.MaHangVe, duLieu.HanhKhach.HoTenHanhKhach,
                duLieu.HanhKhach.CMND, duLieu.HanhKhach.DienThoai, duLieu.GiaTien, thoiDiemUtc7, TrangThaiPhieuDat.DangCho,
                duLieu.MaNguoiDung);
            return ThaoTac("Thêm phiếu", phieuMoi, coKhoa: true);
        }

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
