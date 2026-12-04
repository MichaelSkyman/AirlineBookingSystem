namespace AirlineBooking.Common.ThoiGian;

/// <summary>Giờ Việt Nam (UTC+7, không có giờ mùa hè), không phụ thuộc múi giờ của máy chủ.</summary>
public sealed class DongHoVietNam(TimeProvider timeProvider) : IDongHo
{
    private static readonly TimeSpan DoLech = TimeSpan.FromHours(7);

    public DateTime BayGio =>
        DateTime.SpecifyKind(timeProvider.GetUtcNow().ToOffset(DoLech).DateTime, DateTimeKind.Unspecified);

    public DateOnly HomNay => DateOnly.FromDateTime(BayGio);
}
