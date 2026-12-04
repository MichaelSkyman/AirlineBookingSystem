namespace AirlineBooking.Common.ThoiGian;

/// <summary>Nguồn thời gian duy nhất của hệ thống. Không gọi DateTime.Now trong mã nghiệp vụ.</summary>
public interface IDongHo
{
    /// <summary>Thời điểm hiện tại theo UTC+7.</summary>
    DateTime BayGio { get; }

    /// <summary>Ngày hiện tại theo UTC+7.</summary>
    DateOnly HomNay { get; }
}
