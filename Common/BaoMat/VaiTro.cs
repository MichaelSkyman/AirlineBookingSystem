namespace AirlineBooking.Common.BaoMat;

/// <summary>Giá trị phải khớp ràng buộc CK_NGUOIDUNG_VaiTro trong CSDL.</summary>
public static class VaiTro
{
    public const string NhanVienBanVe = "NhanVienBanVe";
    public const string NhanVienDieuHanh = "NhanVienDieuHanh";
    public const string QuanLy = "QuanLy";
    public const string QuanTriHeThong = "QuanTriHeThong";

    public static IReadOnlyList<string> TatCa { get; } =
        [NhanVienBanVe, NhanVienDieuHanh, QuanLy, QuanTriHeThong];
}
