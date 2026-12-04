using AirlineBooking.BLL.XacThuc;
using AirlineBooking.Web.BaoMat;
using AirlineBooking.Web.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AirlineBooking.Web.Controllers;

/// <summary>UC0 đăng nhập, đăng xuất.</summary>
public class XacThucController(IDangNhapService dangNhap) : Controller
{
    [AllowAnonymous]
    [HttpGet("/dang-nhap")]
    public IActionResult DangNhap(string? returnUrl = null) =>
        User.Identity?.IsAuthenticated == true
            ? RedirectToAction("Index", "Home")
            : View(new DangNhapModel { ReturnUrl = returnUrl });

    [AllowAnonymous]
    [HttpPost("/dang-nhap")]
    public async Task<IActionResult> DangNhap(DangNhapModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var ketQua = await dangNhap.DangNhapAsync(model.TenDangNhap, model.MatKhau, ct);
        if (ketQua.TrangThai != TrangThaiDangNhap.ThanhCong)
        {
            ModelState.AddModelError("", ThongBao(ketQua));
            model.MatKhau = null;
            return View(model);
        }

        HttpContext.Session.Clear();
        await HttpContext.SignInAsync(CookieDangNhap.TaoPrincipal(ketQua.NguoiDung!, ketQua.DauPhien!));
        return Url.IsLocalUrl(model.ReturnUrl)
            ? LocalRedirect(model.ReturnUrl!)
            : RedirectToAction("Index", "Home");
    }

    [HttpPost("/dang-xuat")]
    public async Task<IActionResult> DangXuat(CancellationToken ct)
    {
        await dangNhap.GhiDangXuatAsync(ct);
        HttpContext.Session.Clear();
        await HttpContext.SignOutAsync();
        return RedirectToAction(nameof(DangNhap));
    }

    private static string ThongBao(KetQuaDangNhap ketQua)
    {
        if (ketQua.TrangThai != TrangThaiDangNhap.TamKhoa)
        {
            return "Tên đăng nhập hoặc mật khẩu không đúng.";
        }

        var phut = Math.Max(1, (int)Math.Ceiling(ketQua.ConLai.TotalMinutes));
        return $"Đăng nhập tạm khóa do nhập sai nhiều lần. Vui lòng thử lại sau {phut} phút.";
    }
}
