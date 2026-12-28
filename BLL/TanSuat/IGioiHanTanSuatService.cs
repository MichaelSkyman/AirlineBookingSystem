namespace AirlineBooking.BLL.TanSuat;

/// <summary>BR-2.7, BR-3.6. Vượt ngưỡng: ghi nhật ký rồi ném QuaTanSuatException (HTTP 429).</summary>
public interface IGioiHanTanSuatService
{
    /// <summary>Mọi yêu cầu ghi, tính theo địa chỉ IP.</summary>
    Task KiemTraIpAsync(string? diaChiIp, string duongDan, CancellationToken ct = default);

    /// <summary>Thao tác lưu vé hoặc phiếu đặt, tính theo tài khoản.</summary>
    Task KiemTraTaiKhoanAsync(int maNguoiDung, string duongDan, CancellationToken ct = default);

    /// <summary>Bước chuẩn bị và tra cứu qua POST, đếm riêng với thao tác lưu.</summary>
    Task KiemTraChuanBiTheoTaiKhoanAsync(int maNguoiDung, string duongDan, CancellationToken ct = default);
}
