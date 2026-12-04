using AirlineBooking.Common.HeThong;

namespace AirlineBooking.DAL.HeThong;

public interface INguoiDungRepository
{
    Task<NguoiDungKemMatKhau?> TimTheoTenAsync(string tenDangNhap, CancellationToken ct = default);

    /// <param name="maNguoiDung">NGUOIDUNG.MaNguoiDung.</param>
    /// <param name="khoaDeSua">true: giữ khóa cập nhật trên dòng đến hết giao dịch.</param>
    /// <param name="ct">Token hủy.</param>
    Task<NguoiDungKemMatKhau?> TimTheoMaAsync(int maNguoiDung, bool khoaDeSua = false, CancellationToken ct = default);

    Task<IReadOnlyList<NguoiDung>> DanhSachAsync(CancellationToken ct = default);

    Task<int> ThemAsync(string tenDangNhap, string matKhauBam, string hoTen, string vaiTro,
        CancellationToken ct = default);

    Task CapNhatThongTinAsync(int maNguoiDung, string hoTen, string vaiTro, CancellationToken ct = default);

    Task DatTrangThaiAsync(int maNguoiDung, bool hoatDong, CancellationToken ct = default);

    Task DoiMatKhauAsync(int maNguoiDung, string matKhauBam, CancellationToken ct = default);

    /// <summary>
    /// Đếm quản trị hệ thống đang hoạt động và khóa tập dòng đó đến hết giao dịch. Gọi TRƯỚC khi khóa dòng
    /// cần sửa để hai quản trị thao tác cùng lúc không deadlock và không làm mất quản trị cuối cùng.
    /// </summary>
    Task<int> DemVaKhoaQuanTriHoatDongAsync(CancellationToken ct = default);
}
