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
    public TimChuyenModel? TimChuyen { get; set; }

    [BindNever]
    public IReadOnlyList<HangVeDto>? HangConGhe { get; set; }

    [BindNever]
    public ChuyenHangGiaoDichDto? ChuyenHang { get; set; }

    public string? YDinh { get; set; }
    public string? Buoc { get; set; }
    public string? MaHangGoiY { get; set; }
    public int SoKhach { get; set; } = 1;
    public string? ThanhToan { get; set; }
    public string? DaThu { get; set; }
    [BindNever] public decimal? DonGiaCu { get; set; }
    [BindNever] public bool DaDoiHang { get; set; }
    [BindNever] public bool XemLai { get; set; }
    [BindNever] public bool DatTruoc { get; set; }
    [BindNever] public DateTime? HanXuat { get; set; }
    [BindNever] public IReadOnlyList<YeuCauGiaoDichDto> Khach { get; set; } = [];

    public YeuCauGiaoDichDto TaoYeuCau() => new(MaChuyenBay!, MaHangVe!, HoTenHanhKhach, CMND, DienThoai);
}

public sealed record TraCuuPhieuModel(string? MaPhieuDat, PhieuDatChoDto? Phieu, string? MaVe = null)
{
    public IReadOnlyList<PhieuDatChoDto>? KetQuaTheoHanhKhach { get; init; }
}
