using AirlineBooking.BLL.BaoCao;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.Enums;
using AirlineBooking.Common.Loi;
using AirlineBooking.Common.ThoiGian;
using AirlineBooking.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AirlineBooking.Web.Controllers;

/// <summary>4.5 Lập báo cáo doanh thu tháng/năm (BM5.1, BM5.2).</summary>
[Authorize(Roles = PhanQuyen.BaoCao)]
[Route("bao-cao")]
public class BaoCaoController(IBaoCaoService service, IDongHo dongHo) : Controller
{
    private const string LoaiExcel = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private const string LoaiPdf = "application/pdf";

    [HttpGet("")]
    public async Task<IActionResult> Index(
        LoaiBaoCao loai = LoaiBaoCao.TheoThang,
        int? thang = null,
        int? nam = null,
        CancellationToken ct = default)
    {
        var homNay = dongHo.HomNay;
        var thangChon = thang ?? homNay.Month;
        var namChon = nam ?? homNay.Year;

        var vm = new BaoCaoViewModel
        {
            Loai = loai,
            Thang = thangChon,
            Nam = namChon,
        };

        try
        {
            KiemTraLoai(loai);
            if (!ModelState.IsValid) return View(vm);
            if (loai == LoaiBaoCao.TheoNam)
            {
                vm.BaoCaoNam = await service.LapBaoCaoNamAsync(namChon, ct);
            }
            else
            {
                vm.BaoCaoThang = await service.LapBaoCaoThangAsync(thangChon, namChon, ct);
            }
        }
        catch (DuLieuKhongHopLeException loi)
        {
            ModelState.AddModelError(loi.TenTruong ?? string.Empty,
                loi.MaQuyDinh is null ? loi.Message : $"{loi.Message} – {loi.MaQuyDinh}");
        }

        return View(vm);
    }

    [HttpGet("xuat-excel")]
    public async Task<IActionResult> XuatExcel(
        LoaiBaoCao loai = LoaiBaoCao.TheoThang,
        int? thang = null,
        int? nam = null,
        CancellationToken ct = default)
    {
        KiemTraLoai(loai);
        if (!ModelState.IsValid) return BadRequest("Kỳ báo cáo không hợp lệ.");
        var homNay = dongHo.HomNay;
        var thangChon = thang ?? homNay.Month;
        var namChon = nam ?? homNay.Year;

        if (loai == LoaiBaoCao.TheoNam)
        {
            var noiDung = await service.XuatBaoCaoNamExcelAsync(namChon, ct);
            return File(noiDung, LoaiExcel, $"BaoCao_DoanhThu_Nam_{namChon}.xlsx");
        }

        var noiDungThang = await service.XuatBaoCaoThangExcelAsync(thangChon, namChon, ct);
        return File(noiDungThang, LoaiExcel, $"BaoCao_DoanhThu_Thang_{thangChon:00}_{namChon}.xlsx");
    }

    [HttpGet("xuat-pdf")]
    public async Task<IActionResult> XuatPdf(
        LoaiBaoCao loai = LoaiBaoCao.TheoThang,
        int? thang = null,
        int? nam = null,
        CancellationToken ct = default)
    {
        KiemTraLoai(loai);
        if (!ModelState.IsValid) return BadRequest("Kỳ báo cáo không hợp lệ.");
        var homNay = dongHo.HomNay;
        var thangChon = thang ?? homNay.Month;
        var namChon = nam ?? homNay.Year;

        if (loai == LoaiBaoCao.TheoNam)
        {
            var noiDung = await service.XuatBaoCaoNamPdfAsync(namChon, ct);
            return File(noiDung, LoaiPdf, $"BaoCao_DoanhThu_Nam_{namChon}.pdf");
        }

        var noiDungThang = await service.XuatBaoCaoThangPdfAsync(thangChon, namChon, ct);
        return File(noiDungThang, LoaiPdf, $"BaoCao_DoanhThu_Thang_{thangChon:00}_{namChon}.pdf");
    }

    private static void KiemTraLoai(LoaiBaoCao loai)
    {
        if (!Enum.IsDefined(loai))
            throw new DuLieuKhongHopLeException("Loại báo cáo không hợp lệ.", tenTruong: "Loai");
    }
}
