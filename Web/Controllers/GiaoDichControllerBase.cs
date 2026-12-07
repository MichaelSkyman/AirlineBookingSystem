using AirlineBooking.BLL.GiaoDich;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Loi;
using AirlineBooking.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace AirlineBooking.Web.Controllers;

public abstract class GiaoDichControllerBase(IBanVeService banVe) : Controller
{
    protected IBanVeService BanVe { get; } = banVe;

    protected async Task NapChuyenHangAsync(GiaoDichFormModel model, CancellationToken ct)
    {
        if (model.MaChuyenBay is null && model.MaHangVe is null
            && !Request.Query.ContainsKey(nameof(model.MaChuyenBay)) && !Request.Query.ContainsKey(nameof(model.MaHangVe)))
        {
            return;
        }

        try
        {
            model.ChuyenHang = await BanVe.XemChuyenHangAsync(model.MaChuyenBay ?? "", model.MaHangVe ?? "", ct);
        }
        catch (NghiepVuException loi) when (loi is DuLieuKhongHopLeException or KhongTimThayException)
        {
            if (Response.StatusCode == StatusCodes.Status200OK)
            {
                GanLoi(loi);
            }
        }
    }

    protected async Task<TraCuuPhieuModel> TimPhieuAsync(IDatVeService datVe, string? maPhieuDat, CancellationToken ct)
    {
        PhieuDatChoDto? phieu = null;
        if (maPhieuDat is not null || Request.Query.ContainsKey(nameof(maPhieuDat)))
        {
            try
            {
                phieu = await datVe.LayPhieuAsync(maPhieuDat ?? "", ct);
            }
            catch (NghiepVuException loi) when (loi is DuLieuKhongHopLeException or KhongTimThayException)
            {
                GanLoi(loi);
            }
        }

        return new TraCuuPhieuModel(maPhieuDat, phieu);
    }

    protected void GanLoi(NghiepVuException loi)
    {
        ModelState.AddModelError((loi as DuLieuKhongHopLeException)?.TenTruong ?? "", loi.Message);
        Response.StatusCode = loi.MaHttp;
    }
}
