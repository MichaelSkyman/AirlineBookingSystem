using AirlineBooking.BLL.QuyDinh;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Loi;
using AirlineBooking.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AirlineBooking.Web.Controllers;

/// <summary>4.6 Thay đổi quy định (QĐ6): tham số THAMSO, danh mục SANBAY và HANGVE.</summary>
[Authorize(Roles = PhanQuyen.QuyDinh)]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
[Route("quy-dinh")]
public sealed class QuyDinhController(IQuyDinhService service) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await TaoBangModelAsync(ct));

    [HttpPost("tham-so/xem-truoc")]
    public async Task<IActionResult> XemTruocThamSo(
        [FromForm] BangQuyDinhViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            var bang = await TaoBangModelGiuGiaTriAsync(model.ThamSo, ct);
            return View(nameof(Index), bang);
        }

        var danhSach = ChuyenSangYeuCau(model.ThamSo);
        try
        {
            var thayDoi = await service.XemTruocThayDoiThamSoAsync(danhSach, ct);
            if (thayDoi.Count == 0)
            {
                TempData["ThongBao"] = "Không có thay đổi tham số nào.";
                return RedirectToAction(nameof(Index));
            }

            var tatCa = await TaoDanhSachThamSoInputAsync(model.ThamSo, ct);
            return View("XacNhanThamSo", new XacNhanThamSoViewModel
            {
                TatCaThamSo = tatCa,
                ThayDoi = thayDoi,
            });
        }
        catch (XungDotException loi)
        {
            var moiNhat = await TaoBangModelAsync(ct);
            ModelState.Clear();
            GanLoi(loi, null);
            return View(nameof(Index), moiNhat);
        }
        catch (DuLieuKhongHopLeException loi)
        {
            var bang = await TaoBangModelGiuGiaTriAsync(model.ThamSo, ct);
            var index = bang.ThamSo.FindIndex(x => x.TenThamSo == loi.TenTruong);
            var key = index >= 0 ? $"ThamSo[{index}].GiaTriMoi" : "";
            GanLoi(loi, key);
            return View(nameof(Index), bang);
        }
    }

    [HttpPost("tham-so/xac-nhan")]
    public async Task<IActionResult> XacNhanThamSo(
        [FromForm] XacNhanThamSoViewModel model, CancellationToken ct)
    {
        try
        {
            await service.CapNhatThamSoAsync(ChuyenSangYeuCau(model.TatCaThamSo), ct);
            TempData["ThongBao"] = "Đã cập nhật quy định.";
            return RedirectToAction(nameof(Index));
        }
        catch (NghiepVuException loi) when (loi is DuLieuKhongHopLeException or XungDotException)
        {
            var moiNhat = await TaoBangModelAsync(ct);
            ModelState.Clear();
            GanLoi(loi, null);
            return View(nameof(Index), moiNhat);
        }
    }

    [HttpGet("san-bay/tao")]
    public IActionResult TaoSanBay() => View("SanBay", new SanBayFormModel { DangSua = false, TrangThai = true });

    [HttpPost("san-bay/tao")]
    public async Task<IActionResult> TaoSanBay([FromForm] SanBayFormModel model, CancellationToken ct)
    {
        model.DangSua = false;
        if (!ModelState.IsValid)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return View("SanBay", model);
        }

        try
        {
            await service.ThemSanBayAsync(model.TaoYeuCau(), ct);
            TempData["ThongBao"] = "Đã cập nhật quy định.";
            return RedirectToAction(nameof(Index));
        }
        catch (NghiepVuException loi) when (loi is DuLieuKhongHopLeException or XungDotException)
        {
            GanLoi(loi, (loi as DuLieuKhongHopLeException)?.TenTruong);
            return View("SanBay", model);
        }
    }

    [HttpGet("san-bay/{ma}/sua")]
    public async Task<IActionResult> SuaSanBay(string ma, CancellationToken ct)
    {
        var sb = await service.LaySanBayAsync(ChuanMa(ma), ct);
        return View("SanBay", new SanBayFormModel
        {
            DangSua = true,
            MaSanBay = sb.MaSanBay,
            TenSanBay = sb.TenSanBay,
            ThanhPho = sb.ThanhPho,
            TrangThai = sb.TrangThai,
            TenSanBayCu = sb.TenSanBay,
            ThanhPhoCu = sb.ThanhPho,
            TrangThaiCu = sb.TrangThai,
        });
    }

    [HttpPost("san-bay/{ma}/sua")]
    public async Task<IActionResult> SuaSanBay(string ma, [FromForm] SanBayFormModel model, CancellationToken ct)
    {
        var maChuan = ChuanMa(ma);
        model.DangSua = true;
        model.MaSanBay = maChuan;
        if (!ModelState.IsValid)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return View("SanBay", model);
        }

        try
        {
            await service.SuaSanBayAsync(model.TaoYeuCau(), ct);
            TempData["ThongBao"] = "Đã cập nhật quy định.";
            return RedirectToAction(nameof(Index));
        }
        catch (NghiepVuException loi) when (loi is DuLieuKhongHopLeException or XungDotException)
        {
            if (loi is XungDotException && loi.MaQuyDinh == "BR-6.6")
            {
                var moiNhat = await service.LaySanBayAsync(maChuan, ct);
                ModelState.Clear();
                model.TenSanBay = moiNhat.TenSanBay;
                model.ThanhPho = moiNhat.ThanhPho;
                model.TrangThai = moiNhat.TrangThai;
                model.TenSanBayCu = moiNhat.TenSanBay;
                model.ThanhPhoCu = moiNhat.ThanhPho;
                model.TrangThaiCu = moiNhat.TrangThai;
            }

            GanLoi(loi, (loi as DuLieuKhongHopLeException)?.TenTruong);
            return View("SanBay", model);
        }
    }

    [HttpPost("san-bay/{ma}/trang-thai")]
    public async Task<IActionResult> TrangThaiSanBay(
        string ma, [FromForm] bool hoatDong, [FromForm] bool? trangThaiCu, CancellationToken ct)
    {
        try
        {
            await service.DatTrangThaiSanBayAsync(ChuanMa(ma), hoatDong, trangThaiCu, ct);
            TempData["ThongBao"] = "Đã cập nhật quy định.";
        }
        catch (NghiepVuException loi)
        {
            TempData["Loi"] = loi.MaQuyDinh is null ? loi.Message : $"{loi.Message} – {loi.MaQuyDinh}";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost("san-bay/{ma}/xoa")]
    public async Task<IActionResult> XoaSanBay(string ma, CancellationToken ct)
    {
        var maChuan = ChuanMa(ma);
        try
        {
            await service.XoaSanBayAsync(maChuan, ct);
            TempData["ThongBao"] = $"Đã xóa sân bay {maChuan}.";
        }
        catch (NghiepVuException loi)
        {
            TempData["Loi"] = loi.MaQuyDinh is null ? loi.Message : $"{loi.Message} – {loi.MaQuyDinh}";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet("hang-ve/tao")]
    public IActionResult TaoHangVe() => View("HangVe", new HangVeFormModel { DangSua = false, TrangThai = true });

    [HttpPost("hang-ve/tao")]
    public async Task<IActionResult> TaoHangVe([FromForm] HangVeFormModel model, CancellationToken ct)
    {
        model.DangSua = false;
        if (!ModelState.IsValid)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return View("HangVe", model);
        }

        try
        {
            await service.ThemHangVeAsync(model.TaoYeuCau(), ct);
            TempData["ThongBao"] = "Đã cập nhật quy định.";
            return RedirectToAction(nameof(Index));
        }
        catch (NghiepVuException loi) when (loi is DuLieuKhongHopLeException or XungDotException)
        {
            GanLoi(loi, (loi as DuLieuKhongHopLeException)?.TenTruong);
            return View("HangVe", model);
        }
    }

    [HttpGet("hang-ve/{ma}/sua")]
    public async Task<IActionResult> SuaHangVe(string ma, CancellationToken ct)
    {
        var hv = await service.LayHangVeAsync(ChuanMa(ma), ct);
        return View("HangVe", new HangVeFormModel
        {
            DangSua = true,
            MaHangVe = hv.MaHangVe,
            TenHangVe = hv.TenHangVe,
            TiLeDonGia = hv.TiLeDonGia,
            TrangThai = hv.TrangThai,
            TenHangVeCu = hv.TenHangVe,
            TiLeDonGiaCu = hv.TiLeDonGia,
            TrangThaiCu = hv.TrangThai,
        });
    }

    [HttpPost("hang-ve/{ma}/sua")]
    public async Task<IActionResult> SuaHangVe(string ma, [FromForm] HangVeFormModel model, CancellationToken ct)
    {
        var maChuan = ChuanMa(ma);
        model.DangSua = true;
        model.MaHangVe = maChuan;
        if (!ModelState.IsValid)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return View("HangVe", model);
        }

        try
        {
            await service.SuaHangVeAsync(model.TaoYeuCau(), ct);
            TempData["ThongBao"] = "Đã cập nhật quy định.";
            return RedirectToAction(nameof(Index));
        }
        catch (NghiepVuException loi) when (loi is DuLieuKhongHopLeException or XungDotException)
        {
            if (loi is XungDotException && loi.MaQuyDinh == "BR-6.6")
            {
                var moiNhat = await service.LayHangVeAsync(maChuan, ct);
                ModelState.Clear();
                model.TenHangVe = moiNhat.TenHangVe;
                model.TiLeDonGia = moiNhat.TiLeDonGia;
                model.TrangThai = moiNhat.TrangThai;
                model.TenHangVeCu = moiNhat.TenHangVe;
                model.TiLeDonGiaCu = moiNhat.TiLeDonGia;
                model.TrangThaiCu = moiNhat.TrangThai;
            }

            GanLoi(loi, (loi as DuLieuKhongHopLeException)?.TenTruong);
            return View("HangVe", model);
        }
    }

    [HttpPost("hang-ve/{ma}/trang-thai")]
    public async Task<IActionResult> TrangThaiHangVe(
        string ma, [FromForm] bool hoatDong, [FromForm] bool? trangThaiCu, CancellationToken ct)
    {
        try
        {
            await service.DatTrangThaiHangVeAsync(ChuanMa(ma), hoatDong, trangThaiCu, ct);
            TempData["ThongBao"] = "Đã cập nhật quy định.";
        }
        catch (NghiepVuException loi)
        {
            TempData["Loi"] = loi.MaQuyDinh is null ? loi.Message : $"{loi.Message} – {loi.MaQuyDinh}";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost("hang-ve/{ma}/xoa")]
    public async Task<IActionResult> XoaHangVe(string ma, CancellationToken ct)
    {
        var maChuan = ChuanMa(ma);
        try
        {
            await service.XoaHangVeAsync(maChuan, ct);
            TempData["ThongBao"] = $"Đã xóa hạng vé {maChuan}.";
        }
        catch (NghiepVuException loi)
        {
            TempData["Loi"] = loi.MaQuyDinh is null ? loi.Message : $"{loi.Message} – {loi.MaQuyDinh}";
        }

        return RedirectToAction(nameof(Index));
    }

    private static string ChuanMa(string? ma) => (ma ?? "").Trim().ToUpperInvariant();

    private async Task<BangQuyDinhViewModel> TaoBangModelAsync(CancellationToken ct)
    {
        var bang = await service.LayBangQuyDinhAsync(ct);
        return new BangQuyDinhViewModel
        {
            ThamSo = bang.ThamSo.Select(t =>
            {
                var meta = DanhMucThamSoMeta.Lay(t.TenThamSo);
                return new ThamSoInputModel
                {
                    TenThamSo = t.TenThamSo,
                    Nhom = meta.Nhom,
                    TenHienThi = meta.TenHienThi,
                    DonVi = meta.DonVi,
                    MienHopLe = meta.MienHopLe,
                    GiaTriHienHanh = t.GiaTri,
                    GiaTriMoi = t.GiaTri,
                    RowVersionBase64 = Convert.ToBase64String(t.RowVersion),
                };
            }).ToList(),
            SanBay = bang.SanBay,
            HangVe = bang.HangVe,
        };
    }

    private async Task<BangQuyDinhViewModel> TaoBangModelGiuGiaTriAsync(
        IReadOnlyList<ThamSoInputModel> daNhap, CancellationToken ct)
    {
        var bang = await TaoBangModelAsync(ct);
        var map = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var item in daNhap)
        {
            if (!string.IsNullOrWhiteSpace(item.TenThamSo))
            {
                map[item.TenThamSo] = item.GiaTriMoi;
            }
        }

        foreach (var item in bang.ThamSo)
        {
            if (map.TryGetValue(item.TenThamSo, out var giaTriMoi))
            {
                item.GiaTriMoi = giaTriMoi;
            }
        }

        return bang;
    }

    private async Task<List<ThamSoInputModel>> TaoDanhSachThamSoInputAsync(
        IReadOnlyList<ThamSoInputModel> daNhap, CancellationToken ct)
    {
        var bang = await TaoBangModelAsync(ct);
        var map = new Dictionary<string, ThamSoInputModel>(StringComparer.Ordinal);
        foreach (var item in daNhap)
        {
            if (!string.IsNullOrWhiteSpace(item.TenThamSo))
            {
                map[item.TenThamSo] = item;
            }
        }

        foreach (var item in bang.ThamSo)
        {
            if (map.TryGetValue(item.TenThamSo, out var nhap))
            {
                item.GiaTriMoi = nhap.GiaTriMoi;
                item.RowVersionBase64 = nhap.RowVersionBase64;
            }
        }

        return bang.ThamSo;
    }

    private static List<ThayDoiThamSoDto> ChuyenSangYeuCau(IEnumerable<ThamSoInputModel> danhSach) =>
        danhSach.Select(t => new ThayDoiThamSoDto(
            t.TenThamSo,
            t.GiaTriMoi,
            TryDecodeBase64(t.RowVersionBase64))).ToList();

    private static byte[] TryDecodeBase64(string? giaTri)
    {
        if (string.IsNullOrWhiteSpace(giaTri))
        {
            return [];
        }

        try
        {
            return Convert.FromBase64String(giaTri);
        }
        catch (FormatException)
        {
            return [];
        }
    }

    private void GanLoi(NghiepVuException loi, string? tenTruong)
    {
        ModelState.AddModelError(tenTruong ?? "", loi.MaQuyDinh is null ? loi.Message : $"{loi.Message} – {loi.MaQuyDinh}");
        Response.StatusCode = loi.MaHttp;
    }
}
