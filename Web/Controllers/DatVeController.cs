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
    public Task<IActionResult> Index([FromQuery] BoLocGiaoDich loc, [FromServices] IChonChuyenService doc, CancellationToken ct) =>
        ChonAsync(loc, doc, datTruoc: true, ct);

    [HttpPost("")]
    [GioiHanTaiKhoan(PhamViGioiHanTaiKhoan.TheoBuocGiaoDich)]
    public Task<IActionResult> TaoPhieu([FromForm] GiaoDichFormModel model, CancellationToken ct) =>
        GhiTaiQuayAsync(model, true, async nhom => (await datVe.DatNhomAsync(nhom, ct)).Select(p => p.MaPhieuDat).ToArray(),
            ma => RedirectToAction(nameof(TraCuuPhieu), new { maPhieuDat = ma }), ct);

    [HttpGet("phieu")]
    public async Task<IActionResult> TraCuuPhieu([FromQuery] string? maPhieuDat, CancellationToken ct) =>
        View(await TimPhieuAsync(datVe, maPhieuDat, ct));

    [HttpPost("phieu/tim-hanh-khach")]
    [GioiHanTaiKhoan(PhamViGioiHanTaiKhoan.ChuanBi)]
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

    [HttpGet("phieu/in")]
    public async Task<IActionResult> InPhieu(
        [FromQuery] string? maPhieuDat, [FromServices] IChonChuyenService doc, CancellationToken ct)
    {
        var phieu = await datVe.LayPhieuAsync(maPhieuDat ?? "", ct);
        ViewData[nameof(LichChungTu)] = await doc.DocLichPhieuDeInAsync(phieu, ct);
        return View(phieu);
    }

    [HttpGet("phieu/xac-nhan-huy")]
    public async Task<IActionResult> XacNhanHuy([FromQuery] string? maPhieuDat, CancellationToken ct)
    {
        var phieu = await datVe.LayPhieuAsync(maPhieuDat ?? "", ct);
        if (phieu.TrangThai != TrangThaiPhieuDat.DangCho)
        {
            throw new XungDotException("Phiếu không còn ở trạng thái chờ.");
        }

        await DocLichPhieuAsync(phieu, ct);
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
