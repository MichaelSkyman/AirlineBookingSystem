namespace AirlineBooking.Common.Loi;

/// <summary>
/// Lỗi nghiệp vụ có thông báo hiển thị được cho người dùng. Tầng Web đổi MaHttp thành mã phản hồi.
/// </summary>
public abstract class NghiepVuException(string thongBao, string? maQuyDinh = null) : Exception(thongBao)
{
    /// <summary>Mã quy định bị vi phạm, ví dụ "BR-2.1".</summary>
    public string? MaQuyDinh { get; } = maQuyDinh;

    public abstract int MaHttp { get; }
}

public sealed class DuLieuKhongHopLeException(string thongBao, string? maQuyDinh = null, string? tenTruong = null)
    : NghiepVuException(thongBao, maQuyDinh)
{
    /// <summary>Tên trường trên biểu mẫu để hiện lỗi đỏ ngay dưới trường đó.</summary>
    public string? TenTruong { get; } = tenTruong;

    public override int MaHttp => 400;
}

public sealed class KhongDuQuyenException(string thongBao = "Bạn không có quyền thực hiện chức năng này.",
    string? maQuyDinh = null) : NghiepVuException(thongBao, maQuyDinh)
{
    public override int MaHttp => 403;
}

public sealed class XungDotException(string thongBao, string? maQuyDinh = null)
    : NghiepVuException(thongBao, maQuyDinh)
{
    public override int MaHttp => 409;
}

public sealed class QuaTanSuatException(
    string thongBao = "Thao tác quá nhanh, vui lòng thử lại sau ít phút.",
    string? maQuyDinh = "BR-2.7") : NghiepVuException(thongBao, maQuyDinh)
{
    public override int MaHttp => 429;
}

public sealed class KhongTimThayException(string thongBao = "Không tìm thấy dữ liệu yêu cầu.")
    : NghiepVuException(thongBao)
{
    public override int MaHttp => 404;
}
