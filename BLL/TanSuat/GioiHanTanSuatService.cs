using AirlineBooking.BLL.HeThong;
using AirlineBooking.Common.HeThong;
using AirlineBooking.Common.Loi;
using AirlineBooking.DAL.HeThong;
using Microsoft.Extensions.Logging;

namespace AirlineBooking.BLL.TanSuat;

public sealed class GioiHanTanSuatService(
    IThamSoRepository thamSo,
    BoDemTanSuat boDem,
    INhatKyService nhatKy,
    ILogger<GioiHanTanSuatService> logger) : IGioiHanTanSuatService
{
    public Task KiemTraIpAsync(string? diaChiIp, string duongDan, CancellationToken ct = default)
    {
        var ip = diaChiIp ?? "khong-ro";
        return KiemTraAsync($"ip:{ip}", TenThamSo.RateLimitIPMoiPhut, "IP", ip, duongDan, ct);
    }

    public Task KiemTraTaiKhoanAsync(int maNguoiDung, string duongDan, CancellationToken ct = default) =>
        KiemTraAsync($"tk:{maNguoiDung}", TenThamSo.RateLimitTaiKhoanMoiPhut, "TaiKhoan",
            maNguoiDung.ToString(), duongDan, ct);

    public Task KiemTraChuanBiTheoTaiKhoanAsync(int maNguoiDung, string duongDan, CancellationToken ct = default) =>
        KiemTraAsync($"tk-chuanbi:{maNguoiDung}", TenThamSo.RateLimitTaiKhoanMoiPhut, "TaiKhoanChuanBi",
            maNguoiDung.ToString(), duongDan, ct);

    private async Task KiemTraAsync(
        string khoa, string tenThamSo, string phamVi, string doiTuongDem, string duongDan, CancellationToken ct)
    {
        // Đọc mỗi lần để quy định mới có hiệu lực ngay; thiếu hoặc sai là lỗi cấu hình, không tự bịa số.
        var nguong = await thamSo.LayGiaTriAsync(tenThamSo, ct);
        if (nguong is not > 0)
        {
            throw new InvalidOperationException($"THAMSO.{tenThamSo} thiếu hoặc không phải số nguyên dương.");
        }

        if (boDem.ThuGhi(khoa, nguong.Value))
        {
            return;
        }

        await nhatKy.GhiTuChoiAsync(
            logger, HanhDong.VuotTanSuat, duongDan,
            NhatKyHoTro.Json(new { phamVi, giaTri = doiTuongDem, nguong }), cancellationToken: ct);
        throw new QuaTanSuatException();
    }
}
