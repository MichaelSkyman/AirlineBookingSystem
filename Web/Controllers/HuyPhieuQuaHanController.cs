using AirlineBooking.BLL.GiaoDich;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AirlineBooking.Web.Controllers;

[Authorize(Roles = HuyPhieuQuaHanService.VaiTroDuocQuet)]
[Route("huy-phieu-qua-han")]
public sealed class HuyPhieuQuaHanController(HuyPhieuQuaHanService service) : Controller
{
    [HttpPost("quet")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Quet(CancellationToken ct)
    {
        var soPhieu = await service.QuetAsync(ct);
        TempData["ThongBao"] = soPhieu == 0
            ? "Không có phiếu đặt chỗ quá hạn cần hủy."
            : $"Đã hủy {soPhieu} phiếu đặt chỗ quá hạn.";

        return RedirectToAction(nameof(HomeController.Index), "Home");
    }
}
