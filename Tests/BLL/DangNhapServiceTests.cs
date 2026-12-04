using AirlineBooking.BLL.XacThuc;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.HeThong;
using Microsoft.Extensions.Logging.Abstractions;

namespace AirlineBooking.Tests.BLL;

public class DangNhapServiceTests
{
    private readonly KhoNguoiDungGia _kho = new();
    private readonly HasherGia _hasher = new();
    private readonly ThoiGianGia _gio = new();
    private readonly NhatKyGia _nhatKy = new();
    private readonly AuthGia _auth = new();
    private readonly BoDemDangNhapSai _boDem;
    private readonly DangNhapService _service;
    private readonly int _ma;

    public DangNhapServiceTests()
    {
        _boDem = new BoDemDangNhapSai(_gio);
        _service = new DangNhapService(
            _kho, _hasher, _boDem, _nhatKy, _auth, NullLogger<DangNhapService>.Instance);
        _ma = _kho.Them("banve", VaiTro.NhanVienBanVe);
    }

    private Task<KetQuaDangNhap> DungAsync() => _service.DangNhapAsync("banve", "MatKhau123");

    private Task<KetQuaDangNhap> SaiAsync() => _service.DangNhapAsync("banve", "Sai12345");

    private async Task SaiNhieuLanAsync(int soLan)
    {
        for (var i = 0; i < soLan; i++)
        {
            await SaiAsync();
        }
    }

    [Fact]
    public async Task DungThongTin_ThanhCongVaGhiNhatKy()
    {
        var ketQua = await _service.DangNhapAsync("  BanVe ", "MatKhau123");

        Assert.Equal(TrangThaiDangNhap.ThanhCong, ketQua.TrangThai);
        Assert.Equal(_ma, ketQua.NguoiDung!.MaNguoiDung);
        Assert.NotEmpty(ketQua.DauPhien!);
        var dong = Assert.Single(_nhatKy.Dong);
        Assert.Equal(HanhDong.DangNhap, dong.HanhDong);
        Assert.Equal(_ma, dong.MaNguoiDung);
        Assert.Contains("10.0.0.1", dong.Moi);
    }

    [Fact]
    public async Task SaiMatKhau_BaoSaiVaKhongGhiMatKhau()
    {
        var ketQua = await SaiAsync();

        Assert.Equal(TrangThaiDangNhap.SaiThongTin, ketQua.TrangThai);
        Assert.Null(ketQua.NguoiDung);
        var dong = Assert.Single(_nhatKy.Dong);
        Assert.Equal(HanhDong.DangNhapThatBai, dong.HanhDong);
        Assert.DoesNotContain("Sai12345", $"{dong.DoiTuong}{dong.Cu}{dong.Moi}");
    }

    [Fact]
    public async Task TaiKhoanKhongTonTai_VanKiemTraBamVaGhiTen()
    {
        var ketQua = await _service.DangNhapAsync("ma", "MatKhau123");

        Assert.Equal(TrangThaiDangNhap.SaiThongTin, ketQua.TrangThai);
        Assert.Equal(1, _hasher.SoLanKiemTra);
        var dong = Assert.Single(_nhatKy.Dong);
        Assert.Equal("TaiKhoan ma", dong.DoiTuong);
        Assert.Null(dong.MaNguoiDung);
    }

    [Fact]
    public async Task TaiKhoanBiKhoa_DungMatKhauVanBiTuChoi()
    {
        _kho.Them("khoa", VaiTro.QuanLy, hoatDong: false);

        var ketQua = await _service.DangNhapAsync("khoa", "MatKhau123");

        Assert.Equal(TrangThaiDangNhap.SaiThongTin, ketQua.TrangThai);
    }

    [Theory]
    [InlineData(null, "x")]
    [InlineData("  ", "x")]
    [InlineData("banve", "")]
    [InlineData("banve", null)]
    public async Task ThieuDuLieu_KhongTraCuu(string? ten, string? matKhau)
    {
        var ketQua = await _service.DangNhapAsync(ten, matKhau);

        Assert.Equal(TrangThaiDangNhap.SaiThongTin, ketQua.TrangThai);
        Assert.Empty(_kho.TenDaTra);
    }

    [Theory]
    [InlineData("ｂａｎｖｅ")] // ký tự toàn khổ: collation có thể coi bằng "banve"
    [InlineData("ten co khoang trang")]
    public async Task TenKhongPhaiAscii_KhongTraCuu(string ten)
    {
        await _service.DangNhapAsync(ten, "MatKhau123");

        Assert.Empty(_kho.TenDaTra);
    }

