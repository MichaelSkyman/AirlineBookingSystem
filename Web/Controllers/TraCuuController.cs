using AirlineBooking.BLL.TraCuu;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.HangSo;
using AirlineBooking.Common.Loi;
using AirlineBooking.Common.ThoiGian;
using AirlineBooking.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AirlineBooking.Web.Controllers;

/// <summary>4.4 Tra cứu chuyến bay (BM4).</summary>
[Authorize(Roles = PhanQuyen.TraCuu)]
[Route("tra-cuu")]
public class TraCuuController(ITraCuuService service, IDongHo dongHo) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(
        string? maSanBayDi,
        string? maSanBayDen,
        DateTime? tuNgay,
        DateTime? denNgay,
        string? maHangVe,
        int trang = 1,
        string? maChuyenBay = null,
        bool chiConGhe = false,
        bool baoGomDaKhoiHanh = false,
        CancellationToken ct = default)
    {
        var tuNgayHienThi = tuNgay;
        var denNgayHienThi = denNgay;
        if (tuNgayHienThi is null && denNgayHienThi is null)
        {
            var homNay = dongHo.HomNay;
            tuNgayHienThi = homNay.ToDateTime(TimeOnly.MinValue);
            denNgayHienThi = homNay.AddDays(HangSoChung.TraCuu.SoNgayMacDinh).ToDateTime(TimeOnly.MinValue);
        }

        var vm = new TraCuuViewModel
        {
            MaChuyenBay = maChuyenBay,
            ChiConGhe = chiConGhe,
            BaoGomDaKhoiHanh = baoGomDaKhoiHanh,
            MaSanBayDi = maSanBayDi,
            MaSanBayDen = maSanBayDen,
            TuNgay = tuNgayHienThi,
            DenNgay = denNgayHienThi,
            MaHangVe = maHangVe,
            Trang = Math.Max(1, trang),
            CoQuyenBanDatVe = User.IsInRole(VaiTro.NhanVienBanVe) || User.IsInRole(VaiTro.QuanLy),
            ThoiDiemHienTai = dongHo.BayGio,
        };

        try
        {
            var boLoc = await service.LayBoLocAsync(ct);
            vm.SanBays = boLoc.SanBays;
            vm.HangVes = boLoc.HangVes;
            vm.SoNgayDatVeTruoc = boLoc.SoNgayDatVeTruoc;
            var dieuKien = new DieuKienTraCuuChuyenBay(
                maSanBayDi,
                maSanBayDen,
                tuNgay,
                denNgay,
                maHangVe,
                trang,
                HangSoChung.TraCuu.SoDongMoiTrang,
                maChuyenBay,
                chiConGhe,
                baoGomDaKhoiHanh);

            if (ModelState.IsValid)
                vm.KetQua = await service.TraCuuChuyenBayAsync(dieuKien, ct);
        }
        catch (DuLieuKhongHopLeException loi)
        {
            ModelState.AddModelError(loi.TenTruong ?? string.Empty, loi.Message);
        }

        return View(vm);
    }

    [HttpGet("chi-tiet/{maChuyenBay}")]
    public async Task<IActionResult> ChiTiet(string maChuyenBay, CancellationToken ct)
    {
        var chiTiet = await service.LayChiTietAsync(maChuyenBay, ct);
        var boLoc = await service.LayBoLocAsync(ct);
        return View(new TraCuuViewModel
        {
            ChiTiet = chiTiet,
            SoNgayDatVeTruoc = boLoc.SoNgayDatVeTruoc,
            CoQuyenBanDatVe = User.IsInRole(VaiTro.NhanVienBanVe) || User.IsInRole(VaiTro.QuanLy),
            ThoiDiemHienTai = dongHo.BayGio,
        });
    }
}
