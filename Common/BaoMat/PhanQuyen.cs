namespace AirlineBooking.Common.BaoMat;

/// <summary>
/// Ma trận quyền theo SRS mục 5.5. Controller dùng [Authorize(Roles = PhanQuyen.X)];
/// menu dùng <see cref="DuocPhep"/>. Ẩn menu không thay cho kiểm tra ở máy chủ.
/// </summary>
public static class PhanQuyen
{
    public const string NhanLichBay = VaiTro.NhanVienDieuHanh + "," + VaiTro.QuanLy;
    public const string BanVeDatVe = VaiTro.NhanVienBanVe + "," + VaiTro.QuanLy;
    public const string TraCuu = VaiTro.NhanVienBanVe + "," + VaiTro.NhanVienDieuHanh + "," + VaiTro.QuanLy;
    public const string BaoCao = VaiTro.QuanLy;
    public const string QuyDinh = VaiTro.QuanLy;
    public const string QuanTriTaiKhoan = VaiTro.QuanTriHeThong;

    public static IReadOnlyList<ChucNang> DanhSach { get; } =
    [
        new("Nhận lịch chuyến bay", NhanLichBay),
        new("Bán vé", BanVeDatVe),
        new("Ghi nhận đặt vé", BanVeDatVe),
        new("Tra cứu chuyến bay", TraCuu),
        new("Lập báo cáo", BaoCao),
        new("Thay đổi quy định", QuyDinh),
        new("Quản lý tài khoản, phân quyền", QuanTriTaiKhoan),
    ];

    public static bool DuocPhep(string? vaiTro, string nhomVaiTro) =>
        vaiTro is not null && nhomVaiTro.Split(',').Contains(vaiTro, StringComparer.Ordinal);

    public static string TenVaiTro(string vaiTro) => vaiTro switch
    {
        VaiTro.NhanVienBanVe => "Nhân viên bán vé",
        VaiTro.NhanVienDieuHanh => "Nhân viên điều hành",
        VaiTro.QuanLy => "Quản lý",
        VaiTro.QuanTriHeThong => "Quản trị hệ thống",
        _ => vaiTro,
    };
}

public sealed record ChucNang(string Ten, string NhomVaiTro);