    [Fact]
    public async Task TenRatDai_CatChoVuaCotNhatKy()
    {
        await _service.DangNhapAsync(new string('a', 500), "MatKhau123");

        Assert.Equal(100, Assert.Single(_nhatKy.Dong).DoiTuong.Length);
    }

    [Fact]
    public async Task SaiBonLan_LanThuNamDungVanVao()
    {
        await SaiNhieuLanAsync(4);

        Assert.Equal(TrangThaiDangNhap.ThanhCong, (await DungAsync()).TrangThai);
    }

    [Fact]
    public async Task DangNhapDung_XoaBoDem()
    {
        await SaiNhieuLanAsync(4);
        await DungAsync();
        await SaiNhieuLanAsync(4);

        Assert.Equal(TrangThaiDangNhap.ThanhCong, (await DungAsync()).TrangThai);
    }

    [Fact]
    public async Task SaiNamLan_KhoaVaGhiNhatKy()
    {
        await SaiNhieuLanAsync(4);

        var lanNam = await SaiAsync();

        Assert.Equal(TrangThaiDangNhap.TamKhoa, lanNam.TrangThai);
        Assert.Equal(TimeSpan.FromMinutes(15), lanNam.ConLai);
        Assert.Single(_nhatKy.Dong, d => d.HanhDong == HanhDong.KhoaDangNhap);
        Assert.Equal(TrangThaiDangNhap.TamKhoa, (await DungAsync()).TrangThai);
    }

    [Theory]
    [InlineData(14, TrangThaiDangNhap.TamKhoa)]
    [InlineData(15, TrangThaiDangNhap.ThanhCong)]
    public async Task KhoaHetHanSau15Phut(int soPhut, TrangThaiDangNhap mongDoi)
    {
        await SaiNhieuLanAsync(5);

        _gio.Troi(TimeSpan.FromMinutes(soPhut));

        Assert.Equal(mongDoi, (await DungAsync()).TrangThai);
    }

    [Fact]
    public async Task KhoaTheoTenKhongPhanBietHoaThuong()
    {
        await SaiNhieuLanAsync(5);

        var ketQua = await _service.DangNhapAsync("BANVE", "MatKhau123");

        Assert.Equal(TrangThaiDangNhap.TamKhoa, ketQua.TrangThai);
    }

    [Fact]
    public async Task HaiMuoiYeuCauSongSong_ChiNamLuotDuocKiemTraMatKhau()
    {
        _kho.Cong = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var cacLuot = Enumerable.Range(0, 20).Select(_ => SaiAsync()).ToList();
        _kho.Cong.SetResult();
        await Task.WhenAll(cacLuot);

        Assert.Equal(5, _hasher.SoLanKiemTra);
    }

    [Fact]
    public async Task LoiKyThuat_KhongTinhLaSai()
    {
        _kho.LoiKetNoi = true;
        for (var i = 0; i < 10; i++)
        {
            await Assert.ThrowsAsync<TimeoutException>(SaiAsync);
        }

        _kho.LoiKetNoi = false;

        Assert.Equal(TrangThaiDangNhap.ThanhCong, (await DungAsync()).TrangThai);
    }

    [Fact]
    public async Task NhatKyLoiKhiTuChoi_VanTuChoi()
    {
        _nhatKy.NemLoi = true;

        Assert.Equal(TrangThaiDangNhap.SaiThongTin, (await SaiAsync()).TrangThai);
    }

    [Fact]
    public async Task NhatKyLoiKhiThanhCong_KhongCapPhien()
    {
        _nhatKy.NemLoi = true;

        await Assert.ThrowsAsync<InvalidOperationException>(DungAsync);
    }

    [Fact]
    public async Task KiemTraPhien_HetHieuLucKhiKhoaHoacDoiMatKhau()
    {
        var dau = (await DungAsync()).DauPhien!;
        Assert.NotNull(await _service.KiemTraPhienAsync(_ma, dau));

        await _kho.DatTrangThaiAsync(_ma, false);
        Assert.Null(await _service.KiemTraPhienAsync(_ma, dau));

        await _kho.DatTrangThaiAsync(_ma, true);
        await _kho.DoiMatKhauAsync(_ma, "bam:KhacHan123");
        Assert.Null(await _service.KiemTraPhienAsync(_ma, dau));
        Assert.Null(await _service.KiemTraPhienAsync(999, dau));
    }

    [Fact]
    public async Task DangXuat_GhiNhatKy()
    {
        _auth.MaNguoiDung = _ma;

        await _service.GhiDangXuatAsync();

        Assert.Equal(HanhDong.DangXuat, Assert.Single(_nhatKy.Dong).HanhDong);
    }
}
