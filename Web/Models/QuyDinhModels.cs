using System.ComponentModel.DataAnnotations;
using AirlineBooking.Common.DTOs;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace AirlineBooking.Web.Models;

public sealed class ThamSoInputModel
{
    public string TenThamSo { get; set; } = "";

    public string Nhom { get; set; } = "";

    public string TenHienThi { get; set; } = "";

    public string DonVi { get; set; } = "";

    public string MienHopLe { get; set; } = "";

    public int GiaTriHienHanh { get; set; }

    public int GiaTriMoi { get; set; }

    public string RowVersionBase64 { get; set; } = "";
}

public sealed class BangQuyDinhViewModel
{
    public List<ThamSoInputModel> ThamSo { get; set; } = [];

    [BindNever]
    public IReadOnlyList<SanBayQuanLyDto> SanBay { get; set; } = [];

    [BindNever]
    public IReadOnlyList<HangVeQuanLyDto> HangVe { get; set; } = [];
}

public sealed class XacNhanThamSoViewModel
{
    public List<ThamSoInputModel> TatCaThamSo { get; set; } = [];

    [BindNever]
    public IReadOnlyList<ThayDoiThamSoTomTatDto> ThayDoi { get; set; } = [];
}

public sealed class SanBayFormModel
{
    public bool DangSua { get; set; }

    [Display(Name = "Mã sân bay")]
    [Required(ErrorMessage = "Nhập mã sân bay.")]
    public string? MaSanBay { get; set; }

    [Display(Name = "Tên sân bay")]
    [Required(ErrorMessage = "Nhập tên sân bay.")]
    [StringLength(100, ErrorMessage = "Tên sân bay tối đa 100 ký tự.")]
    public string? TenSanBay { get; set; }

    [Display(Name = "Thành phố")]
    [Required(ErrorMessage = "Nhập thành phố.")]
    [StringLength(100, ErrorMessage = "Thành phố tối đa 100 ký tự.")]
    public string? ThanhPho { get; set; }

    [Display(Name = "Đang hoạt động")]
    public bool TrangThai { get; set; } = true;

    public string? TenSanBayCu { get; set; }
    public string? ThanhPhoCu { get; set; }
    public bool? TrangThaiCu { get; set; }

    public YeuCauSanBayDto TaoYeuCau() => new(
        MaSanBay ?? "",
        TenSanBay ?? "",
        ThanhPho ?? "",
        TrangThai,
        TenSanBayCu,
        ThanhPhoCu,
        TrangThaiCu);
}

public sealed class HangVeFormModel
{
    public bool DangSua { get; set; }

    [Display(Name = "Mã hạng vé")]
    [Required(ErrorMessage = "Nhập mã hạng vé.")]
    public string? MaHangVe { get; set; }

    [Display(Name = "Tên hạng vé")]
    [Required(ErrorMessage = "Nhập tên hạng vé.")]
    [StringLength(50, ErrorMessage = "Tên hạng vé tối đa 50 ký tự.")]
    public string? TenHangVe { get; set; }

    [Display(Name = "Tỉ lệ đơn giá (%)")]
    [Required(ErrorMessage = "Nhập tỉ lệ đơn giá.")]
    public decimal? TiLeDonGia { get; set; }

    [Display(Name = "Đang hoạt động")]
    public bool TrangThai { get; set; } = true;

    public string? TenHangVeCu { get; set; }
    public decimal? TiLeDonGiaCu { get; set; }
    public bool? TrangThaiCu { get; set; }

    public YeuCauHangVeDto TaoYeuCau() => new(
        MaHangVe ?? "",
        TenHangVe ?? "",
        TiLeDonGia ?? 0,
        TrangThai,
        TenHangVeCu,
        TiLeDonGiaCu,
        TrangThaiCu);
}
