using AirlineBooking.BLL.GiaoDich;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.Loi;
using AirlineBooking.Web.BaoMat;
using AirlineBooking.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AirlineBooking.Web.Controllers;

[Authorize(Roles = PhanQuyen.BanVeDatVe)]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
[TypeFilter(typeof(LoiGiaoDichFilter))]
[Route("ban-ve")]
public sealed class BanVeController(IBanVeService banVe, IDatVeService datVe) : GiaoDichControllerBase(banVe)
{
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] string? maChuyenBay, [FromQuery] string? maHangVe, CancellationToken ct)
    {
        var model = new GiaoDichFormModel { MaChuyenBay = maChuyenBay, MaHangVe = maHangVe };
        await NapChuyenHangVaGoiYAsync(model, ct);
        return View(model);
    }

    [HttpPost("")]
    [GioiHanTaiKhoan]
    public async Task<IActionResult> BanTrucTiep([FromForm] GiaoDichFormModel model, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var ve = await BanVe.BanTrucTiepAsync(model.TaoYeuCau(), ct);
                TempData["ThongBao"] = "Đã lưu vé.";
                return RedirectToAction(nameof(ChiTiet), new { maVe = ve.MaVe });
            }
            catch (NghiepVuException loi) when (loi is DuLieuKhongHopLeException or KhongTimThayException or XungDotException)
            {
                GanLoi(loi);
            }
        }
        else
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
        }

        await NapChuyenHangVaGoiYAsync(model, ct);
        return View(nameof(Index), model);
    }

    private async Task NapChuyenHangVaGoiYAsync(GiaoDichFormModel model, CancellationToken ct)
    {
        await NapChuyenHangAsync(model, ct);
        if (model.ChuyenHang is { SoGheTrong: <= 0 } cap)
        {
            model.HangVeGoiY = await BanVe.GoiYHangConGheAsync(cap.MaChuyenBay, cap.MaHangVe, ct);
        }
    }

    [HttpGet("phieu")]
    public async Task<IActionResult> TraCuuPhieu([FromQuery] string? maPhieuDat, CancellationToken ct) =>
        View(await TimPhieuAsync(datVe, maPhieuDat, ct));

    [HttpPost("phieu/xuat")]
    [GioiHanTaiKhoan]
    public async Task<IActionResult> XuatTuPhieu([FromForm] string? maPhieuDat, CancellationToken ct)
    {
        var ve = await BanVe.XuatTuPhieuAsync(maPhieuDat ?? "", ct);
        TempData["ThongBao"] = "Đã xuất vé từ phiếu đặt chỗ.";
        return RedirectToAction(nameof(ChiTiet), new { maVe = ve.MaVe });
    }

    [HttpGet("chi-tiet")]
    public async Task<IActionResult> ChiTiet([FromQuery] string? maVe, CancellationToken ct) =>
        View(await BanVe.LayVeAsync(maVe ?? "", ct));

    [HttpGet("in")]
    public async Task<IActionResult> In([FromQuery] string? maVe, CancellationToken ct) =>
        View(await BanVe.LayVeAsync(maVe ?? "", ct));
}
