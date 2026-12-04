using AirlineBooking.Common.ThoiGian;

namespace AirlineBooking.Tests.Common;

public class DongHoVietNamTests
{
    private sealed class ThoiGianCoDinh(DateTimeOffset utc) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utc;
    }

    [Fact]
    public void QuaNuaDemVietNam_SangNgayMoi()
    {
        var dongHo = new DongHoVietNam(new ThoiGianCoDinh(new DateTimeOffset(2026, 12, 4, 17, 0, 0, TimeSpan.Zero)));

        Assert.Equal(new DateTime(2026, 12, 5, 0, 0, 0), dongHo.BayGio);
        Assert.Equal(new DateOnly(2026, 12, 5), dongHo.HomNay);
    }
}
