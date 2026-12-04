namespace AirlineBooking.BLL.HeThong;

/// <summary>Ghi nhật ký kiểm toán vào NHATKY (SE-5).</summary>
public interface INhatKyService
{
    /// <summary>
    /// Với thay đổi nghiệp vụ, gọi bên trong giao dịch, trước Commit, để nhật ký và dữ liệu cùng thành công
    /// hoặc cùng bị hủy.
    /// </summary>
    /// <param name="hanhDong">Loại thao tác, tối đa 100 ký tự, ví dụ "Bán vé".</param>
    /// <param name="doiTuong">Đối tượng chịu tác động, tối đa 100 ký tự, ví dụ "VE VE2026120400001".</param>
    /// <param name="giaTriCu">Giá trị trước thay đổi.</param>
    /// <param name="giaTriMoi">Giá trị sau thay đổi.</param>
    /// <param name="maNguoiDung">Bỏ trống để lấy người dùng hiện tại; chỉ truyền khi chưa có phiên (đăng nhập).</param>
    /// <param name="cancellationToken">Token hủy.</param>
    Task GhiAsync(
        string hanhDong,
        string doiTuong,
        string? giaTriCu = null,
        string? giaTriMoi = null,
        int? maNguoiDung = null,
        CancellationToken cancellationToken = default);
}
