using AirlineBooking.BLL.BaoMat;
using AirlineBooking.BLL.HeThong;
using Microsoft.Extensions.Logging.Abstractions;

namespace AirlineBooking.Tests.BLL;

public class MatKhauHasherTests
{
    private readonly BcryptMatKhauHasher _hasher = new();

    [Fact]
    public void BamRoiKiemTra_DungMatKhauThiDat()
    {
        var bam = _hasher.Bam("MatKhau123");

        Assert.NotEqual("MatKhau123", bam);
        Assert.True(_hasher.KiemTra("MatKhau123", bam));
        Assert.False(_hasher.KiemTra("MatKhau124", bam));
    }

    [Theory]
    [InlineData("")]
    [InlineData("khong-phai-bcrypt")]
    public void ChuoiBamHong_TraFalse(string bam) => Assert.False(_hasher.KiemTra("MatKhau123", bam));
}

public class NhatKyServiceStubTests
{
    private sealed class AuthGia : IAuthContext
    {
        public bool DaDangNhap => true;
        public int? MaNguoiDung => 1;
        public string? TenDangNhap => "test";
        public string? HoTen => "Test";
        public string? VaiTro => "QuanLy";
        public string? DiaChiIp => "127.0.0.1";
        public bool CoVaiTro(params string[] cacVaiTro) => cacVaiTro.Contains(VaiTro);
    }

    private readonly NhatKyServiceStub _service = new(new AuthGia(), NullLogger<NhatKyServiceStub>.Instance);

    [Fact]
    public Task HopLe_KhongLoi() => _service.GhiAsync("Bán vé", "VE VE2026120400001");

    [Theory]
    [InlineData("", "x")]
    [InlineData("x", " ")]
    public Task Rong_NemLoi(string hanhDong, string doiTuong) =>
        Assert.ThrowsAsync<ArgumentException>(() => _service.GhiAsync(hanhDong, doiTuong));

    [Fact]
    public Task QuaDoDaiCot_NemLoi() =>
        Assert.ThrowsAsync<ArgumentException>(() => _service.GhiAsync(new string('a', 101), "x"));
}
