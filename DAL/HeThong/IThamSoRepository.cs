namespace AirlineBooking.DAL.HeThong;

public interface IThamSoRepository
{
    /// <summary>Đọc THAMSO.GiaTri qua phiên hiện tại; null nếu không có dòng.</summary>
    Task<int?> LayGiaTriAsync(string tenThamSo, CancellationToken ct = default);
}
