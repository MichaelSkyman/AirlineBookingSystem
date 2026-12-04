using AirlineBooking.BLL.TaiKhoan;
using AirlineBooking.BLL.XacThuc;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.HeThong;
using AirlineBooking.Common.Loi;

namespace AirlineBooking.Tests.BLL;

public class TaiKhoanServiceTests
{
    private readonly KhoNguoiDungGia _kho = new();
    private readonly PhienGia _phien = new();
    private readonly NhatKyGia _nhatKy = new();
    private readonly AuthGia _auth = new();
    private readonly BoDemDangNhapSai _boDem = new(new ThoiGianGia());
    private readonly TaiKhoanService _service;
    private readonly int _quanTri;
    private readonly int _banVe;

    public TaiKhoanServiceTests()
    {
        _quanTri = _kho.Them("quantri", VaiTro.QuanTriHeThong);
        _banVe = _kho.Them("banve", VaiTro.NhanVienBanVe);
        _auth.MaNguoiDung = _quanTri;
        _auth.VaiTro = VaiTro.QuanTriHeThong;
        _service = new TaiKhoanService(_kho, _phien, new HasherGia(), _nhatKy, _auth, _boDem);
    }

    [Theory]
    [InlineData(VaiTro.NhanVienBanVe)]
    [InlineData(VaiTro.NhanVienDieuHanh)]
    [InlineData(VaiTro.QuanLy)]
    [InlineData(null)]
    public async Task KhongPhaiQuanTri_MoiThaoTacBiTuChoi403(string? vaiTro)
    {
        _auth.VaiTro = vaiTro;
        Func<Task>[] thaoTac =
        [
            () => _service.DanhSachAsync(),
            () => _service.LayAsync(_banVe),
            () => _service.TaoAsync("moi", "Mới", VaiTro.QuanLy, "MatKhau123"),
            () => _service.SuaAsync(_banVe, "Tên", VaiTro.QuanLy),
            () => _service.DatTrangThaiAsync(_banVe, false),
            () => _service.DatLaiMatKhauAsync(_banVe, "MatKhau123"),
        ];

        foreach (var viec in thaoTac)
        {
            Assert.Equal(403, (await Assert.ThrowsAsync<KhongDuQuyenException>(viec)).MaHttp);
        }

        Assert.Equal(0, _phien.SoCommit);
        Assert.Empty(_nhatKy.Dong);
    }

    [Fact]
    public async Task DanhSachVaLay()
    {
        Assert.Equal(2, (await _service.DanhSachAsync()).Count);
        Assert.Equal("banve", (await _service.LayAsync(_banVe)).TenDangNhap);
        Assert.Equal(404, (await Assert.ThrowsAsync<KhongTimThayException>(() => _service.LayAsync(99))).MaHttp);
    }

    [Fact]
    public async Task Tao_BamMatKhauGhiNhatKyTrongGiaoDich()
    {
        var ma = await _service.TaoAsync(" nv.moi ", " Nhân viên mới ", VaiTro.NhanVienDieuHanh, "MatKhau123");

        Assert.Equal("bam:MatKhau123", _kho.Dong(ma).MatKhauBam);
        Assert.Equal("Nhân viên mới", _kho.Dong(ma).NguoiDung.HoTen);
        Assert.Equal(1, _phien.SoCommit);
        var dong = Assert.Single(_nhatKy.Dong);
        Assert.Equal(HanhDong.TaoTaiKhoan, dong.HanhDong);
        Assert.Contains("Nhân viên mới", dong.Moi);
        Assert.DoesNotContain("MatKhau123", dong.Moi);
    }

    [Theory]
    [InlineData("ab", "Tên", "QuanLy", "MatKhau123", "TenDangNhap")]
    [InlineData("co khoang trang", "Tên", "QuanLy", "MatKhau123", "TenDangNhap")]
    [InlineData("tendung\n", "Tên", "QuanLy", "MatKhau123", null)]
    [InlineData("hople", " ", "QuanLy", "MatKhau123", "HoTen")]
    [InlineData("hople", "Tên", "SieuNhan", "MatKhau123", "VaiTro")]
    [InlineData("hople", "Tên", "QuanLy", "yeu", "MatKhau")]
    public async Task Tao_DuLieuSai(string ten, string hoTen, string vaiTro, string matKhau, string? truong)
    {
        if (truong is null)
        {
            // Ký tự xuống dòng ở cuối bị Trim bỏ, nên tên này hợp lệ sau khi chuẩn hóa.
            var ma = await _service.TaoAsync(ten, hoTen, vaiTro, matKhau);
            Assert.Equal("tendung", _kho.Dong(ma).NguoiDung.TenDangNhap);
            return;
        }

        var loi = await Assert.ThrowsAsync<DuLieuKhongHopLeException>(
            () => _service.TaoAsync(ten, hoTen, vaiTro, matKhau));

        Assert.Equal(truong, loi.TenTruong);
        Assert.Equal(0, _phien.SoCommit);
    }

