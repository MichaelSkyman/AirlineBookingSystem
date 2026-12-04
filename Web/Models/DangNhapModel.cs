using System.ComponentModel.DataAnnotations;

namespace AirlineBooking.Web.Models;

public class DangNhapModel
{
    [Display(Name = "Tên đăng nhập")]
    [Required(ErrorMessage = "Nhập tên đăng nhập.")]
    public string? TenDangNhap { get; set; }

    [Display(Name = "Mật khẩu")]
    [Required(ErrorMessage = "Nhập mật khẩu.")]
    [DataType(DataType.Password)]
    public string? MatKhau { get; set; }

    public string? ReturnUrl { get; set; }
}
