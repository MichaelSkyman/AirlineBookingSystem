using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace AirlineBooking.Web.Models;

public class SuaTaiKhoanModel
{
    [Display(Name = "Tên đăng nhập")]
    [ValidateNever]
    public string TenDangNhap { get; set; } = "";

    [Display(Name = "Họ tên")]
    [Required(ErrorMessage = "Nhập họ tên.")]
    [StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự.")]
    public string? HoTen { get; set; }

    [Display(Name = "Vai trò")]
    [Required(ErrorMessage = "Chọn vai trò.")]
    public string? VaiTro { get; set; }
}

public class TaoTaiKhoanModel
{
    [Display(Name = "Tên đăng nhập")]
    [Required(ErrorMessage = "Nhập tên đăng nhập.")]
    public string? TenDangNhap { get; set; }

    [Display(Name = "Họ tên")]
    [Required(ErrorMessage = "Nhập họ tên.")]
    [StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự.")]
    public string? HoTen { get; set; }

    [Display(Name = "Vai trò")]
    [Required(ErrorMessage = "Chọn vai trò.")]
    public string? VaiTro { get; set; }

    [Display(Name = "Mật khẩu")]
    [Required(ErrorMessage = "Nhập mật khẩu.")]
    [DataType(DataType.Password)]
    public string? MatKhau { get; set; }

    [Display(Name = "Nhập lại mật khẩu")]
    [Required(ErrorMessage = "Nhập lại mật khẩu.")]
    [DataType(DataType.Password)]
    [Compare(nameof(MatKhau), ErrorMessage = "Mật khẩu nhập lại không khớp.")]
    public string? NhapLai { get; set; }
}

public class DatLaiMatKhauModel
{
    [ValidateNever]
    public string TenDangNhap { get; set; } = "";

    [Display(Name = "Mật khẩu mới")]
    [Required(ErrorMessage = "Nhập mật khẩu mới.")]
    [DataType(DataType.Password)]
    public string? MatKhau { get; set; }

    [Display(Name = "Nhập lại mật khẩu")]
    [Required(ErrorMessage = "Nhập lại mật khẩu.")]
    [DataType(DataType.Password)]
    [Compare(nameof(MatKhau), ErrorMessage = "Mật khẩu nhập lại không khớp.")]
    public string? NhapLai { get; set; }
}