    [Fact]
    public async Task Tao_TrungTen_XungDot409()
    {
        var loi = await Assert.ThrowsAsync<XungDotException>(
            () => _service.TaoAsync("BanVe", "Tên", VaiTro.QuanLy, "MatKhau123"));

        Assert.Equal(409, loi.MaHttp);
        Assert.Equal(1, _phien.SoRollback);
    }

    [Fact]
    public async Task NhatKyLoi_RollbackThayDoi()
    {
        _nhatKy.NemLoi = true;

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.SuaAsync(_banVe, "Tên khác", VaiTro.QuanLy));

        Assert.Equal(0, _phien.SoCommit);
        Assert.Equal(1, _phien.SoRollback);
    }

    [Fact]
    public async Task Sua_DoiVaiTroGhiGiaTriCuVaMoi()
    {
        await _service.SuaAsync(_banVe, "Họ tên banve", VaiTro.QuanLy);

        Assert.Equal(VaiTro.QuanLy, _kho.Dong(_banVe).NguoiDung.VaiTro);
        var dong = Assert.Single(_nhatKy.Dong);
        Assert.Equal(HanhDong.DoiVaiTro, dong.HanhDong);
        Assert.Contains(VaiTro.NhanVienBanVe, dong.Cu);
        Assert.Contains(VaiTro.QuanLy, dong.Moi);
    }

    [Fact]
    public async Task Sua_ChiDoiHoTen()
    {
        await _service.SuaAsync(_banVe, "Tên khác", VaiTro.NhanVienBanVe);

        Assert.Equal(HanhDong.SuaTaiKhoan, Assert.Single(_nhatKy.Dong).HanhDong);
    }

    [Fact]
    public async Task Sua_KhongDoiGi_KhongGhiNhatKy()
    {
        await _service.SuaAsync(_banVe, "Họ tên banve", VaiTro.NhanVienBanVe);

        Assert.Empty(_nhatKy.Dong);
    }

    [Fact]
    public async Task KhongTuDoiVaiTroHoacTuKhoa()
    {
        await Assert.ThrowsAsync<DuLieuKhongHopLeException>(
            () => _service.SuaAsync(_quanTri, "Tên", VaiTro.QuanLy));
        await Assert.ThrowsAsync<DuLieuKhongHopLeException>(
            () => _service.DatTrangThaiAsync(_quanTri, false));

        await _service.SuaAsync(_quanTri, "Tên mới", VaiTro.QuanTriHeThong); // đổi họ tên của mình thì được
        Assert.Equal("Tên mới", _kho.Dong(_quanTri).NguoiDung.HoTen);
    }

    [Fact]
    public async Task KhongLamMatQuanTriCuoiCung()
    {
        _auth.MaNguoiDung = 99; // người thao tác không phải quản trị cuối còn lại

        await Assert.ThrowsAsync<DuLieuKhongHopLeException>(() => _service.DatTrangThaiAsync(_quanTri, false));
        await Assert.ThrowsAsync<DuLieuKhongHopLeException>(
            () => _service.SuaAsync(_quanTri, "Tên", VaiTro.QuanLy));
        Assert.True(_kho.Dong(_quanTri).NguoiDung.TrangThai);
    }

    [Fact]
    public async Task ConQuanTriKhac_DuocKhoa()
    {
        var thuHai = _kho.Them("quantri2", VaiTro.QuanTriHeThong);

        await _service.DatTrangThaiAsync(thuHai, false);

        Assert.False(_kho.Dong(thuHai).NguoiDung.TrangThai);
        Assert.Equal(HanhDong.KhoaTaiKhoan, Assert.Single(_nhatKy.Dong).HanhDong);
    }

    [Fact]
    public async Task KhoaTaiKhoanDaKhoa_KhongGhiLap()
    {
        await _service.DatTrangThaiAsync(_banVe, false);
        await _service.DatTrangThaiAsync(_banVe, false);

        Assert.Single(_nhatKy.Dong);
    }

    [Fact]
    public async Task MoKhoa_GoLuonKhoaTam()
    {
        KhoaTam("banve");

        await _service.DatTrangThaiAsync(_banVe, true);

        Assert.True(_boDem.TryBatDau("banve", out _));
        Assert.Equal(HanhDong.MoKhoaTaiKhoan, Assert.Single(_nhatKy.Dong).HanhDong);
    }

    [Fact]
    public async Task DatLaiMatKhau_BamMoiGoKhoaTamKhongGhiMatKhau()
    {
        KhoaTam("banve");

        await _service.DatLaiMatKhauAsync(_banVe, "MoiHoan123");

        Assert.Equal("bam:MoiHoan123", _kho.Dong(_banVe).MatKhauBam);
        Assert.True(_boDem.TryBatDau("banve", out _));
        var dong = Assert.Single(_nhatKy.Dong);
        Assert.Equal(HanhDong.DatLaiMatKhau, dong.HanhDong);
        Assert.Null(dong.Moi);
    }

    private void KhoaTam(string ten)
    {
        for (var i = 0; i < 5; i++)
        {
            _boDem.GhiThatBai(ten);
        }

        Assert.False(_boDem.TryBatDau(ten, out _));
    }
}
