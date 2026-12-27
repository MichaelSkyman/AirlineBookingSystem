using AirlineBooking.BLL.GiaoDich;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Enums;
using AirlineBooking.Common.HeThong;
using AirlineBooking.Common.Loi;
using AirlineBooking.DAL.GiaoDich;

namespace AirlineBooking.Tests.BLL;

/// <summary>
/// Test chéo (hộp đen + giá trị biên) của TV3 cho luồng Bán vé (4.2) và Đặt vé (4.3) của TV4.
/// </summary>
public sealed class TestCheoGiaoDichTv3Tests
{
    private static readonly DateTime NgayBay = new(2026, 12, 20, 8, 0, 0);
    private static readonly ChuyenBayDto ChuyenChuan = new("VN101", "SGN", "HAN", NgayBay, 125, 1_500_000m, false);
    private static readonly HangVeDto Hang1 = new("HV1", "Hạng 1", 105m, true);

    private readonly PhienGia _phien = new();
    private readonly NhatKyGia _nhatKy = new();
    private readonly AuthGia _auth = new() { MaNguoiDung = 4, VaiTro = VaiTro.NhanVienBanVe };
    private readonly DongHoGia _dongHo = new() { BayGio = new DateTime(2026, 12, 18, 9, 0, 0) };
    private readonly KhoThamSoGia _thamSo = new();
    private readonly KhoGiaoDichGia _kho = new();
    private readonly BanVeService _banVe;
    private readonly DatVeService _datVe;

    public TestCheoGiaoDichTv3Tests()
    {
        _thamSo.GiaTri[TenThamSo.SoNgayDatVeTruocToiThieu] = 1;
        _thamSo.GiaTri[TenThamSo.SoNgayHuyPhieuTruocKhoiHanh] = 0;
        _kho.Cap = new SucChuaGiaoDich(ChuyenChuan, Hang1, 10, 4);
        _banVe = new BanVeService(_phien, _kho, _kho, _kho, _thamSo, _auth, _dongHo, _nhatKy);
        _datVe = new DatVeService(_phien, _kho, _kho, _thamSo, _auth, _dongHo, _nhatKy);
    }

    private static YeuCauGiaoDichDto YeuCau(string maCb = "VN101", string maHv = "HV1") =>
        new(maCb, maHv, "  Trần Minh Thiện  ", "079123456789", "0912345678");

