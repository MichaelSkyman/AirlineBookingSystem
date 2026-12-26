using System.ComponentModel.DataAnnotations;
using AirlineBooking.Common.DTOs;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace AirlineBooking.Web.Models;

public sealed class GiaoDichFormModel
{
    [Display(Name = "Mã chuyến bay")]
    [Required(ErrorMessage = "Nhập mã chuyến bay.")]
    public string? MaChuyenBay { get; set; }

    [Display(Name = "Mã hạng vé")]
    [Required(ErrorMessage = "Nhập mã hạng vé.")]
    public string? MaHangVe { get; set; }

    [Display(Name = "Họ tên hành khách")]
    [Required(ErrorMessage = "Nhập họ tên hành khách.")]
    public string? HoTenHanhKhach { get; set; }

    [Display(Name = "CMND/CCCD")]
    [Required(ErrorMessage = "Nhập CMND/CCCD.")]
    public string? CMND { get; set; }

    [Display(Name = "Điện thoại")]
    [Required(ErrorMessage = "Nhập số điện thoại.")]
    public string? DienThoai { get; set; }

    [BindNever]
    public ChuyenHangGiaoDichDto? ChuyenHang { get; set; }

    [BindNever]
    public IReadOnlyList<HangVeConGheDto> HangVeGoiY { get; set; } = [];

    public YeuCauGiaoDichDto TaoYeuCau() => new(MaChuyenBay!, MaHangVe!, HoTenHanhKhach, CMND, DienThoai);
}

public sealed record TraCuuPhieuModel(string? MaPhieuDat, PhieuDatChoDto? Phieu)
{
    public IReadOnlyList<PhieuDatChoDto>? KetQuaTheoHanhKhach { get; init; }
}
