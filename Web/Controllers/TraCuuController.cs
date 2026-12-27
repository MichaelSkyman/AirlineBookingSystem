using AirlineBooking.BLL.GiaoDich;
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
public class TraCuuController(ITraCuuService service, IDongHo dongHo, IChonChuyenService chon) : Controller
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
        var vm = new TraCuuViewModel
        {
            MaChuyenBay = maChuyenBay,
            ChiConGhe = chiConGhe,
            BaoGomDaKhoiHanh = baoGomDaKhoiHanh,
            MaSanBayDi = maSanBayDi,
            MaSanBayDen = maSanBayDen,
            TuNgay = tuNgay,
            DenNgay = denNgay,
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
            if (ModelState.IsValid)
            {
                (vm.TuNgay, vm.DenNgay) = service.ChuanHoaKhoangNgay(tuNgay, denNgay);
                var dieuKien = new DieuKienTraCuuChuyenBay(
                    maSanBayDi,
                    maSanBayDen,
                    vm.TuNgay,
                    vm.DenNgay,
                    maHangVe,
                    trang,
                    HangSoChung.TraCuu.SoDongMoiTrang,
                    maChuyenBay,
                    chiConGhe,
                    baoGomDaKhoiHanh);
                vm.KetQua = await service.TraCuuChuyenBayAsync(dieuKien, ct);
                if (vm.CoQuyenBanDatVe)
                    vm.CanhBaoHanDat = await chon.CanhBaoHanDatAsync(vm.KetQua.DanhSach, ct);
            }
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
            CanhBaoHanDat = User.IsInRole(VaiTro.NhanVienBanVe) || User.IsInRole(VaiTro.QuanLy)
                ? await chon.CanhBaoHanDatAsync([chiTiet.ChuyenBay], ct)
                : new Dictionary<string, string>(),
            SoNgayDatVeTruoc = boLoc.SoNgayDatVeTruoc,
            CoQuyenBanDatVe = User.IsInRole(VaiTro.NhanVienBanVe) || User.IsInRole(VaiTro.QuanLy),
            ThoiDiemHienTai = dongHo.BayGio,
        });
    }
}