    [Theory]
    [InlineData(-1, true)]  // trước giờ khởi hành 1 giây: bán được
    [InlineData(0, false)]  // đúng giờ khởi hành: bị chặn BR-2.2
    public async Task BanVe_GiaTriBienThoiDiemKhoiHanh(int lechGiay, bool choPhep)
    {
        _dongHo.BayGio = NgayBay.AddSeconds(lechGiay);

        if (choPhep)
        {
            var ve = await _banVe.BanTrucTiepAsync(YeuCau());
            Assert.Equal(1_575_000m, ve.GiaTien);
        }
        else
        {
            await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => _banVe.BanTrucTiepAsync(YeuCau()));
        }
    }

    [Theory]
    [InlineData(1, true)]   // ghế cuối cùng: bán được
    [InlineData(0, false)]  // hết ghế: trả 409 BR-2.4
    public async Task BanVe_GiaTriBienGheCuoi(int soGheTrong, bool choPhep)
    {
        _kho.Cap = new SucChuaGiaoDich(ChuyenChuan, Hang1, 10, soGheTrong);

        if (choPhep)
        {
            var ve = await _banVe.BanTrucTiepAsync(YeuCau());
            Assert.NotNull(ve.MaVe);
        }
        else
        {
            var loi = await Assert.ThrowsAsync<XungDotException>(() => _banVe.BanTrucTiepAsync(YeuCau()));
            Assert.Equal(409, loi.MaHttp);
            Assert.Equal("BR-2.4", loi.MaQuyDinh);
        }
    }

    [Fact]
    public async Task BanVe_LamTronGiaAwayFromZero_VaKhongHoiToKhiXuatTuPhieu()
    {
        // 1005 * 105 / 100 = 1055.25 -> 1055; 1010 * 105 / 100 = 1060.5 -> 1061
        _kho.Cap = new SucChuaGiaoDich(ChuyenChuan with { DonGia = 1010m }, Hang1, 10, 2);
        var veMoi = await _banVe.BanTrucTiepAsync(YeuCau());
        Assert.Equal(1061m, veMoi.GiaTien);

        // Phiếu đặt đã chốt giá cũ 1.575.000 đ; dù tỉ lệ hạng tăng lên 150%, xuất vé từ phiếu phải giữ nguyên giá phiếu (BR-2.5, BR-6.5).
        _kho.Phieu = new PhieuDatChoDto(
            "PD2026121800001", "VN101", "HV1", "Nguyễn An", "012345678", "0900000001",
            1_575_000m, _dongHo.BayGio.AddDays(-1), TrangThaiPhieuDat.DangCho, 4);
        _kho.Cap = new SucChuaGiaoDich(ChuyenChuan, Hang1 with { TiLeDonGia = 150m }, 10, 0);

        var veXuat = await _banVe.XuatTuPhieuAsync("PD2026121800001");
        Assert.Equal(1_575_000m, veXuat.GiaTien);
        Assert.Equal("PD2026121800001", veXuat.MaPhieuDat);
    }

    [Theory]
    [InlineData("2026-12-19T23:59:59", true)]  // ngày 19/12, cách ngày bay 20/12 đúng 1 ngày -> đặt được (BR-3.1)
    [InlineData("2026-12-20T00:00:00", false)] // sang 00:00 ngày 20/12 -> chênh 0 ngày -> bị chặn BR-3.1
    public async Task DatVe_GiaTriBienNuaDemTheoQd3(string thoiDiemChuoi, bool duocDat)
    {
        _dongHo.BayGio = DateTime.Parse(thoiDiemChuoi);

        if (duocDat)
        {
            var phieu = await _datVe.TaoPhieuAsync(YeuCau());
            Assert.Equal(TrangThaiPhieuDat.DangCho, phieu.TrangThai);
        }
        else
        {
            await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => _datVe.TaoPhieuAsync(YeuCau()));
        }
    }

    [Fact]
    public async Task DatVe_ApDungThamSoMoiNgayKhiQuyDinhThayDoi()
    {
        // Đang cách 2 ngày (18/12 -> 20/12). Nếu QĐ3 tăng lên 3 ngày, lập tức không đặt được.
        _thamSo.GiaTri[TenThamSo.SoNgayDatVeTruocToiThieu] = 3;
        await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => _datVe.TaoPhieuAsync(YeuCau()));

        // Nếu giảm xuống 2 ngày -> đặt được lại.
        _thamSo.GiaTri[TenThamSo.SoNgayDatVeTruocToiThieu] = 2;
        var phieu = await _datVe.TaoPhieuAsync(YeuCau());
        Assert.Equal(TrangThaiPhieuDat.DangCho, phieu.TrangThai);
    }

    [Theory]
    [InlineData(TrangThaiPhieuDat.DaXuatVe)]
    [InlineData(TrangThaiPhieuDat.DaHuy)]
    public async Task HuyPhieuVaXuatVe_TuChoiPhieuKhongConTrangThaiDangCho(TrangThaiPhieuDat trangThai)
    {
        _kho.Phieu = new PhieuDatChoDto(
            "PD2026121800001", "VN101", "HV1", "Nguyễn An", "012345678", "0900000001",
            1_575_000m, _dongHo.BayGio.AddDays(-1), trangThai, 4);

        await Assert.ThrowsAsync<XungDotException>(() => _datVe.HuyPhieuAsync("PD2026121800001"));
        await Assert.ThrowsAsync<XungDotException>(() => _banVe.XuatTuPhieuAsync("PD2026121800001"));
    }

    [Theory]
    [InlineData("VE202612180001")]   // thiếu 1 chữ số
    [InlineData("VE20261218000001")] // thừa 1 chữ số
    [InlineData("PD2026121800001")]  // sai tiền tố khi tra vé
    [InlineData("VE202612180000A")]  // chứa chữ cái
    public async Task LayVe_MaChungTuSaiBien_Tra400(string maSai)
    {
        var loi = await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => _banVe.LayVeAsync(maSai));
        Assert.Equal(400, loi.MaHttp);
    }

    [Theory]
    [InlineData("12345678", "0912345678", false)]      // CMND 8 số
    [InlineData("123456789", "0912345678", true)]      // CMND 9 số
    [InlineData("1234567890", "0912345678", false)]    // CMND 10 số
    [InlineData("123456789012", "0912345678", true)]   // CCCD 12 số
    [InlineData("1234567890123", "0912345678", false)] // 13 số
    [InlineData("123456789", "1912345678", false)]     // SĐT không bắt đầu bằng 0
    [InlineData("123456789", "091234567", false)]      // SĐT 9 số
    [InlineData("123456789", "09123456789", false)]    // SĐT 11 số
    public void HanhKhach_HopDenVaGiaTriBien(string cmnd, string sdt, bool hopLe)
    {
        var yeuCau = new YeuCauGiaoDichDto("VN101", "HV1", "Nguyễn B", cmnd, sdt);
        if (hopLe)
        {
            var kq = QuyTacHanhKhach.KiemTraVaChuanHoa(yeuCau);
            Assert.Equal(cmnd, kq.CMND);
            Assert.Equal(sdt, kq.DienThoai);
        }
        else
        {
            Assert.Throws<DuLieuKhongHopLeException>(() => QuyTacHanhKhach.KiemTraVaChuanHoa(yeuCau));
        }
    }

    private sealed class KhoGiaoDichGia : ISucChuaRepository, IVeRepository, IPhieuDatChoRepository
    {
        public Task<IReadOnlyList<PhieuDatChoDto>> TimTheoHanhKhachAsync(string? cmnd, string? dienThoai, CancellationToken ct) =>
            throw new NotSupportedException();

        private int _dem;
        public SucChuaGiaoDich? Cap { get; set; }
        public PhieuDatChoDto? Phieu { get; set; }

        public Task<ChuyenVaHangConGhe?> DocHangConGheAsync(string maChuyenBay, CancellationToken ct) =>
            Task.FromResult<ChuyenVaHangConGhe?>(Cap is { } cap && cap.ChuyenBay.MaChuyenBay == maChuyenBay
                ? new(cap.ChuyenBay, cap.HangVe.TrangThai && cap.SoGheTrong > 0 ? [cap.HangVe] : [])
                : null);

        public Task<SucChuaGiaoDich?> DocAsync(string maChuyenBay, string maHangVe, CancellationToken ct = default) =>
            Task.FromResult(Cap);

        public Task<SucChuaGiaoDich?> KhoaVaDocAsync(string maChuyenBay, string maHangVe, CancellationToken ct = default) =>
            Task.FromResult(Cap);

        public Task<IReadOnlyList<HangVeConGheDto>> DocHangConGheAsync(
            string maChuyenBay, string maHangVeBoQua, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<HangVeConGheDto>>([]);

        public Task<string?> MaVeTheoPhieuAsync(string maPhieuDat, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<VeDto?> LayAsync(string maVe, CancellationToken ct = default) =>
            Task.FromResult<VeDto?>(null);

        public Task<VeDto> ThemAsync(
            DuLieuChungTu duLieu, string? maPhieuDat, DateTime thoiDiemUtc7, CancellationToken ct = default)
        {
            var ma = $"VE{thoiDiemUtc7:yyyyMMdd}{++_dem:D5}";
            return Task.FromResult(new VeDto(
                ma, duLieu.MaChuyenBay, duLieu.MaHangVe, maPhieuDat,
                duLieu.HanhKhach.HoTenHanhKhach, duLieu.HanhKhach.CMND, duLieu.HanhKhach.DienThoai,
                duLieu.GiaTien, thoiDiemUtc7, duLieu.MaNguoiDung));
        }

        Task<PhieuDatChoDto?> IPhieuDatChoRepository.LayAsync(string maPhieuDat, CancellationToken ct) =>
            Task.FromResult(Phieu);

        public Task<PhieuDatChoDto?> LayDeSuaAsync(string maPhieuDat, CancellationToken ct = default) =>
            Task.FromResult(Phieu);

        public Task<PhieuDatChoDto> ThemAsync(DuLieuChungTu duLieu, DateTime thoiDiemUtc7, CancellationToken ct = default)
        {
            var ma = $"PD{thoiDiemUtc7:yyyyMMdd}{++_dem:D5}";
            var phieu = new PhieuDatChoDto(
                ma, duLieu.MaChuyenBay, duLieu.MaHangVe,
                duLieu.HanhKhach.HoTenHanhKhach, duLieu.HanhKhach.CMND, duLieu.HanhKhach.DienThoai,
                duLieu.GiaTien, thoiDiemUtc7, TrangThaiPhieuDat.DangCho, duLieu.MaNguoiDung);
            Phieu = phieu;
            return Task.FromResult(phieu);
        }

        public Task<bool> ChuyenTuDangChoAsync(
            string maPhieuDat, TrangThaiPhieuDat trangThaiMoi, CancellationToken ct = default)
        {
            if (Phieu is null || Phieu.TrangThai != TrangThaiPhieuDat.DangCho)
            {
                return Task.FromResult(false);
            }

            Phieu = Phieu with { TrangThai = trangThaiMoi };
            return Task.FromResult(true);
        }
    }
}
