using AirlineBooking.Common.TienIch;

namespace AirlineBooking.Tests.Common;

public class DinhDangHelperTests
{
    [Theory]
    [InlineData(0, true, "0 VNĐ")]
    [InlineData(1050000, true, "1.050.000 VNĐ")]
    [InlineData(1050000, false, "1.050.000")]
    [InlineData(-50000, true, "-50.000 VNĐ")]
    public void TienVnd_DinhDangDung(decimal soTien, bool kemDonVi, string kyVong)
    {
        Assert.Equal(kyVong, DinhDangHelper.TienVnd(soTien, kemDonVi));
    }

    [Fact]
    public void Ngay_DinhDangDdMmYyyy()
    {
        var dt = new DateTime(2026, 12, 5, 8, 30, 15);
        var d = new DateOnly(2026, 1, 9);

        Assert.Equal("05/12/2026", DinhDangHelper.Ngay(dt));
        Assert.Equal("09/01/2026", DinhDangHelper.Ngay(d));
        Assert.Equal("05/12/2026 08:30", DinhDangHelper.NgayGio(dt));
        Assert.Equal("05/12/2026 08:30:15", DinhDangHelper.NgayGioDayDu(dt));
    }

    [Theory]
    [InlineData(0, "0,00%")]
    [InlineData(25.5, "25,50%")]
    [InlineData(100, "100,00%")]
    public void PhanTram_DinhDangDung(decimal tiLe, string kyVong)
    {
        Assert.Equal(kyVong, DinhDangHelper.PhanTram(tiLe));
    }

    [Theory]
    [InlineData(45, "45 phút")]
    [InlineData(120, "2 giờ")]
    [InlineData(90, "1 giờ 30 phút")]
    public void ThoiGianBay_DinhDangDung(int soPhut, string kyVong)
    {
        Assert.Equal(kyVong, DinhDangHelper.ThoiGianBay(soPhut));
    }
}
