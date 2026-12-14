using System.Data.Common;
using AirlineBooking.BLL.KhaiThacBay;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.Loi;
using AirlineBooking.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AirlineBooking.Web.Controllers;

/// <summary>4.1 Nhận lịch chuyến bay (BM1), Sửa và Xóa mềm lịch chưa phát sinh giao dịch.</summary>
[Authorize(Roles = PhanQuyen.NhanLichBay)]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
[Route("chuyen-bay")]
public sealed class ChuyenBayController(
    IChuyenBayService service,
    ILogger<ChuyenBayController> logger) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await service.DanhSachAsync(ct));

    [HttpGet("tao")]
    public async Task<IActionResult> Tao(CancellationToken ct)
    {
        var khoiTao = await service.KhoiTaoBm1Async(ct);
        var model = new ChuyenBayFormModel
        {
            DangSua = false,
            KhoiTao = khoiTao,
            HangVe = khoiTao.HangVeHoatDong
                .Select(h => new HangVeSoGheInputModel
                {
                    MaHangVe = h.MaHangVe,
                    TenHangVe = h.TenHangVe,
                    TiLeDonGia = h.TiLeDonGia,
                    SoGhe = 0,
                })
                .ToList(),
        };
        return View("BieuMau", model);
    }

    [HttpPost("tao")]
    public async Task<IActionResult> Tao([FromForm] ChuyenBayFormModel model, CancellationToken ct)
    {
        model.DangSua = false;
        if (ModelState.IsValid)
        {
            try
            {
                var ma = await service.TaoAsync(model.TaoYeuCau(), ct);
                TempData["ThongBao"] = $"Đã lưu lịch chuyến bay {ma}.";
                return RedirectToAction(nameof(Tao));
            }
            catch (NghiepVuException loi) when (loi is DuLieuKhongHopLeException or XungDotException)
            {
                GanLoi(loi);
            }
            catch (DbException ex)
            {
                logger.LogError(ex, "Lỗi CSDL khi lưu lịch chuyến bay.");
                ModelState.AddModelError("", "Không thể lưu, vui lòng thử lại – BR-1.8");
                Response.StatusCode = StatusCodes.Status500InternalServerError;
            }
        }
        else
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
        }

        await NapKhoiTaoChoFormAsync(model, ct);
        return View("BieuMau", model);
    }

    [HttpGet("kiem-tra-ma")]
    public async Task<IActionResult> KiemTraMa([FromQuery] string? maChuyenBay, CancellationToken ct)
    {
        var (hopLe, thongBao) = await service.KiemTraMaChuyenBayAsync(maChuyenBay, ct);
        return Json(new { hopLe, thongBao });
    }

    [HttpGet("{ma}/chi-tiet")]
    public async Task<IActionResult> ChiTiet(string ma, CancellationToken ct)
    {
        var maChuan = ChuanMa(ma);
        var chiTiet = await service.LayChiTietAsync(maChuan, ct);
        var khoiTao = await service.KhoiTaoBm1Async(ct);
        ViewBag.TenSanBay = khoiTao.SanBayHoatDong.ToDictionary(s => s.MaSanBay, s => s.TenSanBay);
        ViewBag.TenHangVe = khoiTao.HangVeHoatDong.ToDictionary(h => h.MaHangVe, h => h.TenHangVe);
        return View(chiTiet);
    }

    [HttpGet("{ma}/sua")]
    public async Task<IActionResult> Sua(string ma, CancellationToken ct)
    {
        var maChuan = ChuanMa(ma);
        var chiTiet = await service.LayChiTietAsync(maChuan, ct);
        if (!chiTiet.CoTheSuaXoa)
        {
            TempData["Loi"] = "Chuyến bay đã có vé hoặc phiếu đặt chỗ, không thể sửa (BR-1.7).";
            return RedirectToAction(nameof(ChiTiet), new { ma = chiTiet.ChuyenBay.MaChuyenBay });
        }

        var khoiTao = await service.KhoiTaoBm1Async(ct);
        var gheHienTai = chiTiet.HangVe.ToDictionary(x => x.MaHangVe, x => x.SoGhe, StringComparer.Ordinal);
        var model = new ChuyenBayFormModel
        {
            DangSua = true,
            MaChuyenBay = chiTiet.ChuyenBay.MaChuyenBay,
            DonGia = chiTiet.ChuyenBay.DonGia,
            MaSanBayDi = chiTiet.ChuyenBay.MaSanBayDi,
            MaSanBayDen = chiTiet.ChuyenBay.MaSanBayDen,
            NgayGioKhoiHanh = chiTiet.ChuyenBay.NgayGioKhoiHanh,
            ThoiGianBay = chiTiet.ChuyenBay.ThoiGianBay,
            KhoiTao = khoiTao,
            HangVe = khoiTao.HangVeHoatDong
                .Select(h => new HangVeSoGheInputModel
                {
                    MaHangVe = h.MaHangVe,
                    TenHangVe = h.TenHangVe,
                    TiLeDonGia = h.TiLeDonGia,
                    SoGhe = gheHienTai.GetValueOrDefault(h.MaHangVe, 0),
                })
                .ToList(),
            SanBayTrungGian = chiTiet.SanBayTrungGian
                .Select(tg => new SanBayTrungGianInputModel
                {
                    MaSanBay = tg.MaSanBay,
                    ThoiGianDung = tg.ThoiGianDung,
                    GhiChu = tg.GhiChu,
                })
                .ToList(),
        };
        return View("BieuMau", model);
    }

    [HttpPost("{ma}/sua")]
    public async Task<IActionResult> Sua(string ma, [FromForm] ChuyenBayFormModel model, CancellationToken ct)
    {
        var maChuan = ChuanMa(ma);
        model.DangSua = true;
        model.MaChuyenBay = maChuan;
        if (ModelState.IsValid)
        {
            try
            {
                await service.SuaAsync(maChuan, model.TaoYeuCau(), ct);
                TempData["ThongBao"] = $"Đã cập nhật lịch chuyến bay {maChuan}.";
                return RedirectToAction(nameof(ChiTiet), new { ma = maChuan });
            }
            catch (NghiepVuException loi) when (loi is DuLieuKhongHopLeException or XungDotException)
            {
                GanLoi(loi);
            }
            catch (DbException ex)
            {
                logger.LogError(ex, "Lỗi CSDL khi sửa lịch chuyến bay {Ma}.", maChuan);
                ModelState.AddModelError("", "Không thể lưu, vui lòng thử lại – BR-1.8");
                Response.StatusCode = StatusCodes.Status500InternalServerError;
            }
        }
        else
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
        }

        await NapKhoiTaoChoFormAsync(model, ct);
        return View("BieuMau", model);
    }

    [HttpPost("{ma}/xoa")]
    public async Task<IActionResult> Xoa(string ma, CancellationToken ct)
    {
        var maChuan = ChuanMa(ma);
        try
        {
            await service.XoaAsync(maChuan, ct);
            TempData["ThongBao"] = $"Đã xóa lịch chuyến bay {maChuan}.";
        }
        catch (NghiepVuException loi)
        {
            TempData["Loi"] = loi.MaQuyDinh is null ? loi.Message : $"{loi.Message} – {loi.MaQuyDinh}";
        }

        return RedirectToAction(nameof(Index));
    }

    private static string ChuanMa(string? ma) => (ma ?? "").Trim().ToUpperInvariant();

    private async Task NapKhoiTaoChoFormAsync(ChuyenBayFormModel model, CancellationToken ct)
    {
        var khoiTao = await service.KhoiTaoBm1Async(ct);
        model.KhoiTao = khoiTao;
        var gheDaNhap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in model.HangVe)
        {
            if (!string.IsNullOrWhiteSpace(item.MaHangVe))
            {
                gheDaNhap[item.MaHangVe.Trim()] = item.SoGhe;
            }
        }

        model.HangVe = khoiTao.HangVeHoatDong
            .Select(h => new HangVeSoGheInputModel
            {
                MaHangVe = h.MaHangVe,
                TenHangVe = h.TenHangVe,
                TiLeDonGia = h.TiLeDonGia,
                SoGhe = gheDaNhap.GetValueOrDefault(h.MaHangVe, 0),
            })
            .ToList();
    }

    private void GanLoi(NghiepVuException loi)
    {
        var truong = loi switch
        {
            DuLieuKhongHopLeException d => d.TenTruong ?? "",
            XungDotException when loi.MaQuyDinh == "BR-1.1" => nameof(ChuyenBayFormModel.MaChuyenBay),
            _ => "",
        };
        ModelState.AddModelError(truong, loi.MaQuyDinh is null ? loi.Message : $"{loi.Message} – {loi.MaQuyDinh}");
        Response.StatusCode = loi.MaHttp;
    }
}
