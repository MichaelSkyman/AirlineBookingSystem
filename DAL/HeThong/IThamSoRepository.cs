namespace AirlineBooking.DAL.HeThong;

public interface IThamSoRepository
{
    /// <summary>Đọc THAMSO.GiaTri qua phiên hiện tại; null nếu không có dòng.</summary>
    Task<int?> LayGiaTriAsync(string tenThamSo, CancellationToken ct = default);

    /// <summary>Đọc trong transaction và giữ khóa đọc tham số tới khi transaction kết thúc.</summary>
    Task<int?> KhoaGiaTriAsync(string tenThamSo, CancellationToken ct = default);
}
