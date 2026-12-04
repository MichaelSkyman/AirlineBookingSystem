using Microsoft.Extensions.Logging;

namespace AirlineBooking.BLL.HeThong;

/// <summary>Bản tạm của Phase 1: chỉ ghi ra log, CHƯA ghi vào bảng NHATKY. Sẽ thay ở Phase 2.</summary>
public sealed class NhatKyServiceStub(IAuthContext authContext, ILogger<NhatKyServiceStub> logger) : INhatKyService
{
    private const int DoDaiToiDa = 100;

    public Task GhiAsync(
        string hanhDong,
        string doiTuong,
        string? giaTriCu = null,
        string? giaTriMoi = null,
        int? maNguoiDung = null,
        CancellationToken cancellationToken = default)
    {
        // Kiểm tra giống ràng buộc cột để mã gọi stub không bị lỗi khi chuyển sang bản thật.
        KiemTra(hanhDong, nameof(hanhDong));
        KiemTra(doiTuong, nameof(doiTuong));
        cancellationToken.ThrowIfCancellationRequested();

        logger.LogInformation(
            "[NHATKY-STUB] NguoiDung={MaNguoiDung} HanhDong={HanhDong} DoiTuong={DoiTuong} Cu={GiaTriCu} Moi={GiaTriMoi}",
            maNguoiDung ?? authContext.MaNguoiDung, hanhDong, doiTuong, giaTriCu, giaTriMoi);
        return Task.CompletedTask;
    }

    private static void KiemTra(string giaTri, string ten)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(giaTri, ten);
        if (giaTri.Length > DoDaiToiDa)
        {
            throw new ArgumentException($"Tối đa {DoDaiToiDa} ký tự.", ten);
        }
    }
}
