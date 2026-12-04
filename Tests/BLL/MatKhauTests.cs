using AirlineBooking.BLL.BaoMat;
using AirlineBooking.Common.Loi;

namespace AirlineBooking.Tests.BLL;

public class MatKhauTests
{
    private readonly BcryptMatKhauHasher _hasher = new();

    [Fact]
    public void BamRoiKiemTra_DungMatKhauThiDat()
    {
        var bam = _hasher.Bam("MatKhau123");

        Assert.StartsWith("$2", bam);
        Assert.Contains("$11$", bam);
        Assert.True(_hasher.KiemTra("MatKhau123", bam));
        Assert.False(_hasher.KiemTra("MatKhau124", bam));
    }

    [Theory]
    [InlineData("")]
    [InlineData("khong-phai-bcrypt")]
    public void ChuoiBamHong_TraFalse(string bam) => Assert.False(_hasher.KiemTra("MatKhau123", bam));

    [Theory]
    [InlineData("Abcdef12")]
    [InlineData("MatKhauRatDai2026")]
    public void QuyTac_HopLe(string matKhau) => QuyTacMatKhau.KiemTra(matKhau);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Abcde12")] // 7 ký tự
    [InlineData("abcdefg1")] // thiếu chữ hoa
    [InlineData("ABCDEFG1")] // thiếu chữ thường
    [InlineData("Abcdefgh")] // thiếu chữ số
    public void QuyTac_ViPhamSe1(string? matKhau)
    {
        var loi = Assert.Throws<DuLieuKhongHopLeException>(() => QuyTacMatKhau.KiemTra(matKhau));

        Assert.Equal("SE-1", loi.MaQuyDinh);
        Assert.Equal(400, loi.MaHttp);
    }

    [Fact]
    public void QuyTac_Bien72Byte()
    {
        QuyTacMatKhau.KiemTra("Aa1" + new string('x', 69));
        Assert.Throws<DuLieuKhongHopLeException>(() => QuyTacMatKhau.KiemTra("Aa1" + new string('x', 70)));
    }
}
