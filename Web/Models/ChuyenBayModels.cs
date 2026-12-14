using System.ComponentModel.DataAnnotations;
using AirlineBooking.Common.DTOs;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace AirlineBooking.Web.Models;

public sealed class HangVeSoGheInputModel
{
    public string MaHangVe { get; set; } = "";

    public string TenHangVe { get; set; } = "";

    public decimal TiLeDonGia { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Số ghế phải ≥ 0.")]
    public int SoGhe { get; set; }
}

public sealed class SanBayTrungGianInputModel
{
    public string MaSanBay { get; set; } = "";

    [Range(1, 1440, ErrorMessage = "Thời gian dừng phải > 0.")]
    public int ThoiGianDung { get; set; }

    [StringLength(255, ErrorMessage = "Ghi chú tối đa 255 ký tự.")]
    public string? GhiChu { get; set; }
}

public sealed class ChuyenBayFormModel
{
    public bool DangSua { get; set; }

    [Display(Name = "Mã chuyến bay")]
    [Required(ErrorMessage = "Nhập mã chuyến bay.")]
    public string? MaChuyenBay { get; set; }

    [Display(Name = "Đơn giá vé (VNĐ)")]
    [Required(ErrorMessage = "Nhập giá vé.")]
    public decimal? DonGia { get; set; }

    [Display(Name = "Sân bay đi")]
    [Required(ErrorMessage = "Chọn sân bay đi.")]
    public string? MaSanBayDi { get; set; }

    [Display(Name = "Sân bay đến")]
    [Required(ErrorMessage = "Chọn sân bay đến.")]
    public string? MaSanBayDen { get; set; }

    [Display(Name = "Ngày – giờ khởi hành")]
    [Required(ErrorMessage = "Chọn ngày – giờ khởi hành.")]
    public DateTime? NgayGioKhoiHanh { get; set; }

    [Display(Name = "Thời gian bay (phút)")]
    [Required(ErrorMessage = "Nhập thời gian bay.")]
    public int? ThoiGianBay { get; set; }

    public List<HangVeSoGheInputModel> HangVe { get; set; } = [];

    public List<SanBayTrungGianInputModel> SanBayTrungGian { get; set; } = [];

    [BindNever]
    public DuLieuKhoiTaoBm1Dto? KhoiTao { get; set; }

    public YeuCauLuuChuyenBayDto TaoYeuCau() => new(
        MaChuyenBay ?? "",
        MaSanBayDi ?? "",
        MaSanBayDen ?? "",
        NgayGioKhoiHanh ?? default,
        ThoiGianBay ?? 0,
        DonGia ?? 0,
        HangVe.Select(h => new HangVeSoGheYeuCauDto(h.MaHangVe, h.SoGhe)).ToList(),
        SanBayTrungGian
            .Where(s => !string.IsNullOrWhiteSpace(s.MaSanBay) || s.ThoiGianDung > 0 || !string.IsNullOrWhiteSpace(s.GhiChu))
            .Select(s => new SanBayTrungGianYeuCauDto(s.MaSanBay, s.ThoiGianDung, s.GhiChu))
            .ToList());
}
