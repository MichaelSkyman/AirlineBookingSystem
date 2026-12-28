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
    public Task<IActionResult> Index([FromQuery] BoLocGiaoDich loc, [FromServices] IChonChuyenService doc, CancellationToken ct) =>
        ChonAsync(loc, doc, datTruoc: false, ct);

    [HttpPost("")]
    [GioiHanTaiKhoan(PhamViGioiHanTaiKhoan.TheoBuocGiaoDich)]
    public Task<IActionResult> BanTrucTiep([FromForm] GiaoDichFormModel model, CancellationToken ct) =>
        GhiTaiQuayAsync(model, false, async nhom => (await BanVe.BanNhomAsync(nhom, ct)).Select(v => v.MaVe).ToArray(),
            ma => RedirectToAction(nameof(ChiTiet), new { maVe = ma }), ct);

    [HttpGet("phieu")]
    public async Task<IActionResult> TraCuuPhieu([FromQuery] string? maPhieuDat, CancellationToken ct) =>
        View(await TimPhieuAsync(datVe, maPhieuDat, ct));

    [HttpPost("phieu/xuat")]
    [GioiHanTaiKhoan]
    public async Task<IActionResult> XuatTuPhieu([FromForm] string? maPhieuDat, [FromForm] string? thanhToan, [FromForm] string? daThu, CancellationToken ct)
    {
        if (daThu != "co" || maPhieuDat == null || Request.Form["DauPhieu"] != Kho.DauPhieu(User,maPhieuDat)
            || Request.Form.Any(x => x.Value.Count != 1))
            throw new DuLieuKhongHopLeException("Cần xác nhận thanh toán tại quầy.");
        var ve = await BanVe.XuatTaiQuayAsync(maPhieuDat ?? "", thanhToan ?? "", ct);
        TempData["ThongBao"] = "Đã xuất vé từ phiếu đặt chỗ.";
        return RedirectToAction(nameof(ChiTiet), new { maVe = ve.MaVe });
    }

    [HttpGet("chi-tiet")]
    public async Task<IActionResult> ChiTiet([FromQuery] string? maVe, CancellationToken ct) =>
        await HienVeAsync(maVe, ct);

    private async Task<IActionResult> HienVeAsync(string? maVe, CancellationToken ct)
    {
        var ve = await BanVe.LayVeAsync(maVe ?? "", ct);
        ViewData[nameof(LichChungTu)] = await HttpContext.RequestServices.GetRequiredService<IChonChuyenService>()
            .DocLichVeAsync(ve.MaChuyenBay, ve.MaHangVe, ct);
        return View(ve);
    }

    [HttpGet("in")]
    public async Task<IActionResult> In([FromQuery] string? maVe, CancellationToken ct) =>
        await HienVeAsync(maVe, ct);
}
