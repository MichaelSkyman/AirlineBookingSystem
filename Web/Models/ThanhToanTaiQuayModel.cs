namespace AirlineBooking.Web.Models;

// Dữ liệu hiển thị, không nhận từ POST và không ghi vào CSDL.
public sealed record ThanhToanTaiQuayModel(decimal TongTien, string? PhuongThuc, string ThamChieu);
