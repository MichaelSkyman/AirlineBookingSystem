using AirlineBooking.BLL.TaiKhoan;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.Loi;
using AirlineBooking.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AirlineBooking.Web.Controllers;

/// <summary>UC7 quản lý tài khoản, UC8 phân quyền.</summary>
[Authorize(Roles = PhanQuyen.QuanTriTaiKhoan)]
[Route("tai-khoan")]
public class TaiKhoanController(ITaiKhoanService service) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct) => View(await service.DanhSachAsync(ct));

    [HttpGet("tao")]
    public IActionResult Tao() => View(new TaoTaiKhoanModel());

    [HttpPost("tao")]
    public async Task<IActionResult> Tao(TaoTaiKhoanModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            await service.TaoAsync(model.TenDangNhap, model.HoTen, model.VaiTro, model.MatKhau, ct);
        }
        catch (NghiepVuException loi) when (loi is DuLieuKhongHopLeException or XungDotException)
        {
            return LoiTrenBieuMau(loi, model);
        }

        return ThanhCong("Đã tạo tài khoản.");
    }

    [HttpGet("{id:int}/sua")]
    public async Task<IActionResult> Sua(int id, CancellationToken ct)
    {
        var nguoiDung = await service.LayAsync(id, ct);
        return View(new SuaTaiKhoanModel
        {
            TenDangNhap = nguoiDung.TenDangNhap,
            HoTen = nguoiDung.HoTen,
            VaiTro = nguoiDung.VaiTro,
        });
    }

    [HttpPost("{id:int}/sua")]
    public async Task<IActionResult> Sua(int id, SuaTaiKhoanModel model, CancellationToken ct)
    {
        model.TenDangNhap = (await service.LayAsync(id, ct)).TenDangNhap;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            await service.SuaAsync(id, model.HoTen, model.VaiTro, ct);
        }
        catch (DuLieuKhongHopLeException loi)
        {
            return LoiTrenBieuMau(loi, model);
        }

        return ThanhCong("Đã lưu tài khoản.");
    }

    [HttpPost("{id:int}/trang-thai")]
    public async Task<IActionResult> TrangThai(int id, bool hoatDong, CancellationToken ct)
    {
        try
        {
            await service.DatTrangThaiAsync(id, hoatDong, ct);
        }
        catch (DuLieuKhongHopLeException loi)
        {
            TempData["Loi"] = loi.Message;
            return RedirectToAction(nameof(Index));
        }

        return ThanhCong(hoatDong ? "Đã mở khóa tài khoản." : "Đã khóa tài khoản.");
    }

    [HttpGet("{id:int}/mat-khau")]
    public async Task<IActionResult> MatKhau(int id, CancellationToken ct) =>
        View(new DatLaiMatKhauModel { TenDangNhap = (await service.LayAsync(id, ct)).TenDangNhap });

    [HttpPost("{id:int}/mat-khau")]
    public async Task<IActionResult> MatKhau(int id, DatLaiMatKhauModel model, CancellationToken ct)
    {
        model.TenDangNhap = (await service.LayAsync(id, ct)).TenDangNhap;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            await service.DatLaiMatKhauAsync(id, model.MatKhau, ct);
        }
        catch (DuLieuKhongHopLeException loi)
        {
            return LoiTrenBieuMau(loi, model);
        }

        return ThanhCong("Đã đặt lại mật khẩu.");
    }

    private ViewResult LoiTrenBieuMau(NghiepVuException loi, object model)
    {
        var truong = (loi as DuLieuKhongHopLeException)?.TenTruong ?? "";
        ModelState.AddModelError(truong, loi.MaQuyDinh is null ? loi.Message : $"{loi.Message} – {loi.MaQuyDinh}");
        Response.StatusCode = loi.MaHttp;
        return View(model);
    }

    private RedirectToActionResult ThanhCong(string thongBao)
    {
        TempData["ThongBao"] = thongBao;
        return RedirectToAction(nameof(Index));
    }
}
