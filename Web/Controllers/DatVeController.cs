using AirlineBooking.BLL.GiaoDich;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.Enums;
using AirlineBooking.Common.Loi;
using AirlineBooking.Web.BaoMat;
using AirlineBooking.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AirlineBooking.Web.Controllers;

[Authorize(Roles = PhanQuyen.BanVeDatVe)]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
[TypeFilter(typeof(LoiGiaoDichFilter))]
[Route("dat-ve")]
public sealed class DatVeController(IDatVeService datVe, IBanVeService banVe) : GiaoDichControllerBase(banVe)
{
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] string? maChuyenBay, [FromQuery] string? maHangVe, CancellationToken ct)
    {
        var model = new GiaoDichFormModel { MaChuyenBay = maChuyenBay, MaHangVe = maHangVe };
        await NapChuyenHangAsync(model, ct);
        return View(model);
    }

    [HttpPost("")]
    [GioiHanTaiKhoan]
    public async Task<IActionResult> TaoPhieu([FromForm] GiaoDichFormModel model, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var phieu = await datVe.TaoPhieuAsync(model.TaoYeuCau(), ct);
                TempData["ThongBao"] = "Đã tạo phiếu đặt chỗ.";
                return RedirectToAction(nameof(TraCuuPhieu), new { maPhieuDat = phieu.MaPhieuDat });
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

        await NapChuyenHangAsync(model, ct);
        return View(nameof(Index), model);
    }

    [HttpGet("phieu")]
    public async Task<IActionResult> TraCuuPhieu([FromQuery] string? maPhieuDat, CancellationToken ct) =>
        View(await TimPhieuAsync(datVe, maPhieuDat, ct));

    [HttpPost("phieu/tim-hanh-khach")]
    [GioiHanTaiKhoan]
    public async Task<IActionResult> TimTheoHanhKhach([FromForm] string? cmnd, [FromForm] string? dienThoai, CancellationToken ct)
    {
        var model = new TraCuuPhieuModel(null, null);
        try
        {
            model = model with { KetQuaTheoHanhKhach = await datVe.TimTheoHanhKhachAsync(cmnd, dienThoai, ct) };
        }
        catch (DuLieuKhongHopLeException loi)
        {
            GanLoi(loi);
        }
        return View(nameof(TraCuuPhieu), model);
    }

    [HttpGet("phieu/xac-nhan-huy")]
    public async Task<IActionResult> XacNhanHuy([FromQuery] string? maPhieuDat, CancellationToken ct)
    {
        var phieu = await datVe.LayPhieuAsync(maPhieuDat ?? "", ct);
        if (phieu.TrangThai != TrangThaiPhieuDat.DangCho)
        {
            throw new XungDotException("Phiếu không còn ở trạng thái chờ.");
        }

        return View(phieu);
    }

    [HttpPost("phieu/huy")]
    public async Task<IActionResult> HuyPhieu([FromForm] string? maPhieuDat, CancellationToken ct)
    {
        await datVe.HuyPhieuAsync(maPhieuDat ?? "", ct);
        TempData["ThongBao"] = "Đã hủy phiếu đặt chỗ.";
        return RedirectToAction(nameof(TraCuuPhieu), new { maPhieuDat });
    }
}
